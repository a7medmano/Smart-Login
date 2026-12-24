using System.Diagnostics;
using System.Text.RegularExpressions;

namespace SmartLogin.Api.Infrastructure;

/// <summary>
/// One id per request. Kept from the caller when it is well formed, minted otherwise, echoed in
/// X-Request-Id, written on the log line, and pushed into TraceIdentifier so the problem documents
/// this API already returns carry the same id the page shows a person.
/// </summary>
public static partial class RequestId
{
    public const string Header = "X-Request-Id";

    // Bounded and boring on purpose: an id is written to a log, so it may not carry newlines,
    // spaces or anything else that could forge a log line.
    [GeneratedRegex("^[A-Za-z0-9._:-]{8,128}$")]
    private static partial Regex WellFormed();

    public static IApplicationBuilder UseRequestId(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        var offered = context.Request.Headers[Header].ToString();
        var id = WellFormed().IsMatch(offered) ? offered : context.TraceIdentifier;
        context.TraceIdentifier = id;
        context.Response.Headers[Header] = id;

        var logger = context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger("Http");
        var clock = Stopwatch.StartNew();
        try
        {
            await next();
        }
        finally
        {
            logger.LogInformation("HTTP {Method} {Path} -> {Status} in {ElapsedMs} ms requestId={RequestId}",
                context.Request.Method, context.Request.Path.Value, context.Response.StatusCode,
                clock.ElapsedMilliseconds, id);
        }
    });
}
