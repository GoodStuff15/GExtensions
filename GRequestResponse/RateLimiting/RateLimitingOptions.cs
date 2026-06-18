using System.Threading.RateLimiting;

namespace ApiDefaults.RateLimiting;

/// <summary>
/// Top-level options for ApiDefaults rate limiting.
/// </summary>
public class RateLimitingOptions
{
    /// <summary>Named policies. The key is used in [RateLimit("policyName")] attributes.</summary>
    public Dictionary<string, RateLimitPolicy> Policies { get; set; } = [];

    /// <summary>
    /// Default policy applied to all endpoints that don't have an explicit [RateLimit] attribute.
    /// Set to null to leave unannotated endpoints unlimited.
    /// </summary>
    public RateLimitPolicy? DefaultPolicy { get; set; }

    /// <summary>
    /// How to identify the client when no authenticated user is present.
    /// Defaults to IP address. Override to use a header (e.g. X-Api-Key).
    /// </summary>
    public Func<HttpContext, string> AnonymousKeyResolver { get; set; } =
        ctx => ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    /// <summary>
    /// How to identify authenticated users. Defaults to the 'sub' or 'nameidentifier' claim.
    /// </summary>
    public Func<HttpContext, string?> UserKeyResolver { get; set; } = ctx =>
        ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value
        ?? ctx.User.FindFirst("sub")?.Value;

    /// <summary>Fluent helper to add a named policy.</summary>
    public RateLimitingOptions AddPolicy(string name, RateLimitPolicy policy)
    {
        Policies[name] = policy;
        return this;
    }

    /// <summary>Fluent helper to add a fixed window policy.</summary>
    public RateLimitingOptions AddFixedWindow(string name, int permitLimit, TimeSpan window,
        RateLimitTarget target = RateLimitTarget.IpAddress)
    {
        Policies[name] = RateLimitPolicy.FixedWindow(permitLimit, window, target);
        return this;
    }

    /// <summary>Fluent helper to add a sliding window policy.</summary>
    public RateLimitingOptions AddSlidingWindow(string name, int permitLimit, TimeSpan window,
        int segmentsPerWindow = 4, RateLimitTarget target = RateLimitTarget.IpAddress)
    {
        Policies[name] = RateLimitPolicy.SlidingWindow(permitLimit, window, segmentsPerWindow, target);
        return this;
    }

    /// <summary>Fluent helper to add a token bucket policy.</summary>
    public RateLimitingOptions AddTokenBucket(string name, int tokenLimit, int tokensPerPeriod,
        TimeSpan replenishmentPeriod, int queueLimit = 0,
        RateLimitTarget target = RateLimitTarget.IpAddress)
    {
        Policies[name] = RateLimitPolicy.TokenBucket(tokenLimit, tokensPerPeriod, replenishmentPeriod, queueLimit, target);
        return this;
    }
}

/// <summary>Who to partition the rate limit by.</summary>
public enum RateLimitTarget
{
    /// <summary>Limit per IP address (applies to anonymous and authenticated).</summary>
    IpAddress,

    /// <summary>Limit per authenticated user ID. Falls back to IP for anonymous.</summary>
    User,

    /// <summary>Separate limits per IP (anonymous) and per user (authenticated).</summary>
    Both
}

/// <summary>
/// Describes a single rate limit policy — algorithm + parameters.
/// Use the static factory methods to create instances.
/// </summary>
public class RateLimitPolicy
{
    public RateLimitAlgorithm Algorithm { get; private set; }
    public RateLimitTarget Target       { get; private set; }

    // Fixed / Sliding window
    public int      PermitLimit       { get; private set; }
    public TimeSpan Window            { get; private set; }
    public int      SegmentsPerWindow { get; private set; }

    // Token bucket
    public int      TokenLimit            { get; private set; }
    public int      TokensPerPeriod       { get; private set; }
    public TimeSpan ReplenishmentPeriod   { get; private set; }
    public int      QueueLimit            { get; private set; }

    public static RateLimitPolicy FixedWindow(
        int permitLimit, TimeSpan window,
        RateLimitTarget target = RateLimitTarget.IpAddress) => new()
    {
        Algorithm    = RateLimitAlgorithm.FixedWindow,
        Target       = target,
        PermitLimit  = permitLimit,
        Window       = window
    };

    public static RateLimitPolicy SlidingWindow(
        int permitLimit, TimeSpan window, int segmentsPerWindow = 4,
        RateLimitTarget target = RateLimitTarget.IpAddress) => new()
    {
        Algorithm         = RateLimitAlgorithm.SlidingWindow,
        Target            = target,
        PermitLimit       = permitLimit,
        Window            = window,
        SegmentsPerWindow = segmentsPerWindow
    };

    public static RateLimitPolicy TokenBucket(
        int tokenLimit, int tokensPerPeriod, TimeSpan replenishmentPeriod,
        int queueLimit = 0, RateLimitTarget target = RateLimitTarget.IpAddress) => new()
    {
        Algorithm           = RateLimitAlgorithm.TokenBucket,
        Target              = target,
        TokenLimit          = tokenLimit,
        TokensPerPeriod     = tokensPerPeriod,
        ReplenishmentPeriod = replenishmentPeriod,
        QueueLimit          = queueLimit
    };
}

public enum RateLimitAlgorithm
{
    FixedWindow,
    SlidingWindow,
    TokenBucket
}
