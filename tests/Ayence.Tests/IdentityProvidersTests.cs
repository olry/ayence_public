using System.Security.Claims;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Ayence.Tests;

public sealed class IdentityProvidersTests : IdentityTest
{
    private readonly FakeGoogle _google = new();

    protected override void Configure(IWebHostBuilder b)
    {
        base.Configure(b);
        b.UseSetting("Captcha:Provider", "turnstile");
        b.UseSetting("Captcha:SiteKey", "site-key-public");
        b.UseSetting("Captcha:Secret", "secret");
        b.UseSetting("Google:ClientId", "test-client");
        b.UseSetting("Google:ClientSecret", "test-secret");
        b.ConfigureServices(s =>
        {
            Replace<ICaptcha>(s, new FakeCaptcha());
            Replace<IGoogleTokens>(s, _google);
        });
    }

    [Fact]
    public async Task Google_obeys_the_registration_switch_for_new_accounts_only()
    {
        var listed = $"g-listed-{Guid.NewGuid():N}@example.com";
        _google.Codes["new"] = new GoogleIdentity("google-sub-new", $"g-new-{Guid.NewGuid():N}@example.com", true, "New");
        _google.Codes["listed"] = new GoogleIdentity("google-sub-listed", listed, true, "Listed");

        using (var allow = Build(("Identity:Registration:Mode", "allowlist"), ("Identity:Registration:Allowlist", listed)))
        {
            var c = allow.CreateClient();
            var refused = await Callback(c, "new");
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Equal("registration_closed", (await refused.Json()).GetProperty("code").GetString());
            Assert.Equal(HttpStatusCode.Created, await Callback(c, "listed").Status());
        }
        using (var closed = Build(("Identity:Registration:Mode", "closed")))
        {
            var c = closed.CreateClient();
            Assert.Equal(HttpStatusCode.Forbidden, await Callback(c, "new").Status());
            Assert.Equal(HttpStatusCode.OK, await Callback(c, "listed").Status());
        }
    }

    private sealed class FakeCaptcha : ICaptcha
    {
        public bool Enabled => true;
        public Task<bool> VerifyAsync(string? token, string? ip, CancellationToken ct) => Task.FromResult(token == "pass");
    }

    private sealed class FakeGoogle : IGoogleTokens
    {
        public Dictionary<string, GoogleIdentity> Codes { get; } = [];
        public string? LastVerifier { get; private set; }
        public string? LastRedirect { get; private set; }
        public Task<GoogleIdentity?> ExchangeAsync(string code, string codeVerifier, string redirectUri, CancellationToken ct)
        {
            LastVerifier = codeVerifier; LastRedirect = redirectUri;
            return Task.FromResult(Codes.GetValueOrDefault(code));
        }
    }

