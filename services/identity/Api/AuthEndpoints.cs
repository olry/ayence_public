using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Identity.Domain;
using Ayence.Identity.Mail;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Ayence.Messaging;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Identity.Api;

public sealed record RegisterRequest(string Email, string Password, string DisplayName, string? TermsVersion, string? Lang, string? CaptchaToken);
public sealed record LoginRequest(string Email, string Password);
public sealed record UserDto(Guid Id, string Email, string DisplayName, string Plan, DateTimeOffset CreatedAt, bool EmailConfirmed, bool HasPassword, string? Domain, string? Field, string? School, bool Onboarded, DateTimeOffset? PasswordChangedAt, string? AcceptedTermsVersion);
public sealed record SessionDto(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);

public sealed record CookieOptionsConfig
{
    public string Path { get; init; } = "/api/identity/v1";
}

public static class AuthEndpoints
{
    public const string Cookie = "ayence_rt";

    private const string Generic = "Email or password is incorrect. After too many failed attempts an account is locked for 15 minutes.";

    public static void MapAuthApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapPost("/register", async (RegisterRequest body, UserManager<AppUser> users, BreachedPasswords breached, ICaptcha captcha, TokenService tokens, IdentityDb db, HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env, IEmailSender mail, AppOptions appOptions, RegistrationOptions registration, ILoggerFactory logs, CancellationToken ct) =>
        {
            if (!registration.Allows(body.Email)) return RegistrationOptions.Refused();
            if (captcha.Enabled && !await captcha.VerifyAsync(body.CaptchaToken, Audit.ClientIp(ctx), ct))
                return Results.BadRequest(new { code = "captcha_failed", message = "The human check did not pass. Try again." });
            if (string.IsNullOrWhiteSpace(body.DisplayName)) return Results.BadRequest(new { code = "name_required", message = "Name is required." });
            if (string.IsNullOrWhiteSpace(body.Email)) return Results.BadRequest(new { code = "email_required", message = "Email is required." });
            if (await breached.IsBreachedAsync(body.Password ?? "", ct))
                return Results.BadRequest(new { code = "password_breached", message = BreachedPasswords.Message });

            var now = DateTimeOffset.UtcNow;
            var user = new AppUser
            {
                Id = Guid.NewGuid(), UserName = body.Email.Trim(), Email = body.Email.Trim(), DisplayName = body.DisplayName.Trim(), CreatedAt = now,
                AcceptedTermsVersion = Audit.Trim(body.TermsVersion, 40), AcceptedTermsAt = body.TermsVersion is null ? null : now,
                PasswordChangedAt = now,
            };
            var result = await users.CreateAsync(user, body.Password ?? "");
            if (!result.Succeeded)
            {
                var duplicate = result.Errors.Any(e => e.Code.StartsWith("Duplicate"));
                var code = duplicate ? "email_taken" : result.Errors.Any(e => e.Code == "PasswordTooShort") ? "password_too_short" : result.Errors.Any(e => e.Code == "InvalidEmail") ? "email_invalid" : "invalid";
                var msg = duplicate ? "An account with that email already exists." : Describe(result);
                return Results.BadRequest(new { code, message = msg });
            }
            Audit.Record(db, ctx, AuthEventKinds.Register, user.Id);
            db.Enqueue(new UserProfileChanged(Guid.NewGuid(), now, new UserId(user.Id), user.DisplayName));
            var session = await Issue(user, tokens, db, ctx, cookie, env);
            await RecoveryEndpoints.TrySendVerification(user, users, mail, appOptions, body.Lang ?? "en", logs, ct);
            return Results.Created("/v1/me", session);
        });

        api.MapPost("/login", async (LoginRequest body, UserManager<AppUser> users, SignInManager<AppUser> signIn, IPasswordHasher<AppUser> hasher, DummyPassword dummy, TokenService tokens, IdentityDb db, HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env) =>
        {
            var user = await users.FindByEmailAsync((body.Email ?? "").Trim());
            if (user is null)
            {
                hasher.VerifyHashedPassword(dummy.User, dummy.Hash, body.Password ?? "");
                Audit.Record(db, ctx, AuthEventKinds.LoginFailed, null, "unknown email");
                await db.SaveChangesAsync();
                return Results.Json(new { code = "invalid_credentials", message = Generic }, statusCode: StatusCodes.Status401Unauthorized);
            }
            var check = await signIn.CheckPasswordSignInAsync(user, body.Password ?? "", lockoutOnFailure: true);
            if (!check.Succeeded)
            {
                Audit.Record(db, ctx, check.IsLockedOut ? AuthEventKinds.LoginLocked : AuthEventKinds.LoginFailed, user.Id);
                await db.SaveChangesAsync();
                return Results.Json(new { code = "invalid_credentials", message = Generic }, statusCode: StatusCodes.Status401Unauthorized);
            }
            Audit.Record(db, ctx, AuthEventKinds.Login, user.Id);
            return Results.Ok(await Issue(user, tokens, db, ctx, cookie, env));
        });

