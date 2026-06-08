using GMapper.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Reflection;

namespace GMapper.Services
{
    public class MapperRegistrationHostedService : IHostedService
    {
        private readonly IServiceProvider _serviceProvider;
        
        public MapperRegistrationHostedService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var provider = scope.ServiceProvider;
                var mapperService = provider.GetRequiredService<IMapperService>();

                // Discover mapper implementations across loaded assemblies
                var assemblies = AppDomain.CurrentDomain.GetAssemblies();
                var mapperImplementations = assemblies
                    .SelectMany(a =>
                    {
                        try { return a.GetTypes(); }
                        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null)!; }
                    })
                    .Where(t => t != null && t.IsClass && !t.IsAbstract)
                    .SelectMany(t => t.GetInterfaces()
                                      .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMapper<,>))
                                      .Select(i => new { Impl = t, Interface = i }))
                    .Distinct()
                    .ToList();

                foreach (var m in mapperImplementations)
                {
                    // Resolve mapper instance from DI if registered; otherwise construct with ActivatorUtilities (so constructor DI still works)
                    var mapperInstance = provider.GetService(m.Interface) ?? ActivatorUtilities.CreateInstance(provider, m.Impl);

                    if (mapperInstance == null) continue;

                    var genericArgs = m.Interface.GetGenericArguments();
                    var registerMethod = typeof(IMapperService)
                        .GetMethod(nameof(IMapperService.RegisterMapper))!
                        .MakeGenericMethod(genericArgs);

                    registerMethod.Invoke(mapperService, new object[] { mapperInstance });

                }

            }
            catch (Exception ex)
            {
                throw new Exception("Error during mapper registration in MapperRegistrationHostedService", ex);
            }

            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;


    }
}