    [Fact]
    public async Task Registration_needs_the_captcha_when_it_is_on()
    {
        var c = Factory.CreateClient();
        var config = await c.GetFromJsonAsync<JsonElement>("/v1/config");
        Assert.True(config.GetProperty("google").GetBoolean());
        Assert.Equal("turnstile", config.GetProperty("captcha").GetProperty("provider").GetString());
        Assert.Equal("site-key-public", config.GetProperty("captcha").GetProperty("siteKey").GetString());

        var email = $"cap-{Guid.NewGuid():N}@example.com";
        var missing = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam" });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.Equal("captcha_failed", (await missing.Json()).GetProperty("code").GetString());
        var wrong = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam", captchaToken = "bot" });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        var ok = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam", captchaToken = "pass" });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
        Assert.True((await ok.Json()).GetProperty("user").GetProperty("hasPassword").GetBoolean());
    }

    [Fact]
    public async Task Google_creates_links_and_signs_in()
    {
        var c = Factory.CreateClient();

        var start = await c.PostAsJsonAsync("/v1/google/start", new { lang = "fr", termsVersion = "2026-09-06" });
        Assert.Equal(HttpStatusCode.OK, start.StatusCode);
        Assert.Contains(start.Headers.GetValues("Set-Cookie"), h => h.StartsWith("ayence_oauth=") && h.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        var url = new Uri((await start.Json()).GetProperty("url").GetString()!);
        Assert.Equal("accounts.google.com", url.Host);
        var q = QueryHelpers.ParseQuery(url.Query);
        Assert.Equal("test-client", q["client_id"]);
        Assert.Equal("http://localhost:5173/auth/google", q["redirect_uri"]);
        Assert.Equal("S256", q["code_challenge_method"]);
        var state = q["state"].ToString();
        Assert.True(state.Length >= 40);

        var bad = await c.PostAsJsonAsync("/v1/google/callback", new { code = "c1", state = "forged" });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Equal("google_state", (await bad.Json()).GetProperty("code").GetString());
        var spent = await c.PostAsJsonAsync("/v1/google/callback", new { code = "c1", state });
        Assert.Equal("google_expired", (await spent.Json()).GetProperty("code").GetString());

        var newEmail = $"g-{Guid.NewGuid():N}@example.com";
        _google.Codes["c1"] = new GoogleIdentity("google-sub-1", newEmail, true, "Alex Google");
        var created = await Callback(c, "c1");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var session = await created.Json();
        var user = session.GetProperty("user");
        Assert.Equal(newEmail, user.GetProperty("email").GetString());
        Assert.Equal("Alex Google", user.GetProperty("displayName").GetString());
        Assert.True(user.GetProperty("emailConfirmed").GetBoolean());
        Assert.False(user.GetProperty("hasPassword").GetBoolean());
        Assert.Equal("http://localhost:5173/auth/google", _google.LastRedirect);
        Assert.True(_google.LastVerifier?.Length >= 43);
        var id = user.GetProperty("id").GetString();
        var token = session.GetProperty("accessToken").GetString()!;
        Assert.Contains(created.Headers.GetValues("Set-Cookie"), h => h.StartsWith("ayence_rt="));

        Mail.Sent.Clear();
        Assert.Equal(HttpStatusCode.Accepted, await c.PostAsJsonAsync("/v1/password/forgot", new { email = newEmail, lang = "en" }).Status());
        var reminder = Assert.Single(Mail.Sent);
        Assert.Contains("signs in with Google", reminder.Subject);
        Assert.DoesNotContain("reset-password", reminder.Body);
        Assert.Contains("/login", reminder.Body);

        var again = await Callback(c, "c1");
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(id, (await again.Json()).GetProperty("user").GetProperty("id").GetString());
        Assert.Equal(HttpStatusCode.OK, await c.PostAsync("/v1/refresh", null).Status());

        Assert.Equal(HttpStatusCode.Unauthorized, await c.PostAsJsonAsync("/v1/login", new { email = newEmail, password = "anything at all" }).Status());
        Assert.Equal(HttpStatusCode.NoContent, await c.SendAsync(Req(HttpMethod.Post, "/v1/me/password", token, new { currentPassword = "", newPassword = "my first passphrase" })).Status());
        Assert.Equal(HttpStatusCode.OK, await c.PostAsJsonAsync("/v1/login", new { email = newEmail, password = "my first passphrase" }).Status());
        var me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.True(me.GetProperty("hasPassword").GetBoolean());

        var existing = $"e-{Guid.NewGuid():N}@example.com";
        var reg = await c.PostAsJsonAsync("/v1/register", new { email = existing, password = "correct horse battery", displayName = "Sam", captchaToken = "pass" });
        var existingId = (await reg.Json()).GetProperty("user").GetProperty("id").GetString();
        _google.Codes["c2"] = new GoogleIdentity("google-sub-2", existing.ToUpperInvariant(), true, "Sam G");
        var linked = await Callback(c, "c2");
        Assert.Equal(HttpStatusCode.OK, linked.StatusCode);
        var linkedUser = (await linked.Json()).GetProperty("user");
        Assert.Equal(existingId, linkedUser.GetProperty("id").GetString());
        Assert.Equal("Sam", linkedUser.GetProperty("displayName").GetString());
        Assert.True(linkedUser.GetProperty("emailConfirmed").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, await c.PostAsJsonAsync("/v1/login", new { email = existing, password = "correct horse battery" }).Status());

        _google.Codes["c3"] = new GoogleIdentity("google-sub-3", existing, false, null);
        var unverified = await Callback(c, "c3");
        Assert.Equal(HttpStatusCode.BadRequest, unverified.StatusCode);
        Assert.Equal("google_unverified", (await unverified.Json()).GetProperty("code").GetString());

        var refused = await Callback(c, "no-such-code");
        Assert.Equal("google_failed", (await refused.Json()).GetProperty("code").GetString());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        Assert.Equal(2, await db.UserLogins.CountAsync(l => l.LoginProvider == "Google"));
        var kinds = await db.AuthEvents.Select(e => e.Kind + ":" + (e.Detail ?? "")).ToListAsync();
        Assert.Contains("register:google", kinds);
        Assert.Contains("login:google", kinds);
        Assert.Contains("google_linked:", kinds);
    }

    [Fact]
    public void Google_id_token_is_checked_for_issuer_audience_and_expiry()
    {
        var now = DateTimeOffset.UtcNow;
        GoogleIdentity? Parse(string iss, string aud, DateTimeOffset exp, bool verified = true) => GoogleTokens.Parse(Token(iss, aud, exp, verified), "test-client", now);

        var good = Parse("https://accounts.google.com", "test-client", now.AddHours(1));
        Assert.NotNull(good);
        Assert.Equal(("sub-1", "alex@example.com", true, "Alex"), (good.Sub, good.Email, good.EmailVerified, good.Name));
        Assert.False(Parse("accounts.google.com", "test-client", now.AddHours(1), verified: false)!.EmailVerified);
        Assert.Null(Parse("https://evil.example", "test-client", now.AddHours(1)));
        Assert.Null(Parse("https://accounts.google.com", "someone-else", now.AddHours(1)));
        Assert.Null(Parse("https://accounts.google.com", "test-client", now.AddMinutes(-5)));
        Assert.Null(GoogleTokens.Parse("not a token", "test-client", now));
    }

    private static string Token(string iss, string aud, DateTimeOffset exp, bool verified) => new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
    {
        Issuer = iss, Audience = aud, Expires = exp.UtcDateTime, IssuedAt = exp.UtcDateTime.AddHours(-2), NotBefore = exp.UtcDateTime.AddHours(-2),
        Subject = new ClaimsIdentity([new Claim("sub", "sub-1"), new Claim("name", "Alex")]),
        Claims = new Dictionary<string, object> { ["email"] = "alex@example.com", ["email_verified"] = verified },
    });

    private static async Task<HttpResponseMessage> Callback(HttpClient c, string code)
    {
        var start = await c.PostAsJsonAsync("/v1/google/start", new { lang = "en", termsVersion = "2026-09-06" });
        var url = new Uri((await start.Json()).GetProperty("url").GetString()!);
        var state = QueryHelpers.ParseQuery(url.Query)["state"].ToString();
        return await c.PostAsJsonAsync("/v1/google/callback", new { code, state });
    }
}
