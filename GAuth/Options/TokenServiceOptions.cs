namespace GAuth.Options
{
    public class TokenServiceOptions
    {
        public string SecretKey { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Audience { get; set; } = string.Empty;
        public TimeSpan TokenExpiry { get; set; } = TimeSpan.FromHours(1);
        public TimeSpan RefreshExpiry { get; set; } = TimeSpan.FromDays(7);

        public TimeSpan CleanupInterval { get; set; } = TimeSpan.FromHours(24);
    }
}
