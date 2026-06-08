# GAuth

JWT authentication and refresh token management for ASP.NET Core Identity.

Adds a refresh token database table and services to generate, validate, and revoke JWT access tokens and refresh tokens. 
Designed for use with ASP.NET Core Identity but can be adapted to other user management systems.

---

### Registration

```csharp
builder.Services.AddGAuth<ApplicationUser, int, ApplicationDbContext>(options =>
{
    options.SecretKey      = builder.Configuration["Jwt:Key"]!;
    options.Issuer         = builder.Configuration["Jwt:Issuer"]!;
    options.Audience       = builder.Configuration["Jwt:Audience"]!;
    options.TokenExpiry    = TimeSpan.FromMinutes(60);
    options.RefreshExpiry  = TimeSpan.FromDays(7);
    options.CleanupInterval = TimeSpan.FromHours(24);
});
```

```csharp
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    base.OnModelCreating(modelBuilder);
    modelBuilder.AddGAuthEntities(); --> adds RefreshToken entity to the model
}
```

---

### Options

| Option | Default | Description |
|---|---|---|
| `SecretKey` | required | Secret key used to sign JWT tokens |
| `Issuer` | required | JWT issuer |
| `Audience` | required | JWT audience |
| `TokenExpiry` | `60 minutes` | How long access tokens are valid |
| `RefreshExpiry` | `7 days` | How long refresh tokens are valid |
| `CleanupInterval` | `24 hours` | How often expired refresh tokens are removed from the database |

---

### Token Service

Inject `ITokenService<TUser, TKey>` to generate and validate tokens:

```csharp
public class AuthController : ControllerBase
{
    private readonly ITokenService<ApplicationUser, int> _tokenService;

    public AuthController(ITokenService<ApplicationUser, int> tokenService)
        => _tokenService = tokenService;

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request, CancellationToken ct)
    {
        // validate user with UserManager / SignInManager
        // ...

        var accessToken  = await _tokenService.GenerateJwtTokenAsync(user);
        var refreshToken = _tokenService.GenerateRefreshToken();

        return Ok(new { accessToken, refreshToken });
    }
}
```

| Method | Description |
|---|---|
| `GenerateJwtTokenAsync(user)` | Generates a signed JWT access token with role claims |
| `GenerateRefreshToken()` | Generates a cryptographically secure refresh token string |
| `ValidateToken(token)` | Validates a JWT token and returns the `ClaimsPrincipal`, or null if invalid |

---

### Refresh Token Repository

Inject `IRefreshTokenRepository` to manage refresh tokens:

```csharp
[HttpPost("refresh")]
public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
{
    var token = await _refreshTokenRepo.GetAsync(request.RefreshToken, ct);

    if (token == null || !token.IsActive)
        return Unauthorized("Invalid or expired refresh token");

    var user = await _userManager.FindByIdAsync(token.UserId);
    if (user == null) return Unauthorized();

    await _refreshTokenRepo.RevokeAsync(request.RefreshToken, ct);

    var newAccessToken  = await _tokenService.GenerateJwtTokenAsync(user);
    var newRefreshToken = _tokenService.GenerateRefreshToken();

    await _refreshTokenRepo.AddAsync(new RefreshToken
    {
        Token     = newRefreshToken,
        UserId    = user.Id.ToString(),
        ExpiresAt = DateTime.UtcNow.Add(_options.RefreshExpiry)
    }, ct);

    return Ok(new { accessToken = newAccessToken, refreshToken = newRefreshToken });
}
```

| Method | Description |
|---|---|
| `GetAsync(token, ct)` | Fetches a refresh token by its value |
| `AddAsync(token, ct)` | Stores a new refresh token |
| `RevokeAsync(token, ct)` | Revokes a specific refresh token |
| `RevokeAllAsync(userId, ct)` | Revokes all refresh tokens for a user |
| `RemoveExpiredAsync(ct)` | Deletes all expired tokens — called automatically by the cleanup service |

---

### Token Validation

Use `ValidateToken` outside of middleware — for example in a WebSocket handler or background service:

```csharp
var principal = _tokenService.ValidateToken(token);
if (principal == null)
{
    // token is invalid or expired
}

var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
```

---

### Refresh Token Cleanup

Expired refresh tokens are removed automatically from the database on the configured `CleanupInterval`. No additional setup required.

---

### RefreshToken Entity

| Property | Description |
|---|---|
| `Token` | The refresh token string |
| `UserId` | The ID of the user the token belongs to |
| `CreatedAt` | When the token was issued |
| `ExpiresAt` | When the token expires |
| `IsRevoked` | Whether the token has been revoked |
| `RevokedAt` | When the token was revoked |
| `IsExpired` | Computed — true if current time is past `ExpiresAt` |
| `IsActive` | Computed — true if not revoked and not expired |