using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Replenishment.Api.Middleware;

/// <summary>
/// Gives every request a correlation id: the caller's X-Correlation-ID header if it is a safe value, otherwise a new one.
/// The id is returned in the response header, added to every log line of the request (logging scope)
/// and to error responses, so a user's error message can be matched to the server logs.
/// It also writes one summary log line per request (method, path, status, duration) without the body or query string.
/// </summary>
public partial class CorrelationIdMiddleware
{
    public const string HeaderName = "X-Correlation-ID";
    public const string ItemKey = "CorrelationId";

    private readonly RequestDelegate _next;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Request.Headers[HeaderName].ToString();

        // Accept the caller's id only if it is short and simple, so it cannot inject text into the logs.
        if (!SafeId().IsMatch(correlationId))
        {
            correlationId = Guid.NewGuid().ToString("N");
        }

        context.Items[ItemKey] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        using (_logger.BeginScope("CorrelationId:{CorrelationId}", correlationId))
        {
            var stopwatch = Stopwatch.StartNew();
            await _next(context);

            _logger.LogInformation(
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs} ms.",
                context.Request.Method,
                context.Request.Path.Value,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds);
        }
    }

    [GeneratedRegex("^[A-Za-z0-9-]{1,64}$")]
    private static partial Regex SafeId();
}
