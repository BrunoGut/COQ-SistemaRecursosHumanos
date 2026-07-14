using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Common.Contracts;
using Domain.Entities;
using Microsoft.Extensions.Options;

namespace Infrastructure.Security;

internal sealed class SignedTokenService : ITokenService
{
    private readonly AuthTokenOptions _options;

    public SignedTokenService(IOptions<AuthTokenOptions> options)
    {
        _options = options.Value;
    }

    public string CreateToken(Usuario usuario, IReadOnlyCollection<string> roles)
    {
        if (string.IsNullOrWhiteSpace(_options.Secret))
        {
            throw new InvalidOperationException("AuthToken:Secret no está configurado.");
        }

        var payload = new TokenPayload(
            usuario.Id,
            usuario.NombreUsuario,
            usuario.Nombre,
            usuario.Apellido,
            roles,
            _options.Issuer,
            DateTimeOffset.UtcNow.AddMinutes(_options.ExpirationMinutes).ToUnixTimeSeconds());

        var payloadJson = JsonSerializer.Serialize(payload);
        var payloadBase64 = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var signature = Sign(payloadBase64);

        return $"{payloadBase64}.{signature}";
    }

    public ClaimsPrincipal? ValidateToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(_options.Secret))
        {
            return null;
        }

        var parts = token.Split('.');
        if (parts.Length != 2)
        {
            return null;
        }

        var expectedSignature = Sign(parts[0]);
        if (!CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expectedSignature),
            Encoding.UTF8.GetBytes(parts[1])))
        {
            return null;
        }

        var payload = JsonSerializer.Deserialize<TokenPayload>(Encoding.UTF8.GetString(Base64UrlDecode(parts[0])));
        if (payload is null || payload.Issuer != _options.Issuer)
        {
            return null;
        }

        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() > payload.ExpiresAt)
        {
            return null;
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, payload.UserId.ToString()),
            new(ClaimTypes.Name, payload.UserName),
            new("given_name", payload.Name),
            new(ClaimTypes.Surname, payload.LastName)
        };

        claims.AddRange(payload.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var identity = new ClaimsIdentity(claims, "SignedToken");
        return new ClaimsPrincipal(identity);
    }

    private string Sign(string payloadBase64)
    {
        var secret = Encoding.UTF8.GetBytes(_options.Secret);
        using var hmac = new HMACSHA256(secret);
        return Base64UrlEncode(hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadBase64)));
    }

    private static string Base64UrlEncode(byte[] bytes)
    {
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    private static byte[] Base64UrlDecode(string value)
    {
        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + (4 - base64.Length % 4) % 4, '='));
    }

    private sealed record TokenPayload(
        int UserId,
        string UserName,
        string Name,
        string LastName,
        IReadOnlyCollection<string> Roles,
        string Issuer,
        long ExpiresAt);
}
