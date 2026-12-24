using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using SmartLogin.Api.Data;
using SmartLogin.Api.Endpoints;
using SmartLogin.Api.Infrastructure;
using SmartLogin.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Render (and most container hosts) inject the port to listen on.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

// Storage: DATABASE_URL (Postgres) in production, SQLite for local runs.
var databaseUrl = Environment.GetEnvironmentVariable("DATABASE_URL");
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrWhiteSpace(databaseUrl))
        options.UseNpgsql(ConnectionStrings.FromDatabaseUrl(databaseUrl));
    else
        options.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=smartlogin.db");
});

var jwtOptions = JwtOptions.FromConfiguration(builder.Configuration);
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<PasswordHasher>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };
        // The page keeps the token in the browser and sends it as `Authorization: Bearer`.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var header = context.Request.Headers.Authorization.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(header)) context.Token = header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    ? header["Bearer ".Length..].Trim()
                    : header;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// Only the deployed page may call this API from a browser. CORS_ORIGINS replaces the list.
var corsOrigins = (Environment.GetEnvironmentVariable("CORS_ORIGINS")
                   ?? builder.Configuration["Cors:Origins"]
                   ?? "https://smart-login-ng.vercel.app,http://localhost:4200")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddProblemResponses();

// Render sits in front of the app, so the client address arrives in X-Forwarded-For; without
// this the limiter would see one address for every visitor and throttle them together.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    // Trust exactly one hop, so a caller cannot mint a fresh bucket by sending its own header.
    options.ForwardLimit = 1;
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
    // The address a caller reports cannot be trusted on this host, so the per-address bucket is
    // best-effort; this one bounds total sign-up traffic no matter what the caller sends.
    options.AddPolicy("auth-ceiling", context => RateLimitPartition.GetFixedWindowLimiter(
        "auth-ceiling", _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 240,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0
        }));
});

var app = builder.Build();

// First: every request gets an id, and every answer says what it was.
app.UseRequestId();

// First in the pipeline: HEAD behaves like GET, control characters are refused, and every failure
// leaves as a problem document. UseRouting is called explicitly so those run before route matching.
app.UseProblemResponses();
app.UseRouting();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Frame-Options"] = "DENY";
    headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains";
    if (!app.Environment.IsDevelopment())
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
    await next();
});

app.UseForwardedHeaders();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// The schema reaches Postgres by deploying: the migrations are Npgsql's, and Migrate is idempotent,
// so a restart applies what is pending and does nothing when the history already covers the code.
// A local run without DATABASE_URL uses SQLite, which takes the model directly - the Postgres DDL in
// Migrations is not what it would execute.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (string.IsNullOrWhiteSpace(databaseUrl))
        await db.Database.EnsureCreatedAsync();
    else
        await db.Database.MigrateAsync();
    app.Logger.LogInformation("Database ready at {Database} ({Provider})",
        db.Database.GetDbConnection().Database, db.Database.ProviderName);
}

app.MapGet("/api/health", async (AppDbContext db) =>
{
    int accounts;
    try { accounts = await db.Users.CountAsync(); }
    catch (Exception) { accounts = -1; }
    return Results.Ok(new
    {
        status = "ok",
        accounts,
        storage = string.IsNullOrWhiteSpace(databaseUrl) ? "sqlite" : "postgres",
        timeUtc = DateTime.UtcNow
    });
}).WithTags("Health").WithSummary("Liveness plus the account count and the storage provider in use");

app.MapAuthEndpoints();

// Unknown routes answer with a problem document, but a *known* route with the wrong method must
// keep answering 405 with Allow: a catch-all endpoint shadows the method check, so the 404 is
// written by middleware after routing instead of by a fallback endpoint.
app.Use(async (ctx, next) =>
{
    await next();
    if (ctx.Response.StatusCode == StatusCodes.Status404NotFound && !ctx.Response.HasStarted && ctx.GetEndpoint() is null)
    {
        // Written directly: WriteAsJsonAsync overwrites the content type with application/json,
        // and a problem document has to say application/problem+json.
        ctx.Response.ContentType = "application/problem+json";
        await ctx.Response.WriteAsync(System.Text.Json.JsonSerializer.Serialize(new
        {
            type = "https://tools.ietf.org/html/rfc9110#section-15.5.5",
            title = "Not found",
            status = StatusCodes.Status404NotFound,
            detail = $"No endpoint matches {ctx.Request.Method} {ctx.Request.Path}.",
            instance = ctx.Request.Path.Value,
            traceId = ctx.TraceIdentifier
        }));
    }
});

app.Run();

// The test project hosts the API in process; this makes the top-level Program visible to it.
public partial class Program { }
