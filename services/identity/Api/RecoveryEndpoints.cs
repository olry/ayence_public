using Ayence.Identity.Domain;
using Ayence.Identity.Mail;
using Ayence.Identity.Persistence;
using Ayence.Identity.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Ayence.Identity.Api;

public sealed record ForgotPassword(string Email, string? Lang);
public sealed record ResetPassword(string Email, string Token, string NewPassword);
public sealed record VerifyEmail(string Email, string Token);
public sealed record ResendVerification(string? Lang);

public sealed record AppOptions
{
    public string BaseUrl { get; init; } = "http://localhost:5173";
    public string Name { get; init; } = "Ayence";
}

public static class RecoveryEndpoints
{
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);
    private const string ResetInvalid = "This link is invalid or has expired. Request a new one.";
    private const string VerifyInvalid = "This link is invalid or has expired.";

    public static void MapRecoveryApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1");

        api.MapPost("/password/forgot", async (ForgotPassword body, UserManager<AppUser> users, IEmailSender mail, AppOptions appOptions, IdentityDb db, HttpContext ctx, CancellationToken ct) =>
        {
            var user = await users.FindByEmailAsync((body.Email ?? "").Trim());
            if (user is not null)
            {
                if (user.PasswordHash is null)
                {
                    await mail.SendAsync(Templates.SignsInWithGoogle(user.Email!, user.DisplayName, appOptions.BaseUrl.TrimEnd('/') + "/login", body.Lang ?? "en", appOptions.Name), ct);
                    Audit.Record(db, ctx, AuthEventKinds.PasswordResetRequested, user.Id, "google-only account: sign-in reminder sent");
                    await db.SaveChangesAsync(ct);
                    return Results.Accepted();
                }
                var token = await users.GeneratePasswordResetTokenAsync(user);
                var link = Link(appOptions, "reset-password", user.Email!, token);
                await mail.SendAsync(Templates.PasswordReset(user.Email!, user.DisplayName, link, body.Lang ?? "en", appOptions.Name), ct);
                Audit.Record(db, ctx, AuthEventKinds.PasswordResetRequested, user.Id);
                await db.SaveChangesAsync(ct);
            }
            return Results.Accepted();
        });

        api.MapPost("/password/reset", async (ResetPassword body, UserManager<AppUser> users, BreachedPasswords breached, IdentityDb db, HttpContext ctx, CancellationToken ct) =>
        {
            var user = await users.FindByEmailAsync((body.Email ?? "").Trim());
            if (user is null) return Results.BadRequest(new { code = "reset_invalid", message = ResetInvalid });
            if (await breached.IsBreachedAsync(body.NewPassword ?? "", ct))
                return Results.BadRequest(new { code = "password_breached", message = BreachedPasswords.Message });

            var result = await users.ResetPasswordAsync(user, body.Token ?? "", body.NewPassword ?? "");
            if (!result.Succeeded)
            {
                var code = result.Errors.Any(e => e.Code == "PasswordTooShort") ? "password_too_short" : "reset_invalid";
                var message = code == "reset_invalid" ? ResetInvalid : AuthEndpoints.Describe(result);
                return Results.BadRequest(new { code, message });
            }
            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await users.UpdateAsync(user);
            await AuthEndpoints.RevokeSessions(db, user.Id, ct: ct);
            Audit.Record(db, ctx, AuthEventKinds.PasswordReset, user.Id, "all sessions signed out");
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        api.MapPost("/email/verify", async (VerifyEmail body, UserManager<AppUser> users, IdentityDb db, HttpContext ctx, CancellationToken ct) =>
        {
            var user = await users.FindByEmailAsync((body.Email ?? "").Trim());
            if (user is null) return Results.BadRequest(new { code = "verify_invalid", message = VerifyInvalid });
            if (user.EmailConfirmed) return Results.NoContent();
            var result = await users.ConfirmEmailAsync(user, body.Token ?? "");
            if (!result.Succeeded)
            {
                db.ChangeTracker.Clear();
                if (await db.Users.AsNoTracking().AnyAsync(u => u.Id == user.Id && u.EmailConfirmed && u.Email == user.Email, ct)) return Results.NoContent();
                return Results.BadRequest(new { code = "verify_invalid", message = VerifyInvalid });
            }
            Audit.Record(db, ctx, AuthEventKinds.EmailVerified, user.Id);
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        });

        api.MapPost("/email/resend", async (ResendVerification body, HttpContext ctx, UserManager<AppUser> users, IEmailSender mail, AppOptions appOptions, IMemoryCache cache, CancellationToken ct) =>
        {
            var sub = ctx.User.FindFirst("sub")?.Value;
            var user = sub is null ? null : await users.FindByIdAsync(sub);
            if (user is null) return Results.Unauthorized();
            if (user.EmailConfirmed) return Results.NoContent();
            var key = $"resend:{user.Id}";
            if (cache.TryGetValue(key, out DateTimeOffset until))
            {
                ctx.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling((until - DateTimeOffset.UtcNow).TotalSeconds)).ToString();
                return Results.Json(new { code = "resend_cooldown", message = "A verification mail was just sent. Wait a minute before asking for another." }, statusCode: StatusCodes.Status429TooManyRequests);
            }
            await SendVerification(user, users, mail, appOptions, body.Lang ?? "en", ct);
            cache.Set(key, DateTimeOffset.UtcNow.Add(ResendCooldown), ResendCooldown);
            return Results.Accepted();
        }).RequireAuthorization();
    }

    public static async Task SendVerification(AppUser user, UserManager<AppUser> users, IEmailSender mail, AppOptions appOptions, string lang, CancellationToken ct)
    {
        var token = await users.GenerateEmailConfirmationTokenAsync(user);
        var link = Link(appOptions, "verify-email", user.Email!, token);
        await mail.SendAsync(Templates.VerifyEmail(user.Email!, user.DisplayName, link, lang, appOptions.Name), ct);
    }

    public static async Task TrySendVerification(AppUser user, UserManager<AppUser> users, IEmailSender mail, AppOptions appOptions, string lang, ILoggerFactory logs, CancellationToken ct)
    {
        try { await SendVerification(user, users, mail, appOptions, lang, ct); }
        catch (Exception ex) { logs.CreateLogger("Ayence.Identity.Mail").LogWarning(ex, "verification mail failed for {UserId}", user.Id); }
    }

    private static string Link(AppOptions app, string page, string email, string token) =>
        $"{app.BaseUrl.TrimEnd('/')}/{page}?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
}
