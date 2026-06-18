using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Serilog;

namespace ApiDefaults.Errors;

/// <summary>
/// Global exception handler. Catches all unhandled exceptions and maps them
/// to RFC 7807 ProblemDetails responses with consistent structure.
/// Add your own exception mappings via ErrorHandlingOptions.
/// </summary>
public class ErrorHandlingMiddleware(RequestDelegate next, ErrorHandlingOptions options)
{
    private static readonly ILogger Logger = Log.ForContext<ErrorHandlingMiddleware>();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        // Check custom mappings first
        var (statusCode, title) = options.ExceptionMap
            .FirstOrDefault(m => m.Key.IsAssignableFrom(ex.GetType()))
            .Value ?? (HttpStatusCode.InternalServerError, "An unexpected error occurred");

        var correlationId = context.Items[Correlation.CorrelationIdOptions.HttpContextItemKey]?.ToString();

        if ((int)statusCode >= 500)
        {
            Logger.Error(ex, "Unhandled exception [{CorrelationId}]: {Message}", correlationId, ex.Message);
        }
        else
        {
            Logger.Warning("Handled exception [{CorrelationId}] {StatusCode}: {Message}",
                correlationId, (int)statusCode, ex.Message);
        }

        var problem = new ProblemDetails
        {
            Status   = (int)statusCode,
            Title    = title,
            Detail   = options.ExposeExceptionDetails ? ex.Message : null,
            Instance = context.Request.Path
        };

        if (correlationId is not null)
            problem.Extensions["correlationId"] = correlationId;

        if (options.ExposeExceptionDetails && ex.StackTrace is not null)
            problem.Extensions["stackTrace"] = ex.StackTrace;

        context.Response.StatusCode  = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions));
    }
}
