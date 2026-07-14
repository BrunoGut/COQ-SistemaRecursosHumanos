namespace Infrastructure.Security;

public sealed class AuthTokenOptions
{
    public string Issuer { get; set; } = "HorasExtras";
    public string Secret { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;
}
