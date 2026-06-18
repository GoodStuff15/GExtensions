using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;

namespace ApiDefaults.RateLimiting;

public static class RateLimitingExtensions
{
    internal const string DefaultPolicyName = "__ApiDefaults_Default";

    /// <summary>
    /// Registers all defined rate limit policies with ASP.NET Core's built-in rate limiter.
    /// </summary>
    public static IServiceCollection AddApiDefaultsRateLimiting(
        this IServiceCollection services,
        RateLimitingOptions options)
    {
        services.AddSingleton(options);

        services.AddRateLimiter(limiter =>
        {
            // 429 response with Retry-After header
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (ctx, token) =>
            {
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    ctx.HttpContext.Response.Headers.RetryAfter =
                        ((int)retryAfter.TotalSeconds).ToString();
                }

                ctx.HttpContext.Response.ContentType = "application/problem+json";
                await ctx.HttpContext.Response.WriteAsync("""
                    {
                      "status": 429,
                      "title": "Too Many Requests",
                      "detail": "Rate limit exceeded. Please slow down and try again."
                    }
                    """, token);
            };

            // Register each named policy
            foreach (var (name, policy) in options.Policies)
                RegisterPolicy(limiter, name, policy, options);

            // Register default policy if configured
            if (options.DefaultPolicy is not null)
                RegisterPolicy(limiter, DefaultPolicyName, options.DefaultPolicy, options);
        });

        return services;
    }

    /// <summary>
    /// Adds the rate limiting middleware and optionally applies the default policy globally.
    /// </summary>
    public static IApplicationBuilder UseApiDefaultsRateLimiting(this IApplicationBuilder app)
    {
        app.UseRateLimiter();
        return app;
    }

    private static void RegisterPolicy(
        RateLimiterOptions limiter,
        string name,
        RateLimitPolicy policy,
        RateLimitingOptions options)
    {
        switch (policy.Algorithm)
        {
            case RateLimitAlgorithm.FixedWindow:
                limiter.AddPolicy(name, ctx =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: ResolveKey(ctx, policy.Target, options),
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit       = policy.PermitLimit,
                            Window            = policy.Window,
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit        = 0
                        }));
                break;

            case RateLimitAlgorithm.SlidingWindow:
                limiter.AddPolicy(name, ctx =>
                    RateLimitPartition.GetSlidingWindowLimiter(
                        partitionKey: ResolveKey(ctx, policy.Target, options),
                        factory: _ => new SlidingWindowRateLimiterOptions
                        {
                            PermitLimit          = policy.PermitLimit,
                            Window               = policy.Window,
                            SegmentsPerWindow    = policy.SegmentsPerWindow,
                            QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                            QueueLimit           = 0
                        }));
                break;

            case RateLimitAlgorithm.TokenBucket:
                limiter.AddPolicy(name, ctx =>
                    RateLimitPartition.GetTokenBucketLimiter(
                        partitionKey: ResolveKey(ctx, policy.Target, options),
                        factory: _ => new TokenBucketRateLimiterOptions
                        {
                            TokenLimit              = policy.TokenLimit,
                            TokensPerPeriod         = policy.TokensPerPeriod,
                            ReplenishmentPeriod     = policy.ReplenishmentPeriod,
                            QueueProcessingOrder    = QueueProcessingOrder.OldestFirst,
                            QueueLimit              = policy.QueueLimit,
                            AutoReplenishment        = true
                        }));
                break;
        }
    }

    /// <summary>
    /// Builds the partition key based on the policy target.
    /// For RateLimitTarget.Both: authenticated users get user key, anonymous get IP key.
    /// </summary>
    private static string ResolveKey(HttpContext ctx, RateLimitTarget target, RateLimitingOptions options)
    {
        var userId = options.UserKeyResolver(ctx);
        var ip     = options.AnonymousKeyResolver(ctx);

        return target switch
        {
            RateLimitTarget.User     => userId is not null ? $"user:{userId}" : $"ip:{ip}",
            RateLimitTarget.IpAddress => $"ip:{ip}",
            RateLimitTarget.Both      => userId is not null ? $"user:{userId}" : $"ip:{ip}",
            _                         => $"ip:{ip}"
        };
    }
}
