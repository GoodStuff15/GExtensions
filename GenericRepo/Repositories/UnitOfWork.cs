using GenericRepo.Interfaces;
using GenericRepo.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System.Collections.Concurrent;
using System.Numerics;

namespace GenericRepo.Repositories
{
    public class UnitOfWork : IUnitOfWork
    {
        private readonly DbContext _context;
        private readonly IServiceProvider _serviceProvider;
        private readonly ConcurrentDictionary<Type, object> _repoCache = new();
        private IDbContextTransaction? _currentTransaction;
        private readonly ICurrentUserService? _currentUserService;
        private readonly GenericRepoOptions _repoOptions;

        public UnitOfWork(DbContext context, IServiceProvider serviceProvider, GenericRepoOptions repoOptions, ICurrentUserService? currentUserService = null)
        {
            _context = context;
            _serviceProvider = serviceProvider;
            _repoOptions = repoOptions;
            _currentUserService = currentUserService;
        }

        // PRIVATE FIELDS FOR SPECIFIC REPOSITORIES

        // private GustavRepository? _gustavRepo;

        // PUBLIC PROPERTIES FOR SPECIFIC REPOSITORIES

        // public readonly GustavRepository Gustavs => _gustavRepo ??= new GustavRepository(_context, _repoOptions);

        public IGenericRepository<T> GetRepository<T>() where T : class
        {
            var type = typeof(T);

            var repoObj = _repoCache.GetOrAdd(type, t =>
            {
                // 1) Try container resolution for IGenericRepository<T> (open generic or explicit registration)
                var svc = _serviceProvider.GetService(typeof(IGenericRepository<T>));
                if (svc != null) return svc!;

                // 2) If container didn't provide one, keep existing concrete repo properties for known types

                // if (t == typeof(Gustav)) return Gustavs!;

                // 3) Fallback: create a GenericRepository<T> directly
                return new GenericRepository<T>(_context, _repoOptions);
            });

            return (IGenericRepository<T>)repoObj;
        }

        public async Task<bool> SaveChangesAsync(CancellationToken ct = default)
        {
            if (_repoOptions.UseSoftDelete)
                ApplySoftDeletes();

            if (_repoOptions.UseAuditFields)
                ApplyAuditFields();

            return await _context.SaveChangesAsync(ct) > 0;
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken ct = default)
        {
            _currentTransaction = await _context.Database.BeginTransactionAsync(ct);
            return _currentTransaction;
        }

        public async Task CommitTransactionAsync(CancellationToken ct = default)
        {
            if (_currentTransaction == null) throw new InvalidOperationException("No active transaction");
            await _context.SaveChangesAsync(ct);
            await _currentTransaction.CommitAsync(ct);
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }

        public async Task RollbackTransactionAsync(CancellationToken ct = default)
        {
            if (_currentTransaction == null) return;
            await _currentTransaction.RollbackAsync(ct);
            await _currentTransaction.DisposeAsync();
            _currentTransaction = null;
        }

        // Convenience method — handles begin/commit/rollback automatically
        public async Task ExecuteInTransactionAsync(Func<Task> action, CancellationToken ct = default)
        {
            await BeginTransactionAsync(ct);
            try
            {
                await action();
                await CommitTransactionAsync(ct);
            }
            catch
            {
                await RollbackTransactionAsync(ct);
                throw;
            }
        }

        // Example implementations for soft delete and audit fields — can be customized or extended as needed

        private void ApplySoftDeletes()
        {
            var softDeleteEntries = _context.ChangeTracker.Entries()
                .Where(e => e.Entity is ISoftDeletable && e.State == EntityState.Deleted);

            foreach (var entry in softDeleteEntries)
            {
                entry.State = EntityState.Modified;
                ((ISoftDeletable)entry.Entity).IsDeleted = true;
                ((ISoftDeletable)entry.Entity).DeletedAt = DateTime.UtcNow;
            }
        }

        private void ApplyAuditFields()
        {
            var auditEntries = _context.ChangeTracker.Entries<IAuditable>();
            var now = DateTime.UtcNow;
            var currentUser = _currentUserService?.UserId ?? "system";

            foreach (var entry in auditEntries)
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = currentUser;
                }

                if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = now;
                    entry.Entity.UpdatedBy = currentUser;
                }
            }
        }
    }
}
