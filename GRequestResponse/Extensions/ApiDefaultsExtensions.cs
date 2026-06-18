using ApiDefaults.Correlation;
using ApiDefaults.Errors;
using ApiDefaults.Logging;
using ApiDefaults.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;

namespace ApiDefaults.Extensions;

public static class ApiDefaultsExtensions
{
    /// <summary>
    /// Registers all ApiDefaults services (correlation, logging, error handling, rate limiting).
    /// Call this in Program.cs before builder.Build().
    /// </summary>
    public static IServiceCollection AddApiDefaults(
        this IServiceCollection services,
        Action<ErrorHandlingOptions>?   configureErrors      = null,
        Action<RequestLoggingOptions>?  configureLogging     = null,
        Action<CorrelationIdOptions>?   configureCorrelation = null,
        Action<RateLimitingOptions>?    configureRateLimiting = null)
    {
        // Correlation
        var correlationOptions = new CorrelationIdOptions();
        configureCorrelation?.Invoke(correlationOptions);
        services.AddSingleton(correlationOptions);
        services.AddScoped<ICorrelationIdAccessor, CorrelationIdAccessor>();

        // Request logging
        var loggingOptions = new RequestLoggingOptions();
        configureLogging?.Invoke(loggingOptions);
        services.AddSingleton(loggingOptions);

        // Error handling
        var errorOptions = new ErrorHandlingOptions();
        configureErrors?.Invoke(errorOptions);
        services.AddSingleton(errorOptions);

        // Rate limiting (optional — only wired up if configureRateLimiting is provided)
        if (configureRateLimiting is not null)
        {
            var rateLimitOptions = new RateLimitingOptions();
            configureRateLimiting(rateLimitOptions);
            services.AddApiDefaultsRateLimiting(rateLimitOptions);
        }

        // Required for reading request bodies in logging middleware
        services.AddHttpContextAccessor();

        return services;
    }

    /// <summary>
    /// Adds ApiDefaults middleware to the pipeline.
    /// Call this in Program.cs after builder.Build(), before app.MapControllers().
    /// Order matters: ErrorHandling → Correlation → RateLimiting → RequestLogging.
    /// </summary>
    public static IApplicationBuilder UseApiDefaults(this IApplicationBuilder app)
    {
        app.UseMiddleware<ErrorHandlingMiddleware>();
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseApiDefaultsRateLimiting(); // no-ops cleanly if not configured
        app.UseMiddleware<RequestLoggingMiddleware>();
        return app;
    }

    /// <summary>
    /// Configures Serilog with ApiDefaults defaults and bootstraps it as the
    /// app's logger. Call this on the HostBuilder before Build().
    /// </summary>
    public static IHostBuilder UseApiDefaultsLogging(
        this IHostBuilder hostBuilder,
        string appName,
        string? logFolder = null,
        LogEventLevel minimumLevel = LogEventLevel.Information)
    {
        return hostBuilder.UseSerilog((context, _, config) =>
        {
            var level = context.HostingEnvironment.IsDevelopment()
                ? LogEventLevel.Debug
                : minimumLevel;

            SerilogSetup.CreateDefault(appName, logFolder, level)
                        .ReadFrom.Configuration(context.Configuration)
                        .ApplyTo(config);
        });
    }
}
