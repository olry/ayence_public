namespace Ayence.Tests;

public abstract class ServiceTest<TEntry> : IDisposable where TEntry : class
{
    protected static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");
    protected static readonly Guid Bob   = Guid.Parse("22222222-2222-2222-2222-222222222222");

    private readonly string _connectionName;
    private readonly string _dbName;
    protected readonly WebApplicationFactory<TEntry> Factory;

    protected ServiceTest(string connectionName)
    {
        _connectionName = connectionName;
        _dbName = $"ayence_test_{connectionName.ToLowerInvariant()}_{Guid.NewGuid():N}";
        Factory = Build();
    }

    protected WebApplicationFactory<TEntry> Build(params (string key, string value)[] extra) =>
        new WebApplicationFactory<TEntry>().WithWebHostBuilder(b =>
        {
            b.UseSetting($"ConnectionStrings:{_connectionName}", TestDb.ConnectionString(_dbName));
            b.UseSetting("Messaging:Stream", TestDb.StreamName(_dbName));
            Configure(b);
            foreach (var (key, value) in extra) b.UseSetting(key, value);
        });

    protected virtual void Configure(IWebHostBuilder b) { }

    protected static void Replace<TService>(IServiceCollection services, TService instance) where TService : class
    {
        services.RemoveAll<TService>();
        services.AddSingleton(instance);
    }

    protected HttpClient As(Guid user, WebApplicationFactory<TEntry>? factory = null)
    {
        var c = (factory ?? Factory).CreateDefaultClient();
        c.DefaultRequestHeaders.Add("X-User-Id", user.ToString());
        return c;
    }

    protected async Task InScope<TService>(Func<TService, Task> action) where TService : notnull
    {
        using var scope = Factory.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<TService>());
    }

    public virtual void Dispose()
    {
        Factory.Dispose();
        TestDb.Drop(_dbName);
    }
}

public static class HttpTestExtensions
{
    public static async Task<JsonElement> Json(this HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    public static async Task<JsonElement> Json(this Task<HttpResponseMessage> response) => await (await response).Json();

    public static async Task<Guid> Id(this Task<HttpResponseMessage> response) => (await response.Json()).GetProperty("id").GetGuid();

    public static async Task<HttpStatusCode> Status(this Task<HttpResponseMessage> response) => (await response).StatusCode;
}
