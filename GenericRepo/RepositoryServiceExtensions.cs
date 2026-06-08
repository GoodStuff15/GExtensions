using GenericRepo.Interfaces;
using GenericRepo.Options;
using GenericRepo.Repositories;
using GenericRepo.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GenericRepo
{
    public static class RepositoryServiceExtensions
    {
        public static void AddGenericRepository<TContext>(this IServiceCollection services, Action<DbContextOptionsBuilder> dbOptions,
                                                          Action<GenericRepoOptions>? options = null)
            where TContext : DbContext
        {
            GenericRepoOptions repoOptions = new();

            options?.Invoke(repoOptions);

            services.AddDbContext<TContext>(dbOptions);
            services.AddScoped(typeof(DbContext), typeof(TContext));
            services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.AddScoped<ICurrentUserService, CurrentUserService>();
            services.AddHttpContextAccessor();
            services.AddSingleton(repoOptions);
        }
    }
}
