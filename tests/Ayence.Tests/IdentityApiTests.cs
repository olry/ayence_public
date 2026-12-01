using Ayence.Contracts.Events;
using Ayence.Identity.Mail;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Microsoft.AspNetCore.WebUtilities;

namespace Ayence.Tests;

public sealed class IdentityApiTests : IdentityTest
{
    [Fact]
    public async Task Registration_can_be_closed_or_limited_to_a_list_while_sign_in_stays_open()
    {
        var email = $"listed-{Guid.NewGuid():N}@example.com";
        Assert.True((await Factory.CreateClient().GetFromJsonAsync<JsonElement>("/v1/config")).GetProperty("registrationOpen").GetBoolean());

        using (var closed = Build(("Identity:Registration:Mode", "closed")))
        {
            var c = closed.CreateClient();
            Assert.False((await c.GetFromJsonAsync<JsonElement>("/v1/config")).GetProperty("registrationOpen").GetBoolean());
            var refused = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam" });
            Assert.Equal(HttpStatusCode.Forbidden, refused.StatusCode);
            Assert.Equal("registration_closed", (await refused.Json()).GetProperty("code").GetString());
        }

        using (var listed = Build(("Identity:Registration:Mode", "allowlist"), ("Identity:Registration:Allowlist", $" someone@example.com, {email.ToUpperInvariant()} ")))
        {
            var c = listed.CreateClient();
            Assert.True((await c.GetFromJsonAsync<JsonElement>("/v1/config")).GetProperty("registrationOpen").GetBoolean());
            var denied = await c.PostAsJsonAsync("/v1/register", new { email = $"stranger-{Guid.NewGuid():N}@example.com", password = "correct horse battery", displayName = "Sam" });
            Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
            Assert.Equal("registration_closed", (await denied.Json()).GetProperty("code").GetString());
            Assert.Equal(HttpStatusCode.Created, await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam" }).Status());
        }

        using (var closed = Build(("Identity:Registration:Mode", "closed")))
            Assert.Equal(HttpStatusCode.OK, await closed.CreateClient().PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" }).Status());
    }

    [Fact]
    public async Task Resending_the_verification_mail_waits_a_minute_between_sends()
    {
        var c = Factory.CreateClient();
        var token = await Register(c, $"again-{Guid.NewGuid():N}@example.com");
        var sent = Mail.Sent.Count;
        Assert.Equal(HttpStatusCode.Accepted, await c.SendAsync(Req(HttpMethod.Post, "/v1/email/resend", token, new { lang = "en" })).Status());
        Assert.Equal(sent + 1, Mail.Sent.Count);
        var again = await c.SendAsync(Req(HttpMethod.Post, "/v1/email/resend", token, new { lang = "en" }));
        Assert.Equal(HttpStatusCode.TooManyRequests, again.StatusCode);
        Assert.NotNull(again.Headers.RetryAfter);
        Assert.Equal(sent + 1, Mail.Sent.Count);
    }

    private static (string email, string token) LinkParams(EmailMessage m, string page)
    {
        var start = m.Body.IndexOf("http", StringComparison.Ordinal);
        var end = m.Body.IndexOfAny(['\n', '\r', ' '], start);
        var url = new Uri(m.Body[start..(end < 0 ? m.Body.Length : end)]);
        Assert.Contains($"/{page}", url.AbsolutePath);
        var q = QueryHelpers.ParseQuery(url.Query);
        return (q["email"]!, q["token"]!);
    }

    [Fact]
    public async Task Email_verification_and_password_reset_by_link()
    {
        var c = Factory.CreateClient();
        var phone = Factory.CreateClient();
        var email = $"alex-{Guid.NewGuid():N}@example.com";
        var token = await Register(c, email);
        Assert.Equal(HttpStatusCode.OK, await phone.PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" }).Status());

        var verifyMail = Assert.Single(Mail.Sent, m => m.Subject.Contains("Confirm"));
        Assert.Equal(email, verifyMail.To);
        var me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.False(me.GetProperty("emailConfirmed").GetBoolean());

        var (vEmail, vToken) = LinkParams(verifyMail, "verify-email");
        Assert.Equal(HttpStatusCode.BadRequest, await c.PostAsJsonAsync("/v1/email/verify", new { email = vEmail, token = "nope" }).Status());
        Assert.Equal(HttpStatusCode.NoContent, await c.PostAsJsonAsync("/v1/email/verify", new { email = vEmail, token = vToken }).Status());
        me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.True(me.GetProperty("emailConfirmed").GetBoolean());
        Assert.Equal(HttpStatusCode.NoContent, await c.SendAsync(Req(HttpMethod.Post, "/v1/email/resend", token, new { lang = "en" })).Status());

        var before = Mail.Sent.Count;
        Assert.Equal(HttpStatusCode.Accepted, await c.PostAsJsonAsync("/v1/password/forgot", new { email = $"nobody-{Guid.NewGuid():N}@example.com", lang = "fr" }).Status());
        Assert.Equal(before, Mail.Sent.Count);
        Assert.Equal(HttpStatusCode.Accepted, await c.PostAsJsonAsync("/v1/password/forgot", new { email, lang = "fr" }).Status());
        var resetMail = Mail.Sent.Last();
        Assert.Contains("Réinitialiser", resetMail.Subject);
        var (rEmail, rToken) = LinkParams(resetMail, "reset-password");

        Assert.Equal(HttpStatusCode.BadRequest, await c.PostAsJsonAsync("/v1/password/reset", new { email = rEmail, token = "nope", newPassword = "a brand new passphrase" }).Status());
        Assert.Equal(HttpStatusCode.BadRequest, await c.PostAsJsonAsync("/v1/password/reset", new { email = rEmail, token = rToken, newPassword = "short" }).Status());
        Assert.Equal(HttpStatusCode.NoContent, await c.PostAsJsonAsync("/v1/password/reset", new { email = rEmail, token = rToken, newPassword = "a brand new passphrase" }).Status());
        Assert.Equal(HttpStatusCode.BadRequest, await c.PostAsJsonAsync("/v1/password/reset", new { email = rEmail, token = rToken, newPassword = "another new passphrase" }).Status());

        Assert.Equal(HttpStatusCode.Unauthorized, await c.PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" }).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await phone.PostAsync("/v1/refresh", null).Status());
        Assert.Equal(HttpStatusCode.OK, await c.PostAsJsonAsync("/v1/login", new { email, password = "a brand new passphrase" }).Status());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        var kinds = await db.AuthEvents.Select(e => e.Kind).ToListAsync();
        Assert.Contains("email_verified", kinds);
        Assert.Contains("password_reset_requested", kinds);
        Assert.Contains("password_reset", kinds);
    }

    [Fact]
    public async Task Opening_the_verification_link_twice_at_once_confirms_the_address_both_times()
    {
        var c = Factory.CreateClient();
        var email = $"twice-{Guid.NewGuid():N}@example.com";
        var token = await Register(c, email);
        var (vEmail, vToken) = LinkParams(Assert.Single(Mail.Sent, m => m.To == email), "verify-email");

        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Factory.CreateClient().PostAsJsonAsync("/v1/email/verify", new { email = vEmail, token = vToken })));
        Assert.All(answers, r => Assert.Equal(HttpStatusCode.NoContent, r.StatusCode));
        Assert.True((await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json()).GetProperty("emailConfirmed").GetBoolean());
    }

    [Fact]
    public async Task Signing_up_and_changing_the_name_tell_the_other_services_the_name()
    {
        var c = Factory.CreateClient();
        var token = await Register(c, $"named-{Guid.NewGuid():N}@example.com", name: "Sam Lee");
        Assert.Equal(HttpStatusCode.OK, await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { school = "Somewhere" })).Status());
        Assert.Equal(HttpStatusCode.OK, await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { displayName = "Samira Lee" })).Status());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        var names = (await db.Outbox.Where(m => m.Type == nameof(UserProfileChanged)).OrderBy(m => m.OccurredAt).Select(m => m.Payload).ToListAsync())
            .Select(p => JsonDocument.Parse(p).RootElement.GetProperty("displayName").GetString()).ToList();
        Assert.Equal(["Sam Lee", "Samira Lee"], names);
    }

    [Fact]
    public async Task Onboarding_is_a_profile_patch_that_only_moves_forward()
    {
        var c = Factory.CreateClient();
        var email = $"new-{Guid.NewGuid():N}@example.com";
        var token = await Register(c, email);
        var me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.False(me.GetProperty("onboarded").GetBoolean());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("field").ValueKind);

        Assert.Equal(HttpStatusCode.BadRequest, await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { domain = "astrology" })).Status());
        var patched = await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { domain = "nursing", field = "  Respiratory nursing ", school = "Cégep du Vieux Montréal", onboarded = true }));
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        me = await patched.Json();
        Assert.Equal("Sam", me.GetProperty("displayName").GetString());
        Assert.Equal("nursing", me.GetProperty("domain").GetString());
        Assert.Equal("Respiratory nursing", me.GetProperty("field").GetString());
        Assert.Equal("Cégep du Vieux Montréal", me.GetProperty("school").GetString());
        Assert.True(me.GetProperty("onboarded").GetBoolean());

        me = await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { field = "", onboarded = false })).Json();
        Assert.Equal(JsonValueKind.Null, me.GetProperty("field").ValueKind);
        Assert.True(me.GetProperty("onboarded").GetBoolean());
        Assert.Equal(HttpStatusCode.BadRequest, await c.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { displayName = "" })).Status());
    }

    private static async Task<string> Register(HttpClient c, string email, string password = "correct horse battery", string name = "Sam")
    {
        var reg = await c.PostAsJsonAsync("/v1/register", new { email, password, displayName = name, termsVersion = "2026-09-06" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        return (await reg.Json()).GetProperty("accessToken").GetString()!;
    }

    [Fact]
    public async Task Accepting_new_terms_updates_the_version_on_the_account()
    {
        var c = Factory.CreateClient();
        var token = await Register(c, $"terms-{Guid.NewGuid():N}@example.com");
        var me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.Equal("2026-09-06", me.GetProperty("acceptedTermsVersion").GetString());
        var accepted = await c.SendAsync(Req(HttpMethod.Post, "/v1/me/terms", token, new { version = "2026-12-01" }));
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        Assert.Equal("2026-12-01", (await accepted.Json()).GetProperty("acceptedTermsVersion").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, await c.SendAsync(Req(HttpMethod.Post, "/v1/me/terms", token, new { version = "" })).Status());
    }

    [Fact]
    public async Task A_connection_token_reaches_only_the_connector_endpoints_until_revoked()
    {
        var c = Factory.CreateClient();
        var email = $"mcp-{Guid.NewGuid():N}@example.com";
        var token = await Register(c, email);
        var me = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token)).Json();
        Assert.Equal(JsonValueKind.String, me.GetProperty("passwordChangedAt").ValueKind);

        var created = await c.SendAsync(Req(HttpMethod.Post, "/v1/me/connections", token, new { name = "Claude Desktop" }));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var body = await created.Json();
        var connection = body.GetProperty("connection");
        var id = connection.GetProperty("id").GetGuid();
        var connectorToken = body.GetProperty("token").GetString()!;
        Assert.True(connection.GetProperty("active").GetBoolean());

        var touch = await c.SendAsync(Req(HttpMethod.Post, $"/v1/connections/{id}/touch", connectorToken));
        Assert.Equal(HttpStatusCode.NoContent, touch.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await c.SendAsync(Req(HttpMethod.Get, "/v1/me", connectorToken)).Status());
        Assert.Equal(HttpStatusCode.Forbidden, await c.SendAsync(Req(HttpMethod.Post, $"/v1/connections/{id}/touch", token)).Status());

        var list = await c.SendAsync(Req(HttpMethod.Get, "/v1/me/connections", token)).Json();
        Assert.Single(list.EnumerateArray());
        Assert.Equal(JsonValueKind.String, list[0].GetProperty("lastUsedAt").ValueKind);

        Assert.Equal(HttpStatusCode.NoContent, await c.SendAsync(Req(HttpMethod.Delete, $"/v1/me/connections/{id}", token)).Status());
        Assert.Equal(HttpStatusCode.Gone, await c.SendAsync(Req(HttpMethod.Post, $"/v1/connections/{id}/touch", connectorToken)).Status());
        Assert.Empty((await c.SendAsync(Req(HttpMethod.Get, "/v1/me/connections", token)).Json()).EnumerateArray());
    }

    [Fact]
    public async Task Register_sign_in_refresh_and_sign_out()
    {
        var c = Factory.CreateClient();
        var email = $"nurse-{Guid.NewGuid():N}@example.com";

        var weak = await c.PostAsJsonAsync("/v1/register", new { email, password = "short", displayName = "Sam" });
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);

        var reg = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam", termsVersion = "2026-09-06" });
        Assert.Equal(HttpStatusCode.Created, reg.StatusCode);
        Assert.Contains(reg.Headers.GetValues("Set-Cookie"), v => v.StartsWith("ayence_rt=") && v.Contains("httponly", StringComparison.OrdinalIgnoreCase));
        var session = await reg.Json();
        var token = session.GetProperty("accessToken").GetString()!;
        Assert.Equal("Sam", session.GetProperty("user").GetProperty("displayName").GetString());

        var dup = await c.PostAsJsonAsync("/v1/register", new { email, password = "correct horse battery", displayName = "Sam" });
        Assert.Equal(HttpStatusCode.BadRequest, dup.StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, await c.GetAsync("/v1/me").Status());
        var meRes = await c.SendAsync(Req(HttpMethod.Get, "/v1/me", token));
        Assert.Equal(HttpStatusCode.OK, meRes.StatusCode);
        Assert.Equal(email, (await meRes.Json()).GetProperty("email").GetString());

        var wrong = await c.PostAsJsonAsync("/v1/login", new { email, password = "not it at all" });
        var unknown = await c.PostAsJsonAsync("/v1/login", new { email = $"nobody-{Guid.NewGuid():N}@example.com", password = "not it at all" });
        Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(await wrong.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, await c.PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" }).Status());

        var refreshed = await c.PostAsync("/v1/refresh", null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        var token2 = (await refreshed.Json()).GetProperty("accessToken").GetString();
        Assert.False(string.IsNullOrEmpty(token2));

        Assert.Equal(HttpStatusCode.NoContent, await c.PostAsync("/v1/logout", null).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await c.PostAsync("/v1/refresh", null).Status());

        var jwks = await c.GetFromJsonAsync<JsonElement>("/.well-known/jwks.json");
        Assert.Equal("RS256", jwks.GetProperty("keys")[0].GetProperty("alg").GetString());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        var kinds = await db.AuthEvents.OrderBy(e => e.Id).Select(e => e.Kind).ToListAsync();
        Assert.Equal(["register", "login_failed", "login_failed", "login", "refresh", "logout"], kinds);
        Assert.Equal("2026-09-06", (await db.Users.SingleAsync(u => u.Email == email)).AcceptedTermsVersion);
    }

    [Fact]
    public async Task Refresh_reuse_within_the_grace_window_is_a_second_tab_and_after_it_is_theft()
    {
        var laptop = Factory.CreateClient();
        var email = $"sam-{Guid.NewGuid():N}@example.com";
        await Register(laptop, email);

        var raw = Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false });
        var login = await raw.PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var cookie = login.Headers.GetValues("Set-Cookie").Single(v => v.StartsWith("ayence_rt=")).Split(';')[0];
        HttpRequestMessage Replay() { var r = new HttpRequestMessage(HttpMethod.Post, "/v1/refresh"); r.Headers.Add("Cookie", cookie); return r; }

        Assert.Equal(HttpStatusCode.OK, await raw.SendAsync(Replay()).Status());
        Assert.Equal(HttpStatusCode.OK, await raw.SendAsync(Replay()).Status());
        Assert.Equal(HttpStatusCode.OK, await laptop.PostAsync("/v1/refresh", null).Status());

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
            var hash = TokenService.Hash(cookie["ayence_rt=".Length..]);
            var row = await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
            row.RevokedAt = DateTimeOffset.UtcNow.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.Equal(HttpStatusCode.Unauthorized, await raw.SendAsync(Replay()).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await laptop.PostAsync("/v1/refresh", null).Status());
    }

    [Fact]
    public async Task Account_self_service_sessions_and_deletion()
    {
        var laptop = Factory.CreateClient();
        var phone = Factory.CreateClient();
        var email = $"sam-{Guid.NewGuid():N}@example.com";
        var token = await Register(laptop, email);
        Assert.Equal(HttpStatusCode.OK, await phone.PostAsJsonAsync("/v1/login", new { email, password = "correct horse battery" }).Status());

        var sessions = await laptop.SendAsync(Req(HttpMethod.Get, "/v1/me/sessions", token)).Json();
        Assert.Equal(2, sessions.GetArrayLength());
        Assert.Equal(1, sessions.EnumerateArray().Count(s => s.GetProperty("current").GetBoolean()));

        var renamed = await laptop.SendAsync(Req(HttpMethod.Patch, "/v1/me", token, new { displayName = "Samuel" }));
        Assert.Equal("Samuel", (await renamed.Json()).GetProperty("displayName").GetString());
        var newEmail = $"samuel-{Guid.NewGuid():N}@example.com";
        Assert.Equal(HttpStatusCode.BadRequest, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/email", token, new { password = "wrong", newEmail })).Status());
        Assert.Equal(HttpStatusCode.OK, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/email", token, new { password = "correct horse battery", newEmail })).Status());

        Assert.Equal(HttpStatusCode.BadRequest, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/password", token, new { currentPassword = "nope", newPassword = "a much longer passphrase" })).Status());
        Assert.Equal(HttpStatusCode.NoContent, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/password", token, new { currentPassword = "correct horse battery", newPassword = "a much longer passphrase" })).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await phone.PostAsync("/v1/refresh", null).Status());
        Assert.Equal(HttpStatusCode.OK, await laptop.PostAsync("/v1/refresh", null).Status());
        Assert.Equal(HttpStatusCode.OK, await phone.PostAsJsonAsync("/v1/login", new { email = newEmail, password = "a much longer passphrase" }).Status());

        var again = await laptop.SendAsync(Req(HttpMethod.Get, "/v1/me/sessions", token)).Json();
        var other = again.EnumerateArray().Single(s => !s.GetProperty("current").GetBoolean()).GetProperty("id").GetInt64();
        Assert.Equal(HttpStatusCode.NoContent, await laptop.SendAsync(Req(HttpMethod.Delete, $"/v1/me/sessions/{other}", token)).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await phone.PostAsync("/v1/refresh", null).Status());
        var revoked = await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/sessions/revoke-others", token)).Json();
        Assert.Equal(0, revoked.GetProperty("revoked").GetInt32());

        var events = await laptop.SendAsync(Req(HttpMethod.Get, "/v1/me/events", token)).Json();
        var kinds = events.EnumerateArray().Select(e => e.GetProperty("kind").GetString()).ToList();
        Assert.Contains("password_changed", kinds);
        Assert.Contains("email_changed", kinds);
        Assert.Contains("session_revoked", kinds);
        Assert.DoesNotContain("refresh", kinds);

        Assert.Equal(HttpStatusCode.BadRequest, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/delete", token, new { password = "wrong" })).Status());
        Assert.Equal(HttpStatusCode.NoContent, await laptop.SendAsync(Req(HttpMethod.Post, "/v1/me/delete", token, new { password = "a much longer passphrase" })).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await phone.PostAsJsonAsync("/v1/login", new { email = newEmail, password = "a much longer passphrase" }).Status());
        Assert.Equal(HttpStatusCode.Unauthorized, await laptop.PostAsync("/v1/refresh", null).Status());
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        Assert.Equal(1, await db.Outbox.CountAsync(m => m.Type == nameof(UserDeleted)));
        Assert.Equal(0, await db.Users.CountAsync());
        Assert.Contains(await db.AuthEvents.Select(e => e.Kind).ToListAsync(), k => k == "account_deleted");
    }
}
