using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Ayence.Identity.Domain;
using Microsoft.IdentityModel.Tokens;

namespace Ayence.Identity.Security;

public sealed record JwtOptions
{
    public string Issuer { get; init; } = "http://localhost:5103";
    public string Audience { get; init; } = "ayence";
    public int AccessMinutes { get; init; } = 15;
    public int RefreshDays { get; init; } = 30;
    public int RotationGraceSeconds { get; init; } = 10;
    public int ConnectionDays { get; init; } = 180;
}

public sealed class TokenService(SigningKeys keys, JwtOptions options)
{
    public JwtOptions Options => options;

    public (string token, DateTimeOffset expires) CreateAccessToken(AppUser user) =>
        Sign(TimeSpan.FromMinutes(options.AccessMinutes),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new("name", user.DisplayName),
            new("plan", user.Plan),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")));

    public (string token, DateTimeOffset expires) CreateConnectionToken(AppUser user, Guid connectionId) =>
        Sign(TimeSpan.FromDays(options.ConnectionDays),
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new("name", user.DisplayName),
            new("kind", ConnectionKind),
            new(JwtRegisteredClaimNames.Jti, connectionId.ToString()));

    private (string token, DateTimeOffset expires) Sign(TimeSpan lifetime, params Claim[] claims)
    {
        var now = DateTimeOffset.UtcNow;
        var expires = now.Add(lifetime);
        var jwt = new JwtSecurityToken(options.Issuer, options.Audience, claims, now.UtcDateTime, expires.UtcDateTime,
            new SigningCredentials(keys.Key, SecurityAlgorithms.RsaSha256));
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expires);
    }

    public const string ConnectionKind = "mcp";

    public static string NewRefreshToken() => Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

    public static string Hash(string token) => Convert.ToBase64String(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));
}
