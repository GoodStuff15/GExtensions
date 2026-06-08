using GAuth.Entities;

namespace GAuth.Repositories
{
    public interface IRefreshTokenRepository
    {
        Task<RefreshToken?> GetAsync(string token, CancellationToken ct);
        
        Task AddAsync(RefreshToken token, CancellationToken ct);
        
        Task RevokeAllAsync(string userId, CancellationToken ct);

        Task RevokeAsync(string token, CancellationToken ct);

        Task RemoveExpiredAsync(CancellationToken ct);
    }
}
