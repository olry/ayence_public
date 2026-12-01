using Ayence.Learning.Api;
using Ayence.Learning.Persistence;
using Ayence.Messaging;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults("learning");
builder.AddPostgres<LearningDbContext>("Learning");

builder.Services.AddSingleton(builder.Configuration.GetOptions<SchedulerOptions>("Scheduler"));

builder.Services.AddHttpClient<ILibraryGateway, HttpLibraryGateway>(c => c.BaseAddress = builder.Configuration.ServiceAddress("Library", 5101));
builder.Services.AddSingleton<LearningCache>();
builder.Services.AddScoped<Courses>();
builder.Services.AddMessaging<LearningDbContext>(builder.Configuration,
    (db, olderThan, ct) => db.Processed.Where(p => p.ProcessedAt < olderThan).ExecuteDeleteAsync(ct));
builder.Services.AddHostedService<LearningConsumer>();

var app = builder.Build();
await app.MigrateAsync<LearningDbContext>();

app.UseServiceDefaults();
app.UseUserHeader();
app.MapLearningApi();

app.Run();

public partial class Program { }
