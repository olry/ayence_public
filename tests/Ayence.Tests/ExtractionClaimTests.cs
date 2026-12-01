using System.Text;
using Ayence.Material.Domain;
using Ayence.Material.Extraction;
using Ayence.Material.Persistence;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ayence.Tests;

public sealed class ExtractionClaimTests : MaterialTest
{
    protected override void Configure(IWebHostBuilder b)
    {
        base.Configure(b);
        b.UseSetting("Extraction:Workers", "0");
    }

    private static Task<Guid> UploadText(HttpClient c, string text, string name) => Upload(c, Encoding.UTF8.GetBytes(text), name).Id();

    [Fact]
    public async Task Two_workers_racing_for_one_file_extract_it_once()
    {
        var c = As(Alice);
        var id = await UploadText(c, "Normal arterial pH is 7.35 to 7.45.", "abg.txt");

        using var a = Factory.Services.CreateScope();
        using var b = Factory.Services.CreateScope();
        var results = await Task.WhenAll(
            ExtractionWorker.RunOnceAsync(a.ServiceProvider, NullLogger.Instance, default),
            ExtractionWorker.RunOnceAsync(b.ServiceProvider, NullLogger.Instance, default));
        Assert.Single(results.Where(r => r));

        var file = await c.GetFromJsonAsync<JsonElement>($"/v1/files/{id}");
        Assert.Equal("extracted", file.GetProperty("status").GetString());
        Assert.Equal(1, file.GetProperty("pageCount").GetInt32());
        Assert.False(await ExtractionWorker.RunOnceAsync(a.ServiceProvider, NullLogger.Instance, default));
    }

    [Fact]
    public async Task A_claim_older_than_the_stale_limit_goes_back_to_the_queue()
    {
        var c = As(Alice);
        var id = await UploadText(c, "Tidal volume 6 to 8 mL/kg.", "vent.txt");

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MaterialDbContext>();
        await db.Files.Where(f => f.Id == id).ExecuteUpdateAsync(s => s
            .SetProperty(f => f.Status, MaterialStatus.Extracting)
            .SetProperty(f => f.ExtractionStartedAt, DateTimeOffset.UtcNow.AddHours(-1)));

        Assert.Equal(0, await ExtractionWorker.ReleaseStaleAsync(db, TimeSpan.FromHours(2), NullLogger.Instance, default));
        Assert.Equal(1, await ExtractionWorker.ReleaseStaleAsync(db, TimeSpan.FromMinutes(15), NullLogger.Instance, default));
        var file = await c.GetFromJsonAsync<JsonElement>($"/v1/files/{id}");
        Assert.Equal("uploaded", file.GetProperty("status").GetString());
        Assert.True(await ExtractionWorker.RunOnceAsync(scope.ServiceProvider, NullLogger.Instance, default));
    }
}
