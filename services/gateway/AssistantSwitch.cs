using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;

namespace Ayence.Gateway;

public sealed record FeatureOptions
{
    public bool Assistant { get; init; } = true;
}

public sealed class AssistantSwitch(IProxyConfigProvider inner, FeatureOptions features) : IProxyConfigProvider
{
    public const string ClusterId = "mcp";

    public IProxyConfig GetConfig()
    {
        var config = inner.GetConfig();
        return features.Assistant ? config : new Without(config);
    }

    private sealed class Without(IProxyConfig inner) : IProxyConfig
    {
        public IReadOnlyList<RouteConfig> Routes { get; } = inner.Routes.Where(r => r.ClusterId != ClusterId).ToList();
        public IReadOnlyList<ClusterConfig> Clusters { get; } = inner.Clusters.Where(c => c.ClusterId != ClusterId).ToList();
        public IChangeToken ChangeToken => inner.ChangeToken;
        public string RevisionId => inner.RevisionId;
    }

    public static IReverseProxyBuilder AddAssistantSwitch(IReverseProxyBuilder proxy, IConfiguration config)
    {
        var services = proxy.Services;
        var loaded = services.Single(d => d.ServiceType == typeof(IProxyConfigProvider));
        services.Remove(loaded);
        services.AddSingleton(config.GetOptions<FeatureOptions>("Features"));
        services.AddSingleton<IProxyConfigProvider>(sp =>
        {
            var inner = loaded.ImplementationInstance as IProxyConfigProvider
                ?? loaded.ImplementationFactory?.Invoke(sp) as IProxyConfigProvider
                ?? (IProxyConfigProvider)ActivatorUtilities.CreateInstance(sp, loaded.ImplementationType!);
            return new AssistantSwitch(inner, sp.GetRequiredService<FeatureOptions>());
        });
        return proxy;
    }
}