        api.MapPost("/refresh", async (HttpContext ctx, IdentityDb db, UserManager<AppUser> users, TokenService tokens, CookieOptionsConfig cookie, IHostEnvironment env) =>
        {
            var raw = ctx.Request.Cookies[Cookie];
            if (string.IsNullOrEmpty(raw)) return Results.Unauthorized();
            var now = DateTimeOffset.UtcNow;
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == TokenService.Hash(raw));
            if (stored is null || !stored.IsActive(now))
            {
                if (stored is { ReplacedByHash: not null, RevokedAt: { } rotatedAt } && now - rotatedAt <= TimeSpan.FromSeconds(tokens.Options.RotationGraceSeconds))
                {
                    var same = await users.FindByIdAsync(stored.UserId.ToString());
                    if (same is null) { ClearCookie(ctx, cookie); return Results.Unauthorized(); }
                    Audit.Record(db, ctx, AuthEventKinds.Refresh, same.Id, "within rotation grace");
                    return Results.Ok(await Issue(same, tokens, db, ctx, cookie, env, replacing: stored));
                }
                if (stored is { ReplacedByHash: not null })
                {
                    await RevokeSessions(db, stored.UserId);
                    Audit.Record(db, ctx, AuthEventKinds.RefreshReuse, stored.UserId, "all sessions revoked");
                    await db.SaveChangesAsync();
                }
                ClearCookie(ctx, cookie);
                return Results.Unauthorized();
            }
            var user = await users.FindByIdAsync(stored.UserId.ToString());
            if (user is null) { ClearCookie(ctx, cookie); return Results.Unauthorized(); }
            stored.RevokedAt = now;
            stored.LastUsedAt = now;
            Audit.Record(db, ctx, AuthEventKinds.Refresh, user.Id);
            return Results.Ok(await Issue(user, tokens, db, ctx, cookie, env, replacing: stored));
        });

        api.MapPost("/logout", async (HttpContext ctx, IdentityDb db, CookieOptionsConfig cookie) =>
        {
            var raw = ctx.Request.Cookies[Cookie];
            if (!string.IsNullOrEmpty(raw))
            {
                var hash = TokenService.Hash(raw);
                var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAt == null);
                if (stored is not null)
                {
                    stored.RevokedAt = DateTimeOffset.UtcNow;
                    Audit.Record(db, ctx, AuthEventKinds.Logout, stored.UserId);
                    await db.SaveChangesAsync();
                }
            }
            ClearCookie(ctx, cookie);
            return Results.NoContent();
        });

        api.MapGet("/config", (GoogleOptions google, CaptchaOptions captcha, RegistrationOptions registration) => Results.Ok(new
        {
            google = google.Enabled,
            registrationOpen = registration.Open,
            captcha = new { provider = captcha.Enabled ? captcha.Provider.ToLowerInvariant() : "none", siteKey = captcha.Enabled ? captcha.SiteKey : "" },
        }));

        app.MapGet("/.well-known/openid-configuration", (TokenService tokens) => Results.Ok(new
        {
            issuer = tokens.Options.Issuer,
            jwks_uri = $"{tokens.Options.Issuer}/.well-known/jwks.json",
            token_endpoint = $"{tokens.Options.Issuer}/v1/login",
            response_types_supported = new[] { "token" },
            subject_types_supported = new[] { "public" },
            id_token_signing_alg_values_supported = new[] { "RS256" },
        }));
        app.MapGet("/.well-known/jwks.json", (SigningKeys keys) => Results.Ok(keys.Jwks()));
    }

    internal static async Task<SessionDto> Issue(AppUser user, TokenService tokens, IdentityDb db, HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env, RefreshToken? replacing = null)
    {
        var now = DateTimeOffset.UtcNow;
        var (access, expires) = tokens.CreateAccessToken(user);
        var refresh = TokenService.NewRefreshToken();
        var row = new RefreshToken
        {
            UserId = user.Id, TokenHash = TokenService.Hash(refresh), CreatedAt = now, ExpiresAt = now.AddDays(tokens.Options.RefreshDays),
            Ip = Audit.ClientIp(ctx), UserAgent = Audit.Trim(ctx.Request.Headers.UserAgent.FirstOrDefault(), 300),
        };
        if (replacing is not null) { replacing.ReplacedByHash = row.TokenHash; row.CreatedAt = replacing.CreatedAt; }
        db.RefreshTokens.Add(row);
        await db.SaveChangesAsync();

        var options = SecureCookie(ctx, cookie, env);
        options.Expires = row.ExpiresAt;
        ctx.Response.Cookies.Append(Cookie, refresh, options);
        return new SessionDto(access, expires, ToDto(user));
    }

    internal static CookieOptions SecureCookie(HttpContext ctx, CookieOptionsConfig cookie, IHostEnvironment env) => new()
    {
        HttpOnly = true,
        Secure = ctx.Request.IsHttps || !env.IsDevelopment(),
        SameSite = SameSiteMode.Lax,
        Path = cookie.Path,
        IsEssential = true,
    };

    internal static Task<int> RevokeSessions(IdentityDb db, Guid userId, string? keepHash = null, CancellationToken ct = default) =>
        db.RefreshTokens.Where(t => t.UserId == userId && t.RevokedAt == null && t.TokenHash != keepHash)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow), ct);

    internal static string Describe(IdentityResult result) => string.Join(" ", result.Errors.Select(e => e.Description));

    internal static void ClearCookie(HttpContext ctx, CookieOptionsConfig cookie) => ctx.Response.Cookies.Delete(Cookie, new CookieOptions { Path = cookie.Path });

    internal static UserDto ToDto(AppUser u) => new(u.Id, u.Email ?? "", u.DisplayName, u.Plan, u.CreatedAt, u.EmailConfirmed, u.PasswordHash is not null, u.Domain, u.Field, u.School, u.OnboardedAt is not null, u.PasswordChangedAt, u.AcceptedTermsVersion);
}

public sealed class DummyPassword
{
    public AppUser User { get; } = new() { Id = Guid.Empty, UserName = "nobody", Email = "nobody@invalid" };
    public string Hash { get; }
    public DummyPassword() => Hash = new PasswordHasher<AppUser>().HashPassword(User, Guid.NewGuid().ToString("N"));
}
