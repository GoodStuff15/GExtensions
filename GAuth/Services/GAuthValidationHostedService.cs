using GAuth.Entities;
using GAuth.Options;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace GAuth.Services
{
    public class GAuthValidationHostedService<TUser, TKey, TContext> : IHostedService
        where TUser : IdentityUser<TKey>
        where TKey : IEquatable<TKey>
        where TContext : DbContext
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<GAuthValidationHostedService<TUser, TKey, TContext>> _logger;

        public GAuthValidationHostedService(
            IServiceProvider serviceProvider,
            ILogger<GAuthValidationHostedService<TUser, TKey, TContext>> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public async Task StartAsync(CancellationToken ct)
        {
            using var scope = _serviceProvider.CreateScope();

            // Check DbContext is registered
            var context = scope.ServiceProvider.GetService<TContext>();
            if (context == null)
            {
                _logger.LogError("GAuth: {Context} is not registered. Make sure AddDbContext is called before AddGAuth.", typeof(TContext).Name);
                throw new InvalidOperationException($"GAuth: {typeof(TContext).Name} is not registered.");
            }

            // Check RefreshTokens table exists
            try
            {
                var canConnect = await context.Database.CanConnectAsync(ct);
                if (!canConnect)
                {
                    _logger.LogError("GAuth: Cannot connect to database.");
                    throw new InvalidOperationException("GAuth: Cannot connect to database.");
                }

                var tableExists = await context.Set<RefreshToken>().AnyAsync(ct);

                if (!tableExists)
                    _logger.LogWarning("GAuth: RefreshTokens table not found. Make sure migrations have been applied.");
            }
            catch (Exception ex) when (ex is not InvalidOperationException)
            {
                _logger.LogError(ex, "GAuth: Database validation failed.");
            }

            // Check UserManager is registered
            var userManager = scope.ServiceProvider.GetService<UserManager<TUser>>();
            if (userManager == null)
            {
                _logger.LogError("GAuth: UserManager<{User}> is not registered. Make sure AddIdentity is called.", typeof(TUser).Name);
                throw new InvalidOperationException($"GAuth: UserManager<{typeof(TUser).Name}> is not registered.");
            }

            // Check options are valid
            var options = scope.ServiceProvider.GetService<TokenServiceOptions>();
            if (options == null || string.IsNullOrWhiteSpace(options.SecretKey))
            {
                _logger.LogError("GAuth: TokenServiceOptions are missing or SecretKey is empty.");
                throw new InvalidOperationException("GAuth: TokenServiceOptions are missing or SecretKey is empty.");
            }

            _logger.LogInformation("GAuth: Validation passed successfully.");
        }

        public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
    }
}
