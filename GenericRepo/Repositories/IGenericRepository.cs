using GenericRepo.Dtos;
using System.Linq.Expressions;

namespace GenericRepo.Repositories
{
    public interface IGenericRepository<T> where T : class
    {
        Task<PagedResult<TResult>> ListAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                     int page = 1,
                                                     int pageSize = 20,
                                                     Expression<Func<T, bool>>? filter = null,
                                                     Func<IQueryable<T>, IQueryable<T>>? include = null,
                                                     Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
                                                     CancellationToken ct = default);

        Task<IEnumerable<TResult>> SelectAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                        Expression<Func<T, bool>>? filter = null,
                                                        Func<IQueryable<T>, IQueryable<T>>? include = null,
                                                        CancellationToken ct = default);

        Task<TResult?> SelectFirstAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                 Expression<Func<T, bool>>? filter = null,
                                                 Func<IQueryable<T>, IQueryable<T>>? include = null,
                                                 CancellationToken ct = default);

        Task<T?> GetByIdAsync(int id, CancellationToken ct = default);
        Task<T?> GetByIdAsync(int id, Func<IQueryable<T>, IQueryable<T>> include, CancellationToken ct = default);
        Task<IEnumerable<T>> GetLambdaAsync(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            CancellationToken ct = default);
        Task AddAsync(T entity, CancellationToken ct = default);
        Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default);
        void Update(T entity);
        void UpdateRange(IEnumerable<T> entities);
        void Delete(T entity);
        void DeleteRange(IEnumerable<T> entities);
        void DeleteRange(Expression<Func<T, bool>> predicate);
        Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);
        Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default);
    }
}
