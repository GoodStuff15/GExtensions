namespace ApiDefaults.Logging;

public class RequestLoggingOptions
{
    /// <summary>Paths to skip entirely (e.g. health checks, metrics).</summary>
    public List<string> SkipPaths { get; set; } =
    [
        "/health",
        "/metrics",
        "/favicon.ico"
    ];

    /// <summary>Whether to include the request body in logs. Off by default.</summary>
    public bool LogRequestBody { get; set; } = false;

    /// <summary>
    /// JSON field names whose values will be replaced with [REDACTED].
    /// Case-insensitive. Applied when LogRequestBody is true.
    /// </summary>
    public List<string> SensitiveFields { get; set; } =
    [
        "password",
        "confirmPassword",
        "currentPassword",
        "secret",
        "token",
        "accessToken",
        "refreshToken",
        "apiKey",
        "creditCard",
        "cardNumber",
        "cvv"
    ];
}
