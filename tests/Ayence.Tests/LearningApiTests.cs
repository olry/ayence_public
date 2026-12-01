using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Learning.Api;
using Ayence.Learning.Persistence;
using Ayence.Messaging;
using Microsoft.Extensions.Hosting;

namespace Ayence.Tests;

public sealed class LearningApiTests : ServiceTest<Learning.Marker>
{
    private static readonly Guid Course = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid TopicA = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000a");
    private static readonly Guid TopicB = Guid.Parse("bbbbbbbb-0000-0000-0000-00000000000b");
    private static readonly Guid Item1 = Guid.Parse("cccccccc-0000-0000-0000-000000000001");
    private static readonly Guid Item2 = Guid.Parse("cccccccc-0000-0000-0000-000000000002");
    private static readonly Guid Item3 = Guid.Parse("cccccccc-0000-0000-0000-000000000003");

    private static readonly Guid Outsider = Guid.Parse("dddddddd-0000-0000-0000-000000000001");

    private sealed class FakeLibrary : ILibraryGateway
    {
        public Task<IReadOnlyList<LibraryCourse>> CoursesAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LibraryCourse>>(userId == Outsider ? [] : [new LibraryCourse(Course, "Fake course")]);
    }

    private static ItemsPublished Published(Guid eventId) => new(eventId, DateTimeOffset.UtcNow, new CourseId(Course),
    [
        new ItemSummary(new ItemId(Item1), new TopicId(TopicA), "card", "Normal pH?"),
        new ItemSummary(new ItemId(Item2), new TopicId(TopicA), "mcq", "Interpret this gas"),
        new ItemSummary(new ItemId(Item3), new TopicId(TopicB), "cloze", "Target sats ____ in COPD"),
    ]);

