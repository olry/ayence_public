namespace Ayence.Tests;

public sealed class HealthTests
{
    private static readonly (string Name, Func<HttpClient> Client)[] Services =
    [
        ("gateway",  () => new WebApplicationFactory<Gateway.Marker>().CreateDefaultClient()),
        ("identity", () => new WebApplicationFactory<Identity.Marker>().CreateDefaultClient()),
        ("library",  () => new WebApplicationFactory<Library.Marker>().CreateDefaultClient()),
        ("learning", () => new WebApplicationFactory<Learning.Marker>().CreateDefaultClient()),
        ("material", () => new WebApplicationFactory<Material.Marker>().CreateDefaultClient()),
        ("mcp",      () => new WebApplicationFactory<Mcp.Marker>().CreateDefaultClient()),
    ];

    public static IEnumerable<object[]> Probes() =>
        from probe in new[] { ("/health", "healthy"), ("/health/ready", "ready") }
        from service in Services
        select new object[] { service.Name, service.Client, probe.Item1, probe.Item2 };

    [Theory]
    [MemberData(nameof(Probes))]
    public async Task Health_and_readiness_report_the_service_name(string name, Func<HttpClient> client, string path, string status)
    {
        using var c = client();
        var response = await c.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Health>();
        Assert.Equal(name, body?.Service);
        Assert.Equal(status, body?.Status);
    }

    private sealed record Health(string Service, string Status);
}
