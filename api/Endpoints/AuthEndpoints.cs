using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartLogin.Api.Data;
using SmartLogin.Api.Infrastructure;
using SmartLogin.Api.Models;
using SmartLogin.Api.Services;

namespace SmartLogin.Api.Endpoints;

/// <summary>The sign-up form. Every field is nullable because a caller can send anything.</summary>
/// <param name="Name">One to three capitalised words.</param>
/// <param name="Email">A real-looking address; normalised to lower case before it is stored.</param>
/// <param name="Password">Six to sixteen characters with a digit and one of <c>!@#$%^&amp;*</c>.</param>
public record RegisterRequest(string? Name, string? Email, string? Password);

/// <summary>The sign-in form.</summary>
/// <param name="Email">The address as typed; matched case-insensitively.</param>
/// <param name="Password">The plain password, checked against the stored hash.</param>
public record LoginRequest(string? Email, string? Password);

/// <summary>Sign-up, sign-in and the signed-in account, all under <c>/api/auth</c>.</summary>
public static class AuthEndpoints
{
    /// <summary>Adds the auth routes to the application.</summary>
    /// <param name="app">The endpoint route builder being configured.</param>
    /// <returns>The same builder, so calls can be chained.</returns>
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/register", async (RegisterRequest body, AppDbContext db, PasswordHasher hasher, HttpContext ctx) =>
        {
            var errors = UserValidation.Check(body.Name, body.Email, body.Password);
            if (errors.Count > 0)
            {
                await ErrorHandling.WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "The form has fields that need fixing.", errors);
                return Results.Empty;
            }

            var email = UserValidation.NormaliseEmail(body.Email!);
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Results.Problem(
                    title: "Conflict",
                    detail: "An account with this email already exists. Sign in instead.",
                    statusCode: StatusCodes.Status409Conflict);

            var user = new User
            {
                Name = body.Name!.Trim(),
                Email = email,
                PasswordHash = hasher.Hash(body.Password!)
            };
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                // The unique index is the real guard: two sign-ups for one address can both pass the
                // check above. Losing that race is still a conflict, not a server error.
                return Results.Problem(
                    title: "Conflict",
                    detail: "An account with this email already exists. Sign in instead.",
                    statusCode: StatusCodes.Status409Conflict);
            }

            return Results.Created($"/api/auth/users/{user.Id}", new
            {
                id = user.Id,
                name = user.Name,
                email = user.Email
            });
        })
        .RequireRateLimiting("auth")
        .WithSummary("Create an account")
        .WithDescription("Name, email and password follow the rules the page has always enforced. The password is stored only as a PBKDF2 hash.");

        group.MapPost("/login", async (LoginRequest body, AppDbContext db, PasswordHasher hasher, TokenService tokens) =>
        {
            // One answer for every way a sign-in can fail. Saying "no account with that email" would
            // tell an attacker which addresses are registered.
            var invalid = Results.Problem(
                title: "Unauthorized",
                detail: "Email or password is incorrect.",
                statusCode: StatusCodes.Status401Unauthorized);

            if (string.IsNullOrWhiteSpace(body.Email) || string.IsNullOrEmpty(body.Password))
                return invalid;

            var email = UserValidation.NormaliseEmail(body.Email);
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is null || !hasher.Verify(body.Password, user.PasswordHash)) return invalid;

            var token = tokens.CreateToken(user, out var expiresAt);
            return Results.Ok(new
            {
                token,
                expiresAt,
                user = new { id = user.Id, name = user.Name, email = user.Email }
            });
        })
        .RequireRateLimiting("auth")
        .WithSummary("Sign in and receive a token")
        .WithDescription("Wrong password, unknown email and malformed body all answer the same 401.");

        group.MapGet("/me", async (ClaimsPrincipal principal, AppDbContext db) =>
        {
            var id = principal.FindFirstValue("id");
            if (!Guid.TryParse(id, out var userId))
                return Results.Problem(title: "Unauthorized",
                    detail: "This request needs a valid sign-in token.",
                    statusCode: StatusCodes.Status401Unauthorized);

            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
            if (user is null)
                return Results.Problem(title: "Unauthorized",
                    detail: "This request needs a valid sign-in token.",
                    statusCode: StatusCodes.Status401Unauthorized);

            return Results.Ok(new
            {
                id = user.Id,
                name = user.Name,
                email = user.Email,
                createdAt = user.CreatedAt
            });
        })
        .RequireAuthorization()
        .WithSummary("The signed-in account")
        .WithDescription("Reads the account named by the token, so a page can prove the session is real before showing anything.");

        return app;
    }
}
