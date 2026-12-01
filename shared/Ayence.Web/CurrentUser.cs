using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace Ayence.Web;

public static class CurrentUser
{
    public const string Header = "X-User-Id";
    private const string Key = "ayence.user";

    public static IApplicationBuilder UseUserHeader(this IApplicationBuilder app) => app.Use(async (ctx, next) =>
    {
        if (ctx.Request.Path.StartsWithSegments("/v1"))
        {
            if (!Guid.TryParse(ctx.Request.Headers[Header].FirstOrDefault(), out var id))
            {
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await ctx.Response.WriteAsJsonAsync(new { message = "Missing or invalid X-User-Id." });
                return;
            }
            ctx.Items[Key] = id;
        }
        await next();
    });

    public static Guid UserId(this HttpContext ctx) => (Guid)ctx.Items[Key]!;

    public static HttpRequestMessage AsUser(this HttpRequestMessage req, Guid userId)
    {
        req.Headers.Add(Header, userId.ToString());
        return req;
    }
}
