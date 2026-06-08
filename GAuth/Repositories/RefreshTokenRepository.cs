using GAuth.Entities;
using Microsoft.EntityFrameworkCore;

namespace GAuth.Repositories
{
    public class RefreshTokenRepository : IRefreshTokenRepository
    {
        private readonly DbContext _context;

        public RefreshTokenRepository(DbContext context)
            => _context = context;

        public async Task<RefreshToken?> GetAsync(string token, CancellationToken ct)
            => await _context.Set<RefreshToken>()
                .FirstOrDefaultAsync(rt => rt.Token == token, ct);

        public async Task AddAsync(RefreshToken token, CancellationToken ct)
        {
            token.CreatedAt = DateTime.UtcNow;
            await _context.Set<RefreshToken>().AddAsync(token, ct);
            await _context.SaveChangesAsync(ct);
        }

        public async Task RevokeAllAsync(string userId, CancellationToken ct)
        {
            var tokens = await _context.Set<RefreshToken>()
                .Where(rt => rt.UserId == userId && !rt.IsRevoked)
                .ToListAsync(ct);

            foreach (var token in tokens)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync(ct);
        }

        public async Task RevokeAsync(string token, CancellationToken ct)
        {
            var refreshToken = await GetAsync(token, ct);
            if (refreshToken == null) return;

            refreshToken.IsRevoked = true;
            refreshToken.RevokedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
        }

        public async Task RemoveExpiredAsync(CancellationToken ct)
        {
            var expired = await _context.Set<RefreshToken>()
                .Where(rt => rt.ExpiresAt < DateTime.UtcNow)
                .ToListAsync(ct);

            _context.Set<RefreshToken>().RemoveRange(expired);
            await _context.SaveChangesAsync(ct);
        }
    }
}
