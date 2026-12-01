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

public sealed record UpdateProfile(string? DisplayName, string? Domain, string? Field, string? School, bool? Onboarded);
public sealed record ChangePassword(string CurrentPassword, string NewPassword);
public sealed record ChangeEmail(string Password, string NewEmail, string? Lang);
public sealed record DeleteAccount(string Password);
public sealed record SessionInfo(long Id, DateTimeOffset CreatedAt, DateTimeOffset? LastUsedAt, string? Ip, string? UserAgent, bool Current);
public sealed record AuthEventDto(string Kind, string? Detail, string? Ip, string? UserAgent, DateTimeOffset At);
public sealed record AcceptTerms(string Version);
public sealed record CreateConnection(string Name);
public sealed record ConnectionDto(Guid Id, string Name, DateTimeOffset CreatedAt, DateTimeOffset ExpiresAt, DateTimeOffset? LastUsedAt, string? Client, bool Active);
public sealed record ConnectionCreated(ConnectionDto Connection, string Token);

public static class AccountEndpoints
{
    public static void MapAccountApi(this IEndpointRouteBuilder app)
    {
        var me = app.MapGroup("/v1/me").RequireAuthorization().AddEndpointFilter(async (f, next) =>
        {
            var user = await Current(f.HttpContext);
            if (user is null) return Results.Unauthorized();
            f.HttpContext.Items[typeof(AppUser)] = user;
            return await next(f);
        });

        me.MapGet("", (HttpContext ctx) => Results.Ok(AuthEndpoints.ToDto(Me(ctx))));

        me.MapPatch("", async (HttpContext ctx, UserManager<AppUser> users, IdentityDb db, UpdateProfile body) =>
        {
            var user = Me(ctx);
            var renamed = false;
            if (body.DisplayName is not null)
            {
                var name = body.DisplayName.Trim();
                if (name.Length is 0 or > 80) return Results.BadRequest(new { message = "Name must be 1 to 80 characters." });
                renamed = name != user.DisplayName;
                user.DisplayName = name;
            }
            if (body.Domain is not null)
            {
                if (body.Domain.Length > 0 && !Domains.Codes.Contains(body.Domain)) return Results.BadRequest(new { message = "Unknown field of study." });
                user.Domain = body.Domain.Length == 0 ? null : body.Domain;
            }
            if (body.Field is not null)
            {
                var field = body.Field.Trim();
                if (field.Length > 80) return Results.BadRequest(new { message = "Keep it under 80 characters." });
                user.Field = field.Length == 0 ? null : field;
            }
            if (body.School is not null)
            {
                var school = body.School.Trim();
                if (school.Length > 120) return Results.BadRequest(new { message = "Keep it under 120 characters." });
                user.School = school.Length == 0 ? null : school;
            }
            if (body.Onboarded == true && user.OnboardedAt is null) user.OnboardedAt = DateTimeOffset.UtcNow;
            await users.UpdateAsync(user);
            Audit.Record(db, ctx, AuthEventKinds.ProfileChanged, user.Id, body.Onboarded == true ? "onboarded" : null);
            if (renamed) db.Enqueue(new UserProfileChanged(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(user.Id), user.DisplayName));
            await db.SaveChangesAsync();
            return Results.Ok(AuthEndpoints.ToDto(user));
        });

        me.MapPost("/password", async (HttpContext ctx, UserManager<AppUser> users, BreachedPasswords breached, IdentityDb db, ChangePassword body, CancellationToken ct) =>
        {
            var user = Me(ctx);
            var hasPassword = await users.HasPasswordAsync(user);
            if (hasPassword && !await users.CheckPasswordAsync(user, body.CurrentPassword ?? "")) return Results.BadRequest(new { message = "Current password is incorrect." });
            if (await breached.IsBreachedAsync(body.NewPassword ?? "", ct)) return Results.BadRequest(new { message = BreachedPasswords.Message });
            var result = hasPassword ? await users.ChangePasswordAsync(user, body.CurrentPassword!, body.NewPassword ?? "") : await users.AddPasswordAsync(user, body.NewPassword ?? "");
            if (!result.Succeeded) return Results.BadRequest(new { message = AuthEndpoints.Describe(result) });
            user.PasswordChangedAt = DateTimeOffset.UtcNow;
            await users.UpdateAsync(user);
            await AuthEndpoints.RevokeSessions(db, user.Id, keepHash: CurrentHash(ctx));
            Audit.Record(db, ctx, AuthEventKinds.PasswordChanged, user.Id, hasPassword ? "other sessions signed out" : "first password set; other sessions signed out");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        me.MapPost("/email", async (HttpContext ctx, UserManager<AppUser> users, IdentityDb db, ChangeEmail body, IEmailSender mail, AppOptions appOptions, ILoggerFactory logs, CancellationToken ct) =>
        {
            var user = Me(ctx);
            if (!await users.CheckPasswordAsync(user, body.Password ?? "")) return Results.BadRequest(new { message = "Password is incorrect." });
            var email = (body.NewEmail ?? "").Trim();
            if (email.Length == 0 || !email.Contains('@')) return Results.BadRequest(new { message = "Enter a valid email address." });
            var old = user.Email;
            var set = await users.SetEmailAsync(user, email);
            if (set.Succeeded) set = await users.SetUserNameAsync(user, email);
            if (!set.Succeeded)
            {
                var msg = set.Errors.Any(e => e.Code.StartsWith("Duplicate")) ? "An account with that email already exists." : AuthEndpoints.Describe(set);
                return Results.BadRequest(new { message = msg });
            }
            Audit.Record(db, ctx, AuthEventKinds.EmailChanged, user.Id, $"from {old}");
            await db.SaveChangesAsync();
            await RecoveryEndpoints.TrySendVerification(user, users, mail, appOptions, body.Lang ?? "en", logs, ct);
            return Results.Ok(AuthEndpoints.ToDto(user));
        });

        me.MapGet("/sessions", async (HttpContext ctx, IdentityDb db) =>
        {
            var user = Me(ctx);
            var now = DateTimeOffset.UtcNow;
            var currentHash = CurrentHash(ctx);
            var rows = await db.RefreshTokens.Where(t => t.UserId == user.Id && t.RevokedAt == null && t.ExpiresAt > now)
                .OrderByDescending(t => t.LastUsedAt ?? t.CreatedAt).ToListAsync();
            return Results.Ok(rows.Select(t => new SessionInfo(t.Id, t.CreatedAt, t.LastUsedAt, t.Ip, t.UserAgent, t.TokenHash == currentHash)).ToList());
        });

        me.MapDelete("/sessions/{id:long}", async (HttpContext ctx, IdentityDb db, long id) =>
        {
            var user = Me(ctx);
            var row = await db.RefreshTokens.FirstOrDefaultAsync(t => t.Id == id && t.UserId == user.Id);
            if (row is null) return Results.NotFound(new { message = "No such session." });
            row.RevokedAt = DateTimeOffset.UtcNow;
            Audit.Record(db, ctx, AuthEventKinds.SessionRevoked, user.Id, $"session {id}");
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        me.MapPost("/sessions/revoke-others", async (HttpContext ctx, IdentityDb db) =>
        {
            var user = Me(ctx);
            var n = await AuthEndpoints.RevokeSessions(db, user.Id, keepHash: CurrentHash(ctx));
            Audit.Record(db, ctx, AuthEventKinds.SessionsRevoked, user.Id, $"{n} other sessions");
            await db.SaveChangesAsync();
            return Results.Ok(new { revoked = n });
        });

        me.MapGet("/events", async (HttpContext ctx, IdentityDb db, int? limit) =>
        {
            var user = Me(ctx);
            var take = Math.Clamp(limit ?? 50, 1, 200);
            var rows = await db.AuthEvents.Where(e => e.UserId == user.Id && e.Kind != AuthEventKinds.Refresh).OrderByDescending(e => e.At).Take(take)
                .Select(e => new AuthEventDto(e.Kind, e.Detail, e.Ip, e.UserAgent, e.At)).ToListAsync();
            return Results.Ok(rows);
        });

        me.MapPost("/terms", async (HttpContext ctx, UserManager<AppUser> users, IdentityDb db, AcceptTerms body) =>
        {
            var user = Me(ctx);
            var version = (body.Version ?? "").Trim();
            if (version.Length is 0 or > 40) return Results.BadRequest(new { message = "A terms version is required." });
            user.AcceptedTermsVersion = version;
            user.AcceptedTermsAt = DateTimeOffset.UtcNow;
            await users.UpdateAsync(user);
            Audit.Record(db, ctx, AuthEventKinds.TermsAccepted, user.Id, version);
            await db.SaveChangesAsync();
            return Results.Ok(AuthEndpoints.ToDto(user));
        });

        me.MapGet("/connections", async (HttpContext ctx, IdentityDb db) =>
        {
            var user = Me(ctx);
            var now = DateTimeOffset.UtcNow;
            var rows = await db.Connections.Where(c => c.UserId == user.Id && c.RevokedAt == null).OrderByDescending(c => c.CreatedAt).ToListAsync();
            return Results.Ok(rows.Select(c => ToDto(c, now)).ToList());
        });

        me.MapPost("/connections", async (HttpContext ctx, IdentityDb db, TokenService tokens, CreateConnection body) =>
        {
            var user = Me(ctx);
            var name = (body.Name ?? "").Trim();
            if (name.Length is 0 or > 80) return Results.BadRequest(new { message = "Name the connection (80 characters at most)." });
            var now = DateTimeOffset.UtcNow;
            var row = new AiConnection { Id = Guid.NewGuid(), UserId = user.Id, Name = name, CreatedAt = now };
            var (token, expires) = tokens.CreateConnectionToken(user, row.Id);
            row.ExpiresAt = expires;
            db.Connections.Add(row);
            Audit.Record(db, ctx, AuthEventKinds.ConnectionCreated, user.Id, name);
            await db.SaveChangesAsync();
            return Results.Created($"/v1/me/connections/{row.Id}", new ConnectionCreated(ToDto(row, now), token));
        });

        me.MapDelete("/connections/{id:guid}", async (HttpContext ctx, IdentityDb db, Guid id) =>
        {
            var user = Me(ctx);
            var row = await db.Connections.FirstOrDefaultAsync(c => c.Id == id && c.UserId == user.Id);
            if (row is null) return Results.NotFound(new { message = "No such connection." });
            row.RevokedAt = DateTimeOffset.UtcNow;
            Audit.Record(db, ctx, AuthEventKinds.ConnectionRevoked, user.Id, row.Name);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        app.MapPost("/v1/connections/{id:guid}/touch", async (HttpContext ctx, IdentityDb db, Guid id) =>
        {
            var sub = ctx.User.FindFirst("sub")?.Value;
            var jti = ctx.User.FindFirst("jti")?.Value;
            var kind = ctx.User.FindFirst("kind")?.Value;
            if (sub is null || kind != TokenService.ConnectionKind || jti != id.ToString()) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var row = await db.Connections.FirstOrDefaultAsync(c => c.Id == id && c.UserId == Guid.Parse(sub));
            var now = DateTimeOffset.UtcNow;
            if (row is null || !row.IsActive(now)) return Results.StatusCode(StatusCodes.Status410Gone);
            row.LastUsedAt = now;
            row.Client = Audit.Trim(ctx.Request.Headers.UserAgent.ToString(), 300);
            await db.SaveChangesAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        me.MapPost("/delete", async (HttpContext ctx, UserManager<AppUser> users, IdentityDb db, CookieOptionsConfig cookie, DeleteAccount body) =>
        {
            var user = Me(ctx);
            if (!await users.CheckPasswordAsync(user, body.Password ?? "")) return Results.BadRequest(new { message = "Password is incorrect." });
            var now = DateTimeOffset.UtcNow;
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.RefreshTokens.Where(t => t.UserId == user.Id).ExecuteDeleteAsync();
            var result = await users.DeleteAsync(user);
            if (!result.Succeeded) return Results.BadRequest(new { message = AuthEndpoints.Describe(result) });
            db.Enqueue(new UserDeleted(Guid.NewGuid(), now, new UserId(user.Id)));
            Audit.Record(db, ctx, AuthEventKinds.AccountDeleted, user.Id);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            AuthEndpoints.ClearCookie(ctx, cookie);
            return Results.NoContent();
        });
    }

    private static ConnectionDto ToDto(AiConnection c, DateTimeOffset now) => new(c.Id, c.Name, c.CreatedAt, c.ExpiresAt, c.LastUsedAt, c.Client, c.IsActive(now));

    private static async Task<AppUser?> Current(HttpContext ctx)
    {
        if (ctx.User.FindFirst("kind")?.Value == TokenService.ConnectionKind) return null;
        var users = ctx.RequestServices.GetRequiredService<UserManager<AppUser>>();
        var sub = ctx.User.FindFirst("sub")?.Value ?? ctx.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        return sub is null ? null : await users.FindByIdAsync(sub);
    }

    private static AppUser Me(HttpContext ctx) => (AppUser)ctx.Items[typeof(AppUser)]!;

    private static string? CurrentHash(HttpContext ctx)
    {
        var raw = ctx.Request.Cookies[AuthEndpoints.Cookie];
        return string.IsNullOrEmpty(raw) ? null : TokenService.Hash(raw);
    }
}
