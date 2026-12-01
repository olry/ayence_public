using System.Security.Cryptography;
using System.Text.Json;
using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Identity.Domain;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Ayence.Messaging;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;

namespace Ayence.Identity.Api;

public sealed record GoogleStart(string? Lang, string? TermsVersion);
public sealed record GoogleCallback(string Code, string State);

public static class GoogleEndpoints
{
    public const string Provider = "Google";
    public const string Cookie = "ayence_oauth";
    private const string Purpose = "google-oauth";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    private sealed record Pending(string State, string Verifier, string Lang, string? Terms);

    public static void MapGoogleApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1/google");

        api.MapPost("/start", (GoogleStart body, GoogleOptions google, AppOptions appOptions, IDataProtectionProvider protection, HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env) =>
        {
            if (!google.Enabled) return Off();
            var state = Random(32);
            var verifier = Random(48);
            var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(System.Text.Encoding.ASCII.GetBytes(verifier)));
            var pending = new Pending(state, verifier, body.Lang is "fr" ? "fr" : "en", Audit.Trim(body.TermsVersion, 40));
            var options = AuthEndpoints.SecureCookie(ctx, cookie, env);
            options.MaxAge = Lifetime;
            ctx.Response.Cookies.Append(Cookie, Protector(protection).Protect(JsonSerializer.Serialize(pending), Lifetime), options);
            var url = QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth", new Dictionary<string, string?>
            {
                ["client_id"] = google.ClientId,
                ["redirect_uri"] = RedirectUri(appOptions, google),
                ["response_type"] = "code",
                ["scope"] = "openid email profile",
                ["state"] = state,
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256",
                ["prompt"] = "select_account",
            });
            return Results.Ok(new { url });
        });

        api.MapPost("/callback", async (GoogleCallback body, GoogleOptions google, AppOptions appOptions, IGoogleTokens exchange, IDataProtectionProvider protection, UserManager<AppUser> users, TokenService tokens, IdentityDb db, HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env, RegistrationOptions registration, CancellationToken ct) =>
        {
            if (!google.Enabled) return Off();
            var raw = ctx.Request.Cookies[Cookie];
            ctx.Response.Cookies.Delete(Cookie, new CookieOptions { Path = cookie.Path });
            Pending? pending = null;
            if (!string.IsNullOrEmpty(raw))
            {
                try { pending = JsonSerializer.Deserialize<Pending>(Protector(protection).Unprotect(raw)); }
                catch (CryptographicException) { pending = null; }
            }
            if (pending is null) return Results.BadRequest(new { code = "google_expired", message = "This sign-in attempt has expired. Start again." });
            if (string.IsNullOrEmpty(body.State) || !CryptographicOperations.FixedTimeEquals(System.Text.Encoding.ASCII.GetBytes(body.State), System.Text.Encoding.ASCII.GetBytes(pending.State)))
                return Results.BadRequest(new { code = "google_state", message = "This sign-in attempt did not come back the way it left. Start again." });
            if (string.IsNullOrEmpty(body.Code)) return Results.BadRequest(new { code = "google_failed", message = "Google did not sign you in." });

            var who = await exchange.ExchangeAsync(body.Code, pending.Verifier, RedirectUri(appOptions, google), ct);
            if (who is null) return Results.BadRequest(new { code = "google_failed", message = "Google did not sign you in." });

            var user = await users.FindByLoginAsync(Provider, who.Sub);
            if (user is not null)
            {
                Audit.Record(db, ctx, AuthEventKinds.Login, user.Id, "google");
                return Results.Ok(await AuthEndpoints.Issue(user, tokens, db, ctx, cookie, env));
            }

            if (!who.EmailVerified) return Results.BadRequest(new { code = "google_unverified", message = "The email on that Google account is not verified, so it cannot be used to sign in here." });

            user = await users.FindByEmailAsync(who.Email);
            if (user is not null)
            {
                var linked = await users.AddLoginAsync(user, new UserLoginInfo(Provider, who.Sub, Provider));
                if (!linked.Succeeded) return Results.BadRequest(new { code = "google_failed", message = AuthEndpoints.Describe(linked) });
                if (!user.EmailConfirmed) { user.EmailConfirmed = true; await users.UpdateAsync(user); }
                Audit.Record(db, ctx, AuthEventKinds.GoogleLinked, user.Id);
                Audit.Record(db, ctx, AuthEventKinds.Login, user.Id, "google");
                return Results.Ok(await AuthEndpoints.Issue(user, tokens, db, ctx, cookie, env));
            }

            if (!registration.Allows(who.Email)) return RegistrationOptions.Refused();
            var now = DateTimeOffset.UtcNow;
            user = new AppUser
            {
                Id = Guid.NewGuid(), UserName = who.Email, Email = who.Email, EmailConfirmed = true,
                DisplayName = Audit.Trim(string.IsNullOrWhiteSpace(who.Name) ? who.Email.Split('@')[0] : who.Name.Trim(), 80) ?? "", CreatedAt = now,
                AcceptedTermsVersion = pending.Terms, AcceptedTermsAt = pending.Terms is null ? null : now,
            };
            var created = await users.CreateAsync(user);
            if (created.Succeeded) created = await users.AddLoginAsync(user, new UserLoginInfo(Provider, who.Sub, Provider));
            if (!created.Succeeded) return Results.BadRequest(new { code = "google_failed", message = AuthEndpoints.Describe(created) });
            Audit.Record(db, ctx, AuthEventKinds.Register, user.Id, "google");
            db.Enqueue(new UserProfileChanged(Guid.NewGuid(), now, new UserId(user.Id), user.DisplayName));
            return Results.Created("/v1/me", await AuthEndpoints.Issue(user, tokens, db, ctx, cookie, env));
        });
    }

    internal static string RedirectUri(AppOptions app, GoogleOptions google) => app.BaseUrl.TrimEnd('/') + "/" + google.RedirectPath.TrimStart('/');

    private static IResult Off() =>
        Results.Json(new { code = "google_off", message = "Google sign-in is not available." }, statusCode: StatusCodes.Status503ServiceUnavailable);

    private static ITimeLimitedDataProtector Protector(IDataProtectionProvider protection) =>
        protection.CreateProtector(Purpose).ToTimeLimitedDataProtector();

    private static string Random(int bytes) => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(bytes));
}
