using GAuth.Entities;
using GAuth.Options;
using GAuth.Repositories;
using GAuth.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GAuth
{
    public static class GAuthServiceExtensions
    {
        public static void AddGAuth<TUser, TKey, TContext>(
            this IServiceCollection services,
            Action<TokenServiceOptions> configureOptions)
            where TUser : IdentityUser<TKey>
            where TKey : IEquatable<TKey>
            where TContext : DbContext
        {
            var options = new TokenServiceOptions();
            configureOptions(options);
            services.AddSingleton(options);
            services.AddScoped<ITokenService<TUser, TKey>, TokenService<TUser, TKey>>();
            services.AddScoped<IRefreshTokenRepository>(sp =>
                new RefreshTokenRepository(sp.GetRequiredService<TContext>()));
            services.AddHostedService<GAuthValidationHostedService<TUser, TKey, TContext>>();
            services.AddHostedService<RefreshTokenCleanupService>();
        }

        public static ModelBuilder AddGAuthEntities(this ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasIndex(rt => rt.Token).IsUnique();
                entity.HasIndex(rt => rt.UserId);
            });
            return modelBuilder;
        }
    }
}
