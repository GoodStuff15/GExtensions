using GMapper.Interface;
using System.Collections.Concurrent;

namespace GMapper.Services
{
    public class MapperService : IMapperService
    {
        private readonly ConcurrentDictionary<(Type Source, Type Destination), object> _mappers = new();

        public void RegisterMapper<TSource, TDestination>(IMapper<TSource, TDestination> mapper)
        {
            var key = (typeof(TSource), typeof(TDestination));
            _mappers[key] = mapper;
        }

        public TDestination Map<TSource, TDestination>(TSource source)
        {
            var key = (typeof(TSource), typeof(TDestination));
            if (_mappers.TryGetValue(key, out var mapperObj) && mapperObj is IMapper<TSource, TDestination> mapper)
            {
                return ((IMapper<TSource, TDestination>)mapper).Map(source);
            }
            throw new InvalidOperationException($"No mapper registered for {typeof(TSource).Name} to {typeof(TDestination).Name}");
        }

        public IEnumerable<TDestination> MapCollection<TSource, TDestination>(IEnumerable<TSource> source)
        {
            if (source == null) return Array.Empty<TDestination>();

            var key = (typeof(TSource), typeof(TDestination));
            if (!_mappers.TryGetValue(key, out var mapperObj) || mapperObj is not IMapper<TSource, TDestination> mapper)
            {
                throw new InvalidOperationException($"No mapper registered for {typeof(TSource).Name} to {typeof(TDestination).Name}");
            }

            return source.Select(mapper.Map);
        }

    }
}
