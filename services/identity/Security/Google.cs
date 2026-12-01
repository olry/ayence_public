using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Ayence.Identity.Security;

public sealed record GoogleOptions
{
    public string ClientId { get; init; } = "";
    public string ClientSecret { get; init; } = "";
    public string RedirectPath { get; init; } = "/auth/google";

    public bool Enabled => ClientId.Length > 0 && ClientSecret.Length > 0;
}

public sealed record GoogleIdentity(string Sub, string Email, bool EmailVerified, string? Name);

public interface IGoogleTokens
{
    Task<GoogleIdentity?> ExchangeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct);
}

public sealed class GoogleTokens(HttpClient http, GoogleOptions options, ILogger<GoogleTokens> log) : IGoogleTokens
{
    private static readonly JsonWebTokenHandler Handler = new();

    public async Task<GoogleIdentity?> ExchangeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct)
    {
        var form = new Dictionary<string, string>
        {
            ["code"] = code,
            ["client_id"] = options.ClientId,
            ["client_secret"] = options.ClientSecret,
            ["redirect_uri"] = redirectUri,
            ["grant_type"] = "authorization_code",
            ["code_verifier"] = codeVerifier,
        };
        using var res = await http.PostAsync("token", new FormUrlEncodedContent(form), ct);
        var body = await res.Content.ReadAsStringAsync(ct);
        if (!res.IsSuccessStatusCode)
        {
            log.LogWarning("google token exchange answered {Status}: {Body}", (int)res.StatusCode, body.Length > 300 ? body[..300] : body);
            return null;
        }
        using var doc = JsonDocument.Parse(body);
        if (!doc.RootElement.TryGetProperty("id_token", out var idToken) || idToken.ValueKind != JsonValueKind.String) return null;
        return Parse(idToken.GetString()!, options.ClientId, DateTimeOffset.UtcNow, log);
    }

    public static GoogleIdentity? Parse(string idToken, string clientId, DateTimeOffset now, ILogger? log = null)
    {
        if (!Handler.CanReadToken(idToken)) return null;
        var jwt = Handler.ReadJsonWebToken(idToken);
        if (jwt.Issuer is not ("https://accounts.google.com" or "accounts.google.com")) { log?.LogWarning("google id token from issuer {Issuer}", jwt.Issuer); return null; }
        if (!jwt.Audiences.Contains(clientId)) { log?.LogWarning("google id token for another audience"); return null; }
        if (jwt.ValidTo < now.UtcDateTime.AddSeconds(-30)) { log?.LogWarning("google id token expired"); return null; }
        var sub = jwt.Subject;
        var email = jwt.TryGetPayloadValue<string>("email", out var e) ? e : null;
        if (string.IsNullOrEmpty(sub) || string.IsNullOrEmpty(email)) return null;
        var verified = jwt.TryGetPayloadValue<bool>("email_verified", out var v) && v;
        var name = jwt.TryGetPayloadValue<string>("name", out var n) ? n : null;
        return new GoogleIdentity(sub, email, verified, name);
    }
}
