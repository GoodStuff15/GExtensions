namespace GMapper.Interface
{
    public interface IMapper<TSource, TDestination>
    {
        TDestination Map(TSource source);
    }
}