    private async Task SeedByEvent()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
        var evt = Published(Guid.NewGuid());
        Assert.True(await ItemsPublishedHandler.ApplyAsync(db, evt, default));
        Assert.False(await ItemsPublishedHandler.ApplyAsync(db, evt, default));
        Assert.Equal(3, await db.Items.CountAsync());
    }

    private async Task<Guid> ReviewFirstQueued()
    {
        await SeedByEvent();
        var c = As(Alice);
        var itemId = (await c.GetFromJsonAsync<JsonElement>("/v1/queue"))[0].GetProperty("itemId").GetGuid();
        Assert.Equal(HttpStatusCode.OK, await c.PostAsJsonAsync("/v1/reviews", new { itemId, grade = 3 }).Status());
        return itemId;
    }

    public LearningApiTests() : base("Learning") { }

    protected override void Configure(IWebHostBuilder b) =>
        b.ConfigureServices(s => Replace<ILibraryGateway>(s, new FakeLibrary()));

    [Fact]
    public async Task Requests_without_a_user_are_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await Factory.CreateDefaultClient().GetAsync("/v1/summary").Status());

    [Fact]
    public async Task Queue_summary_review_and_mastery_work_together()
    {
        await SeedByEvent();
        var c = As(Alice);

        var queue = await c.GetFromJsonAsync<JsonElement>("/v1/queue");
        Assert.Equal(3, queue.GetArrayLength());
        Assert.All(queue.EnumerateArray(), e => Assert.True(e.GetProperty("isNew").GetBoolean()));
        var cloze = queue.EnumerateArray().First(e => e.GetProperty("type").GetString() == "cloze");
        Assert.Equal("Target sats ____ in COPD", cloze.GetProperty("stem").GetString());

        var summary = await c.GetFromJsonAsync<JsonElement>("/v1/summary");
        Assert.Equal(3, summary.GetProperty("totalItems").GetInt32());
        Assert.Equal(3, summary.GetProperty("newCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("streakDays").GetInt32());

        var iv = await c.GetFromJsonAsync<JsonElement>($"/v1/items/{Item1}/intervals");
        Assert.True(iv.GetProperty("again").GetInt32() <= iv.GetProperty("easy").GetInt32());

        var review = await c.PostAsJsonAsync("/v1/reviews", new { itemId = Item1, grade = 3, correct = true, elapsedMs = 42_500 });
        Assert.Equal(HttpStatusCode.OK, review.StatusCode);
        var result = await review.Json();
        Assert.Equal(1, result.GetProperty("reps").GetInt32());
        Assert.True(result.GetProperty("intervalDays").GetInt32() >= 1);

        await InScope<LearningDbContext>(async db => Assert.Equal(1, await db.Outbox.CountAsync(m => m.Type == nameof(ReviewRecorded))));

        var after = await c.GetFromJsonAsync<JsonElement>("/v1/queue");
        Assert.Equal(2, after.GetArrayLength());
        Assert.DoesNotContain(after.EnumerateArray(), e => e.GetProperty("itemId").GetGuid() == Item1);
        var s2 = await c.GetFromJsonAsync<JsonElement>("/v1/summary");
        Assert.Equal(1, s2.GetProperty("reviewedToday").GetInt32());
        Assert.Equal(1, s2.GetProperty("streakDays").GetInt32());
        Assert.Equal(2, s2.GetProperty("newCount").GetInt32());

        var mastery = await c.GetFromJsonAsync<JsonElement>("/v1/mastery");
        var byTopic = mastery.EnumerateArray().ToDictionary(t => t.GetProperty("topicId").GetGuid());
        Assert.Equal(0, byTopic[TopicB].GetProperty("mastery").GetDouble());
        Assert.True(byTopic[TopicA].GetProperty("mastery").GetDouble() > 0);
        Assert.Equal(TopicB, mastery[0].GetProperty("topicId").GetGuid());
        Assert.Equal(JsonValueKind.String, byTopic[TopicA].GetProperty("lastReviewedAt").ValueKind);
        Assert.Equal(JsonValueKind.Null, byTopic[TopicB].GetProperty("lastReviewedAt").ValueKind);
        Assert.Equal(1, s2.GetProperty("totalReviews").GetInt32());
        Assert.Equal(1, s2.GetProperty("longestStreakDays").GetInt32());

        var overview = await c.GetFromJsonAsync<JsonElement>("/v1/overview");
        Assert.Single(overview.EnumerateArray());
        Assert.Equal(Course, overview[0].GetProperty("courseId").GetGuid());
        Assert.Equal(3, overview[0].GetProperty("itemCount").GetInt32());
        Assert.Equal(1, overview[0].GetProperty("seenCount").GetInt32());
        Assert.True(overview[0].GetProperty("mastery").GetDouble() > 0);

        var onlyB = await c.GetFromJsonAsync<JsonElement>($"/v1/queue?topic={TopicB}");
        Assert.All(onlyB.EnumerateArray(), e => Assert.Equal(TopicB, e.GetProperty("topicId").GetGuid()));
        Assert.Single(onlyB.EnumerateArray());

        var csv = await c.GetStringAsync("/v1/export");
        var lines = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.StartsWith("day,at,itemId", lines[0]);
        Assert.Contains(Item1.ToString(), lines[1]);
        Assert.EndsWith(",42", lines[1]);

        var history = await c.GetFromJsonAsync<JsonElement>("/v1/history?days=3");
        Assert.Equal(3, history.GetArrayLength());
        Assert.Equal(1, history[2].GetProperty("reviews").GetInt32());
        Assert.Equal(1, history[2].GetProperty("correct").GetInt32());
        Assert.Equal(42, history[2].GetProperty("seconds").GetInt32());

        var interval = result.GetProperty("intervalDays").GetInt32();
        var forecast = await c.GetFromJsonAsync<JsonElement>("/v1/forecast?days=60");
        Assert.Equal(60, forecast.GetArrayLength());
        Assert.Equal(1, forecast.EnumerateArray().Sum(d => d.GetProperty("due").GetInt32()));
        Assert.Equal(1, forecast[Math.Min(interval, 59)].GetProperty("due").GetInt32());
        Assert.Empty((await c.GetFromJsonAsync<JsonElement>("/v1/queue?overdue=true")).EnumerateArray());

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
            var state = await db.States.SingleAsync(x => x.UserId == Alice && x.ItemId == Item1);
            state.Due = DateTimeOffset.UtcNow.AddDays(-7);
            state.LastReview = DateTimeOffset.UtcNow.AddDays(-14);
            await db.SaveChangesAsync();
        }
        var backlog = await c.GetFromJsonAsync<JsonElement>("/v1/queue?overdue=true");
        Assert.Single(backlog.EnumerateArray());
        Assert.Equal(Item1, backlog[0].GetProperty("itemId").GetGuid());
        Assert.False(backlog[0].GetProperty("isNew").GetBoolean());
        var recall = backlog[0].GetProperty("recall").GetDouble();
        Assert.InRange(recall, 0.01, 0.9);
        var fresh = await c.GetFromJsonAsync<JsonElement>("/v1/queue");
        Assert.All(fresh.EnumerateArray().Where(e => e.GetProperty("isNew").GetBoolean()), e => Assert.Equal(JsonValueKind.Null, e.GetProperty("recall").ValueKind));
        var today = await c.GetFromJsonAsync<JsonElement>("/v1/forecast?days=1");
        Assert.Equal(1, today[0].GetProperty("due").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, await c.PostAsJsonAsync("/v1/reviews", new { itemId = Item1, grade = 9 }).Status());
    }

    [Fact]
    public async Task Simultaneous_first_reviews_of_one_card_never_fail()
    {
        await SeedByEvent();
        var c = As(Alice);
        var codes = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => c.PostAsJsonAsync("/v1/reviews", new { itemId = Item2, grade = 3 }).Status()));
        Assert.All(codes, s => Assert.Equal(HttpStatusCode.OK, s));
        await InScope<LearningDbContext>(async db => Assert.Equal(1, await db.States.CountAsync(s => s.UserId == Alice && s.ItemId == Item2)));
    }

    [Fact]
    public async Task Simultaneous_first_looks_at_the_streak_never_fail()
    {
        await SeedByEvent();
        var c = As(Alice);
        var codes = await Task.WhenAll(Enumerable.Range(0, 8).Select(i => (i % 2 == 0 ? c.GetAsync("/v1/streak") : c.GetAsync("/v1/summary")).Status()));
        Assert.All(codes, s => Assert.Equal(HttpStatusCode.OK, s));
        await InScope<LearningDbContext>(async db => Assert.Equal(1, await db.Streaks.CountAsync(s => s.UserId == Alice)));
    }

    [Fact]
    public async Task A_course_id_alone_opens_nothing_to_a_non_member()
    {
        await SeedByEvent();
        var c = As(Outsider);
        Assert.Empty((await c.GetFromJsonAsync<JsonElement>($"/v1/queue?course={Course}")).EnumerateArray());
        Assert.Empty((await c.GetFromJsonAsync<JsonElement>($"/v1/mastery?course={Course}")).EnumerateArray());
        Assert.Equal(0, (await c.GetFromJsonAsync<JsonElement>($"/v1/summary?course={Course}")).GetProperty("totalItems").GetInt32());
        Assert.Equal(HttpStatusCode.NotFound, await c.PostAsJsonAsync("/v1/reviews", new { itemId = Item1, grade = 3 }).Status());
        Assert.Equal(HttpStatusCode.NotFound, await c.PostAsJsonAsync("/v1/exams", new { courseId = Course, questions = 1 }).Status());
        await InScope<LearningDbContext>(async db => Assert.False(await db.States.AnyAsync(s => s.UserId == Outsider)));
    }

    [Fact]
    public async Task Settings_change_the_new_cap_and_the_intervals()
    {
        await SeedByEvent();
        var c = As(Alice);

        var defaults = await c.GetFromJsonAsync<JsonElement>("/v1/settings");
        Assert.Equal(0.9, defaults.GetProperty("requestedRetention").GetDouble());
        Assert.Equal(25, defaults.GetProperty("newPerDay").GetInt32());
        var before = await c.GetFromJsonAsync<JsonElement>($"/v1/items/{Item1}/intervals");

        var put = await c.PutAsJsonAsync("/v1/settings", new { requestedRetention = 0.8, dailyTargetMinutes = 45, newPerDay = 1 });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Single((await c.GetFromJsonAsync<JsonElement>("/v1/queue")).EnumerateArray());
        Assert.Equal(1, (await c.GetFromJsonAsync<JsonElement>("/v1/summary")).GetProperty("newCount").GetInt32());
        var after = await c.GetFromJsonAsync<JsonElement>($"/v1/items/{Item1}/intervals");
        Assert.True(after.GetProperty("good").GetInt32() >= before.GetProperty("good").GetInt32());
        Assert.True(after.GetProperty("easy").GetInt32() > before.GetProperty("easy").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, await c.PutAsJsonAsync("/v1/settings", new { requestedRetention = 0.5, dailyTargetMinutes = 30, newPerDay = 25 }).Status());
    }

    [Fact]
    public async Task Exams_pick_mcq_items_and_score_submitted_answers()
    {
        await SeedByEvent();
        var c = As(Alice);
        var started = await c.PostAsJsonAsync("/v1/exams", new { courseId = Course, questions = 10 });
        Assert.Equal(HttpStatusCode.Created, started.StatusCode);
        var exam = await started.Json();
        var ids = exam.GetProperty("itemIds").EnumerateArray().Select(x => x.GetGuid()).ToArray();
        Assert.Equal([Item2], ids);

        var submitted = await c.PostAsJsonAsync($"/v1/exams/{exam.GetProperty("id").GetGuid()}/submit",
            new { answers = new[] { new { itemId = Item2, correct = true }, new { itemId = Item1, correct = true } } });
        var result = await submitted.Json();
        Assert.Equal(1, result.GetProperty("score").GetInt32());
        Assert.Equal(1, result.GetProperty("questions").GetInt32());

        var history = await c.GetFromJsonAsync<JsonElement>("/v1/exams");
        Assert.Equal(1, history.GetArrayLength());
    }

    [Fact]
    public async Task Deleting_a_user_or_a_course_removes_scheduling_state()
    {
        await ReviewFirstQueued();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
        Assert.Equal(1, await db.States.CountAsync());

        Assert.True(await LearningCleanup.UserDeletedAsync(db, new UserDeleted(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(Alice)), default));
        Assert.Equal(0, await db.States.CountAsync());
        Assert.Equal(0, await db.Reviews.CountAsync());
        Assert.Equal(3, await db.Items.CountAsync());

        Assert.True(await LearningCleanup.CourseDeletedAsync(db, new CourseDeleted(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(Course)), default));
        Assert.Equal(0, await db.Items.CountAsync());
    }

    [Fact]
    public async Task Removing_an_item_drops_its_schedule_and_keeps_the_review()
    {
        var itemId = await ReviewFirstQueued();

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LearningDbContext>();
        var evt = new ItemsRemoved(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(Course), [new ItemId(itemId)]);
        Assert.True(await LearningCleanup.ItemsRemovedAsync(db, evt, default));
        Assert.False(await LearningCleanup.ItemsRemovedAsync(db, evt, default));
        Assert.Equal(0, await db.States.CountAsync(s => s.ItemId == itemId));
        Assert.Equal(2, await db.Items.CountAsync());
        Assert.Equal(1, await db.Reviews.CountAsync());
    }

    [Fact]
    public async Task Housekeeping_removes_published_outbox_rows_and_old_processed_ids_only()
    {
        var now = DateTimeOffset.UtcNow;
        Guid oldPublished = Guid.NewGuid(), freshPublished = Guid.NewGuid(), oldProcessed = Guid.NewGuid(), freshProcessed = Guid.NewGuid();
        await InScope<LearningDbContext>(async db =>
        {
            db.Outbox.AddRange(
                new OutboxMessage { Id = oldPublished, Type = "x", Payload = "{}", OccurredAt = now.AddDays(-10), PublishedAt = now.AddDays(-10) },
                new OutboxMessage { Id = freshPublished, Type = "x", Payload = "{}", OccurredAt = now, PublishedAt = now });
            db.Processed.AddRange(
                new Learning.Domain.ProcessedEvent { EventId = oldProcessed, ProcessedAt = now.AddDays(-100) },
                new Learning.Domain.ProcessedEvent { EventId = freshProcessed, ProcessedAt = now });
            await db.SaveChangesAsync();
        });

        var housekeeping = Factory.Services.GetServices<IHostedService>().OfType<Housekeeping<LearningDbContext>>().Single();
        await housekeeping.RunOnceAsync(default);

        await InScope<LearningDbContext>(async db =>
        {
            Assert.Equal([freshPublished], await db.Outbox.Select(m => m.Id).ToListAsync());
            Assert.Equal([freshProcessed], await db.Processed.Select(p => p.EventId).ToListAsync());
        });
    }
}
