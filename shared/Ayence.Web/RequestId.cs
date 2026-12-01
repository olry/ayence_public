using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Ayence.Web;

public static class RequestId
{
    public const string Header = "X-Request-Id";

    public static IApplicationBuilder UseRequestId(this IApplicationBuilder app)
    {
        var log = app.ApplicationServices.GetRequiredService<ILoggerFactory>().CreateLogger("request");
        return app.Use(async (ctx, next) =>
        {
            var id = ctx.Request.Headers[Header].FirstOrDefault();
            if (id is null || id.Length is 0 or > 64 || id.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '_')))
            {
                id = Guid.NewGuid().ToString("N");
                ctx.Request.Headers[Header] = id;
            }
            ctx.TraceIdentifier = id;
            ctx.Response.Headers[Header] = id;
            using (log.BeginScope(new Dictionary<string, object> { ["requestId"] = id }))
                await next();
        });
    }
}
