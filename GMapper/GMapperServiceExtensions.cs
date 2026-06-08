using GMapper.Interface;
using GMapper.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace GMapper
{
    public static class GMapperServiceExtensions
    {
        public static void AddGMapper(this IServiceCollection services, params Assembly[] additionalAssemblies)
        {
            services.AddSingleton<IMapperService, MapperService>();

            Assembly[] assemblies = new[]
{
                typeof(IMapperService).Assembly,
                Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly()
            }.Concat(additionalAssemblies).Distinct().ToArray();

            var mapperTypes = assemblies
                .SelectMany(a =>
                {
                    try { return a.GetTypes(); }
                    catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t != null)!; }
                })
                .Where(t => t != null && t.IsClass && !t.IsAbstract)
                .SelectMany(t => t.GetInterfaces()
                                  .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IMapper<,>))
                                  .Select(i => new { Impl = t, Interface = i }))
                .GroupBy(m => new {m.Impl, m.Interface})
                .Select(g => g.First())
                .ToList();

            foreach (var m in mapperTypes)
            {
                services.AddTransient(m.Interface, m.Impl);
            }

            services.AddHostedService<MapperRegistrationHostedService>();
        }
    }
}
