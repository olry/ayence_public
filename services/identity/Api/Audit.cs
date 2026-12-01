using Ayence.Identity.Domain;
using Ayence.Identity.Persistence;

namespace Ayence.Identity.Api;

public static class Audit
{
    public static void Record(IdentityDb db, HttpContext ctx, string kind, Guid? userId, string? detail = null) =>
        db.AuthEvents.Add(new AuthEvent
        {
            UserId = userId, Kind = kind, Detail = Trim(detail, 300),
            Ip = ClientIp(ctx), UserAgent = Trim(ctx.Request.Headers.UserAgent.FirstOrDefault(), 300),
            At = DateTimeOffset.UtcNow,
        });

    public static string? ClientIp(HttpContext ctx) => Trim(ctx.Connection.RemoteIpAddress?.ToString(), 64);

    public static string? Trim(string? s, int max) => s is null ? null : s.Length <= max ? s : s[..max];
}
