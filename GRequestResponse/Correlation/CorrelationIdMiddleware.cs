namespace ApiDefaults.Correlation;

/// <summary>
/// Ensures every request has a correlation ID.
/// Reads from X-Correlation-Id header if present (service-to-service),
/// otherwise generates a new one. Always echoes it back in the response.
/// </summary>
public class CorrelationIdMiddleware(RequestDelegate next, CorrelationIdOptions options)
{
    public async Task InvokeAsync(HttpContext context, ICorrelationIdAccessor accessor)
    {
        var id = context.Request.Headers[options.HeaderName].FirstOrDefault();

        if (string.IsNullOrWhiteSpace(id))
            id = options.IdGenerator();

        accessor.CorrelationId = id;

        // Make it available to downstream code via HttpContext.Items too
        context.Items[CorrelationIdOptions.HttpContextItemKey] = id;

        // Always return it in the response
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[options.HeaderName] = id;
            return Task.CompletedTask;
        });

        // Enrich all Serilog log entries in this request with the correlation ID
        using (Serilog.Context.LogContext.PushProperty("CorrelationId", id))
        {
            await next(context);
        }
    }
}
