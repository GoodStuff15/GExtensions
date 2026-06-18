using Serilog;
using Serilog.Events;

namespace ApiDefaults.Logging;

public static class SerilogSetup
{
    /// <summary>
    /// Configures Serilog with sensible defaults:
    /// - Console (formatted for readability)
    /// - Rolling file log (optional)
    /// - CorrelationId, Environment, ThreadId enrichers
    /// </summary>
    public static LoggerConfiguration CreateDefault(
        string appName,
        string? logFolder = null,
        LogEventLevel minimumLevel = LogEventLevel.Information)
    {
        var config = new LoggerConfiguration()
            .MinimumLevel.Is(minimumLevel)
            .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.Hosting.Lifetime", LogEventLevel.Information)
            .MinimumLevel.Override("System", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithMachineName()
            .Enrich.WithThreadId()
            .Enrich.WithProperty("Application", appName)
            .WriteTo.Console(
                outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {CorrelationId,-32} {Message:lj}{NewLine}{Exception}");

        if (!string.IsNullOrWhiteSpace(logFolder))
        {
            config.WriteTo.File(
                path: Path.Combine(logFolder, "log-.txt"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 30,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff zzz} [{Level:u3}] {CorrelationId} {Message:lj}{NewLine}{Exception}");
        }

        return config;
    }
}
