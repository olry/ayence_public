using Ayence.Material.Api;
using Ayence.Material.Extraction;
using Ayence.Material.Persistence;
using Ayence.Material.Storage;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("material");
builder.AddPostgres<MaterialDbContext>("Material");

builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = MaterialEndpoints.MaxUploadBytes + 1024);
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = MaterialEndpoints.MaxUploadBytes);

builder.Services.AddSingleton(builder.Configuration.GetOptions<StorageOptions>("Storage"));
builder.Services.AddSingleton<IBlobStore, FileSystemBlobStore>();
builder.Services.AddSingleton<ITextExtractor, PdfExtractor>();
builder.Services.AddSingleton<ITextExtractor, PlainTextExtractor>();
builder.Services.AddSingleton<ITextExtractor, OfficeExtractor>();
builder.Services.AddSingleton(builder.Configuration.GetOptions<ExtractionOptions>("Extraction"));
builder.Services.AddHostedService<ExtractionWorker>();

builder.Services.AddHttpClient<ILibraryGateway, HttpLibraryGateway>(c => c.BaseAddress = builder.Configuration.ServiceAddress("Library", 5101));
builder.Services.AddMessaging<MaterialDbContext>(builder.Configuration,
    (db, olderThan, ct) => db.Processed.Where(p => p.ProcessedAt < olderThan).ExecuteDeleteAsync(ct));
builder.Services.AddHostedService<MaterialConsumer>();

var app = builder.Build();
await app.MigrateAsync<MaterialDbContext>();

app.UseServiceDefaults();
app.UseUserHeader();
app.MapMaterialApi();

app.Run();

public partial class Program { }
