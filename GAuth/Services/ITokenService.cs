using System.Security.Claims;

namespace GAuth.Services
{
    public interface ITokenService<TUser, TKey>
    {
        Task<string> GenerateJwtTokenAsync(TUser user);
        string GenerateRefreshToken();

        Task RevokeAllUserRefreshTokensAsync(string userId, CancellationToken ct);
        ClaimsPrincipal? ValidateToken(string token);
    }
}
