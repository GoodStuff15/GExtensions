using System.Net;

namespace ApiDefaults.Errors;

public class ErrorHandlingOptions
{
    /// <summary>
    /// Maps exception types to (HTTP status code, title) pairs.
    /// Checked in order — first match wins.
    /// Add your own domain exceptions here via AddMapping().
    /// </summary>
    public Dictionary<Type, (HttpStatusCode StatusCode, string Title)> ExceptionMap { get; } = new()
    {
        [typeof(ArgumentException)]           = (HttpStatusCode.BadRequest,           "Invalid argument"),
        [typeof(ArgumentNullException)]        = (HttpStatusCode.BadRequest,           "Missing required value"),
        [typeof(InvalidOperationException)]    = (HttpStatusCode.BadRequest,           "Invalid operation"),
        [typeof(KeyNotFoundException)]         = (HttpStatusCode.NotFound,             "Resource not found"),
        [typeof(UnauthorizedAccessException)]  = (HttpStatusCode.Unauthorized,         "Unauthorized"),
        [typeof(NotSupportedException)]        = (HttpStatusCode.MethodNotAllowed,     "Not supported"),
        [typeof(TimeoutException)]             = (HttpStatusCode.GatewayTimeout,       "Request timed out"),
        [typeof(OperationCanceledException)]   = (HttpStatusCode.ServiceUnavailable,   "Request cancelled"),
    };

    /// <summary>
    /// Whether to include the exception message and stack trace in responses.
    /// Enable only in Development.
    /// </summary>
    public bool ExposeExceptionDetails { get; set; } = false;

    /// <summary>Fluent helper to add custom exception mappings.</summary>
    public ErrorHandlingOptions AddMapping<TException>(HttpStatusCode statusCode, string title)
        where TException : Exception
    {
        ExceptionMap[typeof(TException)] = (statusCode, title);
        return this;
    }
}
