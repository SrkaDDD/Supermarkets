using System.Diagnostics;
using System.Security.Claims;

namespace SUPERMARKETS.Api.Middleware;

/// <summary>
/// Loguje samo problematične zahtjeve:
///   - 5xx greške (sa stack traceom)
///   - Zahtjevi koji traju duže od 2 sekunde (spori upiti)
/// Uspješni brzi zahtjevi se NE loguju — nema nepotrebnog volumena u logovima.
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private const int SlowThresholdMs = 2000;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var sw = Stopwatch.StartNew();
        Exception? caught = null;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            caught = ex;
            throw;
        }
        finally
        {
            sw.Stop();
            var ms      = sw.ElapsedMilliseconds;
            var method  = context.Request.Method;
            var path    = context.Request.Path.Value ?? "";
            var status  = context.Response.StatusCode;
            var userId  = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "-";

            // Preskočiti health-check i statičke fajlove
            if (path.StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
            {
                if (caught != null || status >= 500)
                {
                    _logger.LogError(caught,
                        "ERROR {Method} {Path} → {Status} ({Ms}ms) user={UserId}",
                        method, path, status, ms, userId);
                }
                else if (ms > SlowThresholdMs)
                {
                    _logger.LogWarning(
                        "SLOW {Method} {Path} → {Status} ({Ms}ms) user={UserId}",
                        method, path, status, ms, userId);
                }
            }
        }
    }
}
