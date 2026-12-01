using Ayence.Library.Api;
using Ayence.Library.Persistence;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("library");
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 64L * 1024 * 1024 + 1024);
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 64L * 1024 * 1024);
builder.AddPostgres<LibraryDbContext>("Library");

builder.Services.AddHttpClient<IMaterialGateway, HttpMaterialGateway>(c => c.BaseAddress = builder.Configuration.ServiceAddress("Material", 5104));
builder.Services.AddMessaging<LibraryDbContext>(builder.Configuration,
    (db, olderThan, ct) => db.Processed.Where(p => p.ProcessedAt < olderThan).ExecuteDeleteAsync(ct));
builder.Services.AddHostedService<LibraryConsumer>();

var app = builder.Build();
await app.MigrateAsync<LibraryDbContext>();

app.UseServiceDefaults();
app.UseUserHeader();
app.MapLibraryApi();
app.MapSourceApi();

app.Run();

public partial class Program { }
