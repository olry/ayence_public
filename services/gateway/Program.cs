using Ayence.Gateway;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using StackExchange.Redis;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Transforms;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("gateway");

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64L * 1024 * 1024 + 1024);

var identity = builder.Configuration["Identity:Authority"] ?? "http://localhost:5103";
var issuer = builder.Configuration["Identity:Issuer"] ?? identity;

builder.Services.AddHttpClient();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    var requireHttps = identity.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
    o.ConfigurationManager = new ConfigurationManager<OpenIdConnectConfiguration>(
        $"{identity.TrimEnd('/')}/.well-known/jwks.json", new JwksRetriever(issuer), new HttpDocumentRetriever { RequireHttps = requireHttps });
    o.RequireHttpsMetadata = requireHttps;
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = issuer,
        ValidAudience = builder.Configuration["Identity:Audience"] ?? "ayence",
        ClockSkew = TimeSpan.FromSeconds(30),
    };
});
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("user", p => p.RequireAuthenticatedUser().RequireAssertion(c => c.User.FindFirst("kind")?.Value != "mcp"));
    o.AddPolicy("connector", p => p.RequireAuthenticatedUser().RequireClaim("kind", "mcp"));
});

builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect((builder.Configuration["Messaging:Redis"] ?? "localhost:6379") + ",abortConnect=false"));
builder.Services.AddRedisRateLimiter(builder.Configuration);

var proxy = builder.Services
    .AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
AssistantSwitch.AddAssistantSwitch(proxy, builder.Configuration)
    .AddTransforms(ctx =>
    {
        ctx.AddRequestTransform(t =>
        {
            t.ProxyRequest.Headers.Remove(CurrentUser.Header);
            var sub = t.HttpContext.User.FindFirst("sub")?.Value;
            if (sub is not null) t.ProxyRequest.Headers.TryAddWithoutValidation(CurrentUser.Header, sub);
            return ValueTask.CompletedTask;
        });
    });

const string DevCors = "frontend-dev";
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCors, policy => policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials());
});

var app = builder.Build();

app.UseServiceDefaults();
if (corsOrigins.Length > 0) app.UseCors(DevCors);
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<Idempotency>();

app.MapGet("/health/services", async (IHttpClientFactory factory, IProxyConfigProvider proxyConfig) =>
{
    var client = factory.CreateClient();
    client.Timeout = TimeSpan.FromSeconds(2);
    var checks = proxyConfig.GetConfig().Clusters.Select(async cluster =>
    {
        var destinations = (cluster.Destinations?.Values ?? []).Select(d => d.Address).ToList();
        var results = await Task.WhenAll(destinations.Select(async address =>
        {
            try { var r = await client.GetAsync($"{address.TrimEnd('/')}/health"); return r.IsSuccessStatusCode; }
            catch { return false; }
        }));
        return new { service = cluster.ClusterId, reachable = results.Length > 0 && results.All(ok => ok), destinations = results.Length };
    });
    return Results.Ok(await Task.WhenAll(checks));
}).RequireAuthorization("user");

app.MapReverseProxy();

app.Run();

public partial class Program { }

sealed class JwksRetriever(string issuer) : IConfigurationRetriever<OpenIdConnectConfiguration>
{
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(string address, IDocumentRetriever retriever, CancellationToken cancel)
    {
        var jwks = new JsonWebKeySet(await retriever.GetDocumentAsync(address, cancel));
        var config = new OpenIdConnectConfiguration { Issuer = issuer, JsonWebKeySet = jwks };
        foreach (var key in jwks.GetSigningKeys()) config.SigningKeys.Add(key);
        return config;
    }
}
