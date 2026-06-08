using GMapper.Interface;

namespace GMapper.Services
{
    public interface IMapperService
    {
        void RegisterMapper<TSource, TDestination>(IMapper<TSource, TDestination> mapper);
        TDestination Map<TSource, TDestination>(TSource source);
        IEnumerable<TDestination> MapCollection<TSource, TDestination>(IEnumerable<TSource> source);
    }
}

