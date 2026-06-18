namespace ApiDefaults.Correlation;

public class CorrelationIdOptions
{
    public const string HttpContextItemKey = "CorrelationId";

    /// <summary>Header name to read/write. Defaults to X-Correlation-Id.</summary>
    public string HeaderName { get; set; } = "X-Correlation-Id";

    /// <summary>Override to use a custom ID format. Defaults to a compact GUID.</summary>
    public Func<string> IdGenerator { get; set; } = () => Guid.NewGuid().ToString("N");
}

/// <summary>
/// Lets you inject the current request's correlation ID anywhere in the app.
/// </summary>
public interface ICorrelationIdAccessor
{
    string? CorrelationId { get; set; }
}

public class CorrelationIdAccessor : ICorrelationIdAccessor
{
    public string? CorrelationId { get; set; }
}
