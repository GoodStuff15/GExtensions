using GenericRepo.Dtos;
using GenericRepo.Options;
using GenericRepo.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace GenericRepo
{
    public class GenericRepository<T> : IGenericRepository<T> where T : class
    {
        private readonly DbContext _context;
        protected readonly DbSet<T> _dbSet;
        private readonly GenericRepoOptions _repoOptions;


        public GenericRepository(DbContext context, GenericRepoOptions repoOptions)
        {
            _context = context;
            _dbSet = _context.Set<T>();
            _repoOptions = repoOptions;
        }

        public async Task<IEnumerable<TResult>> SelectAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                                    Expression<Func<T, bool>>? filter = null,
                                                                    Func<IQueryable<T>, IQueryable<T>>? include = null,
                                                                    CancellationToken ct = default)
        {
            var query = BuildQuery(filter, include);
            return await query.Select(selector).ToListAsync(ct);
        }

        public async Task<TResult?> SelectFirstAsync<TResult>(
            Expression<Func<T, TResult>> selector,
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            CancellationToken ct = default)
        {
            var query = BuildQuery(filter, include);
            return await query.Select(selector).FirstOrDefaultAsync(ct);
        }

        public async Task<PagedResult<TResult>> ListAsync<TResult>(Expression<Func<T, TResult>> selector,
                                                                  int page = 1,
                                                                  int pageSize = 20,
                                                                  Expression<Func<T, bool>>? filter = null,
                                                                  Func<IQueryable<T>, IQueryable<T>>? include = null,
                                                                  Func<IQueryable<T>, IOrderedQueryable<T>>? orderBy = null,
                                                                  CancellationToken ct = default)
        {
            var query = BuildQuery(filter, include);

            if (orderBy != null)
                query = orderBy(query);

            var totalCount = await query.CountAsync(ct);

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(selector)
                .ToListAsync(ct);

            return new PagedResult<TResult>
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = Math.Min(pageSize, _repoOptions.MaxPageSize)
            };
        }

        public async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        {
            return await _dbSet
                .FirstOrDefaultAsync(x => EF.Property<int>(x, "Id") == id, ct);
        }

        public async Task<T?> GetByIdAsync(int id, Func<IQueryable<T>, IQueryable<T>> include, CancellationToken ct = default)
        {
            return await include(_dbSet)
                .FirstOrDefaultAsync(x => EF.Property<int>(x, "Id") == id, ct);
        }

        public async Task<IEnumerable<T>> GetLambdaAsync(
            Expression<Func<T, bool>>? filter = null,
            Func<IQueryable<T>, IQueryable<T>>? include = null,
            CancellationToken ct = default)
        {
            var query = BuildQuery(filter, include);
            return await query.ToListAsync(ct);
        }

        public async Task AddAsync(T entity, CancellationToken ct = default)
            => await _dbSet.AddAsync(entity, ct);

        public async Task AddRangeAsync(IEnumerable<T> entities, CancellationToken ct = default)
            => await _dbSet.AddRangeAsync(entities, ct);

        public void Update(T entity)
            => _dbSet.Update(entity);

        public void UpdateRange(IEnumerable<T> entities)
            => _dbSet.UpdateRange(entities);

        public void Delete(T entity)
            => _dbSet.Remove(entity);

        public void DeleteRange(IEnumerable<T> entities)
            => _dbSet.RemoveRange(entities);

        public void DeleteRange(Expression<Func<T, bool>> predicate)
        {
            var entities = _dbSet.Where(predicate);
            _dbSet.RemoveRange(entities);
        }

        public async Task<bool> ExistsAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => await _dbSet.AnyAsync(predicate, ct);

        public async Task<int> CountAsync(Expression<Func<T, bool>>? predicate = null, CancellationToken ct = default)
            => predicate == null
                ? await _dbSet.CountAsync(ct)
                : await _dbSet.CountAsync(predicate, ct);

        private IQueryable<T> BuildQuery(Expression<Func<T, bool>>? filter = null,
                                         Func<IQueryable<T>, IQueryable<T>>? include = null)
        {
            IQueryable<T> query = _repoOptions.NoTrackingByDefault
                ? _dbSet.AsNoTracking()
                : _dbSet;

            if (include != null)
            {
                query = include(query);
            }

            if (filter != null)
            {
                query = query.Where(filter);
            }

            return query;
        }
    }
}
