using System.Diagnostics;
using Serilog;

namespace ApiDefaults.Logging;

/// <summary>
/// Logs every request/response with method, path, status code, duration,
/// and correlation ID. Sensitive fields in request bodies are scrubbed.
/// </summary>
public class RequestLoggingMiddleware(RequestDelegate next, RequestLoggingOptions options)
{
    private static readonly ILogger Logger = Log.ForContext<RequestLoggingMiddleware>();

    public async Task InvokeAsync(HttpContext context)
    {
        if (ShouldSkip(context))
        {
            await next(context);
            return;
        }

        var sw = Stopwatch.StartNew();

        string? requestBody = null;
        if (options.LogRequestBody && HasJsonBody(context.Request))
            requestBody = await ReadAndScrubBody(context.Request);

        try
        {
            await next(context);
        }
        finally
        {
            sw.Stop();

            var level = context.Response.StatusCode >= 500
                ? Serilog.Events.LogEventLevel.Error
                : context.Response.StatusCode >= 400
                    ? Serilog.Events.LogEventLevel.Warning
                    : Serilog.Events.LogEventLevel.Information;

            Logger.Write(level,
                "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms{RequestBody}",
                context.Request.Method,
                context.Request.Path + context.Request.QueryString,
                context.Response.StatusCode,
                sw.ElapsedMilliseconds,
                requestBody is not null ? $" | Body: {requestBody}" : string.Empty);
        }
    }

    private bool ShouldSkip(HttpContext context)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        return options.SkipPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    private static bool HasJsonBody(HttpRequest request) =>
        request.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true
        && request.ContentLength > 0;

    private async Task<string> ReadAndScrubBody(HttpRequest request)
    {
        request.EnableBuffering();
        using var reader = new StreamReader(request.Body, leaveOpen: true);
        var raw = await reader.ReadToEndAsync();
        request.Body.Position = 0;

        return ScrubSensitiveFields(raw);
    }

    private string ScrubSensitiveFields(string json)
    {
        // Simple regex scrub — replace values of sensitive keys with [REDACTED]
        foreach (var field in options.SensitiveFields)
        {
            json = System.Text.RegularExpressions.Regex.Replace(
                json,
                $@"(""{field}""\s*:\s*)""[^""]*""",
                $@"$1""[REDACTED]""",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        return json;
    }
}
