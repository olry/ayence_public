using Ayence.Contracts;
using Ayence.Contracts.Events;
using Ayence.Library.Api;
using Ayence.Library.Persistence;

namespace Ayence.Tests;

public sealed class LibraryApiTests : ServiceTest<Library.Marker>
{
    public LibraryApiTests() : base("Library") { }

    protected override void Configure(IWebHostBuilder b) =>
        b.ConfigureServices(s => Replace<IMaterialGateway>(s, new FakeMaterial()));

    private sealed class FakeMaterial : IMaterialGateway
    {
        public Task<IReadOnlyList<MaterialPageDto>> PagesAsync(Guid materialId, Guid asUser, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<MaterialPageDto>>(
            [
                new MaterialPageDto(1, "Arterial blood gas interpretation. Normal pH is 7.35 to 7.45."),
                new MaterialPageDto(2, "Hypoxia is inadequate oxygen at tissue level. Target saturations in COPD are 88 to 92 percent."),
            ]);
    }

    [Fact]
    public async Task An_invite_link_lets_someone_join_and_the_owner_can_end_it()
    {
        var alice = As(Alice);
        var bob = As(Bob);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Shared" }).Id();

        Assert.Equal(HttpStatusCode.Forbidden, await bob.PostAsJsonAsync($"/v1/courses/{courseId}/invites", new { }).Status());
        var created = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/invites", new { expiresInDays = 7 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var code = (await created.Json()).GetProperty("code").GetString()!;
        Assert.Equal(20, code.Length);

        Assert.Empty((await bob.GetFromJsonAsync<JsonElement>("/v1/courses")).EnumerateArray());
        var joined = await bob.PostAsync($"/v1/join/{code}", null);
        Assert.Equal(HttpStatusCode.OK, joined.StatusCode);
        Assert.Equal("Member", (await joined.Json()).GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.OK, await bob.PostAsync($"/v1/join/{code}", null).Status());
        Assert.Single((await bob.GetFromJsonAsync<JsonElement>("/v1/courses")).EnumerateArray());
        var members = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/members");
        Assert.Equal(2, members.GetArrayLength());
        Assert.Equal(1, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/invites"))[0].GetProperty("uses").GetInt32());

        Assert.Equal(HttpStatusCode.Forbidden, await bob.DeleteAsync($"/v1/courses/{courseId}/members/{Alice}").Status());
        Assert.Equal(HttpStatusCode.BadRequest, await alice.DeleteAsync($"/v1/courses/{courseId}/members/{Alice}").Status());
        Assert.Equal(HttpStatusCode.NoContent, await bob.DeleteAsync($"/v1/courses/{courseId}/members/{Bob}").Status());
        Assert.Empty((await bob.GetFromJsonAsync<JsonElement>("/v1/courses")).EnumerateArray());

        Assert.Equal(HttpStatusCode.NoContent, await alice.DeleteAsync($"/v1/courses/{courseId}/invites/{code}").Status());
        Assert.Equal(HttpStatusCode.NotFound, await bob.PostAsync($"/v1/join/{code}", null).Status());
        Assert.Equal(HttpStatusCode.NotFound, await bob.PostAsync("/v1/join/nope", null).Status());
    }

    [Fact]
    public async Task Opening_one_invite_link_several_times_at_once_joins_once_and_never_fails()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Shared" }).Id();
        var code = (await alice.PostAsJsonAsync($"/v1/courses/{courseId}/invites", new { }).Json()).GetProperty("code").GetString()!;

        var bob = As(Bob);
        var answers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => bob.PostAsync($"/v1/join/{code}", null)));
        Assert.All(answers, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        Assert.Equal(2, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/members")).GetArrayLength());
        Assert.Equal(1, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/invites"))[0].GetProperty("uses").GetInt32());
    }

    [Fact]
    public async Task Members_are_listed_by_the_name_Identity_last_announced()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Shared" }).Id();
        var code = (await alice.PostAsJsonAsync($"/v1/courses/{courseId}/invites", new { }).Json()).GetProperty("code").GetString()!;
        await As(Bob).PostAsync($"/v1/join/{code}", null);

        string? NameOf(JsonElement members, Guid user) =>
            members.EnumerateArray().Single(m => m.GetProperty("userId").GetGuid() == user).GetProperty("name").GetString();

        var members = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/members");
        Assert.Null(NameOf(members, Bob));

        var t0 = DateTimeOffset.UtcNow;
        var named = new UserProfileChanged(Guid.NewGuid(), t0, new UserId(Bob), "Bob Martin");
        var renamed = new UserProfileChanged(Guid.NewGuid(), t0.AddMinutes(1), new UserId(Bob), "Robert Martin");
        var stale = new UserProfileChanged(Guid.NewGuid(), t0.AddSeconds(30), new UserId(Bob), "Bobby");
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            Assert.True(await AccountCleanup.RenameAsync(db, named, default));
            Assert.False(await AccountCleanup.RenameAsync(db, named, default));
            Assert.True(await AccountCleanup.RenameAsync(db, renamed, default));
            Assert.True(await AccountCleanup.RenameAsync(db, stale, default));
        }
        members = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/members");
        Assert.Equal("Robert Martin", NameOf(members, Bob));

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            await AccountCleanup.ApplyAsync(db, new UserDeleted(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(Bob)), default);
            Assert.Equal(0, await db.People.CountAsync(p => p.UserId == Bob));
        }
    }

    [Fact]
    public async Task A_batch_saves_its_topics_and_items_together_or_not_at_all()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Batch" }).Id();
        await alice.PutAsJsonAsync($"/v1/courses/{courseId}/topics", new[] { new { id = "abg", name = "ABG interpretation" }, new { id = "o2", name = "Oxygen delivery" } });

        var bad = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/items/batch", new
        {
            topics = new[] { new { id = "vent", name = "Ventilation" } },
            items = new object[]
            {
                new { id = "v1", type = "card", topic = "vent", front = "PEEP?", back = "Positive end-expiratory pressure", source = "lecture 5 p.2" },
                new { id = "v2", type = "card", topic = "vent", front = "", back = "x", source = "lecture 5 p.2" },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var topics = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/topics");
        Assert.DoesNotContain(topics.EnumerateArray(), t => t.GetProperty("slug").GetString() == "vent");
        Assert.Empty((await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/items")).EnumerateArray());

        var good = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/items/batch", new
        {
            topics = new[] { new { id = "vent", name = "Ventilation" } },
            items = new object[] { new { id = "v1", type = "card", topic = "vent", front = "PEEP?", back = "Positive end-expiratory pressure", source = "lecture 5 p.2" } },
        });
        Assert.Equal(HttpStatusCode.Created, good.StatusCode);
        topics = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/topics");
        Assert.Equal(["abg", "o2", "vent"], topics.EnumerateArray().OrderBy(t => t.GetProperty("order").GetInt32()).Select(t => t.GetProperty("slug").GetString()));
        Assert.Single((await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/items")).EnumerateArray());

        await alice.PutAsJsonAsync($"/v1/courses/{courseId}/topics", new[] { new { id = "o2", name = "Oxygen therapy" } });
        topics = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/topics");
        Assert.Equal(["abg", "o2", "vent"], topics.EnumerateArray().OrderBy(t => t.GetProperty("order").GetInt32()).Select(t => t.GetProperty("slug").GetString()));
    }

    [Fact]
    public async Task A_course_exported_to_Anki_imports_into_another_course_under_the_same_topics()
    {
        var alice = As(Alice);
        var from = await alice.PostAsJsonAsync("/v1/courses", new { name = "Respiratory Nursing" }).Id();
        await alice.PutAsJsonAsync($"/v1/courses/{from}/topics", new[] { new { id = "abg", name = "ABG interpretation" }, new { id = "o2", name = "Oxygen delivery" } });
        await alice.PostAsJsonAsync($"/v1/courses/{from}/items", new object[]
        {
            new { id = "c1", type = "card", topic = "abg", front = "Normal pH?", back = "7.35 to 7.45", source = "lecture 3 p.1" },
            new { id = "c2", type = "card", topic = "o2", front = "Nasal cannula flow?", back = "1 to 6 L/min", source = "lecture 3 p.2" },
        });
        var apkg = await alice.GetByteArrayAsync($"/v1/courses/{from}/export/anki");

        var into = await alice.PostAsJsonAsync("/v1/courses", new { name = "Revision" }).Id();
        await alice.PutAsJsonAsync($"/v1/courses/{into}/topics", new[] { new { id = "acid-base", name = "abg  INTERPRETATION" } });
        using var form = new MultipartFormDataContent { { new ByteArrayContent(apkg), "file", "Respiratory Nursing.apkg" } };
        var imported = await alice.PostAsync($"/v1/courses/{into}/import/anki", form).Json();
        Assert.Equal(2, imported.GetProperty("items").GetInt32());
        Assert.Equal(2, imported.GetProperty("topics").GetInt32());

        var topics = (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{into}/topics")).EnumerateArray()
            .ToDictionary(t => t.GetProperty("name").GetString()!, t => t.GetProperty("itemCount").GetInt32());
        Assert.Equal(2, topics.Count);
        Assert.Equal(1, topics["abg  INTERPRETATION"]);
        Assert.Equal(1, topics["Oxygen delivery"]);
        Assert.Equal(2, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{from}/items")).GetArrayLength());
    }

    [Fact]
    public async Task The_owner_sets_the_course_code_and_exam_day_and_a_member_cannot()
    {
        var alice = As(Alice);
        var created = await alice.PostAsJsonAsync("/v1/courses", new { name = "Resp" }).Json();
        var courseId = created.GetProperty("id").GetGuid();
        Assert.Equal(JsonValueKind.Null, created.GetProperty("examOn").ValueKind);

        var patched = await alice.PatchAsJsonAsync($"/v1/courses/{courseId}", new { code = "NURS 241", examOn = "2026-10-18" });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var dto = await patched.Json();
        Assert.Equal("NURS 241", dto.GetProperty("code").GetString());
        Assert.Equal("2026-10-18", dto.GetProperty("examOn").GetString());

        var list = await alice.GetFromJsonAsync<JsonElement>("/v1/courses");
        Assert.Equal("2026-10-18", list[0].GetProperty("examOn").GetString());
        var cleared = await alice.PatchAsJsonAsync($"/v1/courses/{courseId}", new { examOn = "" }).Json();
        Assert.Equal(JsonValueKind.Null, cleared.GetProperty("examOn").ValueKind);

        Assert.Equal(HttpStatusCode.BadRequest, await alice.PatchAsJsonAsync($"/v1/courses/{courseId}", new { examOn = "18/10/2026" }).Status());
        Assert.Equal(HttpStatusCode.Forbidden, await As(Bob).PatchAsJsonAsync($"/v1/courses/{courseId}", new { name = "Mine" }).Status());
    }

    [Fact]
    public async Task Material_extracted_event_indexes_pages_for_search()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Resp" }).Id();
        var materialId = Guid.NewGuid();
        var evt = new MaterialExtracted(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(courseId), new MaterialId(materialId), new UserId(Alice), "week3.pdf", 2);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            var material = scope.ServiceProvider.GetRequiredService<IMaterialGateway>();
            Assert.True(await SourceIndexer.ApplyAsync(db, material, evt, default));
            Assert.False(await SourceIndexer.ApplyAsync(db, material, evt, default));
        }

        var sources = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/sources");
        Assert.Equal("week3.pdf", sources[0].GetProperty("fileName").GetString());
        Assert.Equal(2, sources[0].GetProperty("pageCount").GetInt32());

        var hits = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/search?q=saturation");
        Assert.Equal(1, hits.GetArrayLength());
        Assert.Equal(2, hits[0].GetProperty("page").GetInt32());
        Assert.Equal("week3.pdf", hits[0].GetProperty("fileName").GetString());
        Assert.Contains("88 to 92", hits[0].GetProperty("snippet").GetString());

        var page = await alice.GetFromJsonAsync<JsonElement>($"/v1/sources/{materialId}/pages/1");
        Assert.Contains("7.35", page.GetProperty("text").GetString());

        var bob = As(Bob);
        Assert.Equal(HttpStatusCode.Forbidden, await bob.GetAsync($"/v1/courses/{courseId}/search?q=hypoxia").Status());
        Assert.Equal(HttpStatusCode.Forbidden, await bob.GetAsync($"/v1/sources/{materialId}/pages/1").Status());

        await InScope<LibraryDbContext>(async db =>
            Assert.True(await SourceIndexer.RemoveAsync(db, new MaterialRemoved(Guid.NewGuid(), DateTimeOffset.UtcNow, new CourseId(courseId), new MaterialId(materialId)), default)));
        Assert.Equal(0, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/sources")).GetArrayLength());
        Assert.Equal(0, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/search?q=hypoxia")).GetArrayLength());
    }

    [Fact]
    public async Task Requests_without_a_user_are_unauthorized() =>
        Assert.Equal(HttpStatusCode.Unauthorized, await Factory.CreateDefaultClient().GetAsync("/v1/courses").Status());

    [Fact]
    public async Task Course_topics_and_items_round_trip_and_are_scoped_to_members()
    {
        var alice = As(Alice);

        var created = await alice.PostAsJsonAsync("/v1/courses", new { name = "Respiratory Nursing", subject = "Nursing" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var courseId = (await created.Json()).GetProperty("id").GetGuid();

        var topics = await alice.PutAsJsonAsync($"/v1/courses/{courseId}/topics",
            new[] { new { id = "abg", name = "ABG Interpretation", blurb = "gases", order = 1 } });
        Assert.Equal(HttpStatusCode.OK, topics.StatusCode);

        var good = new { id = "b1", type = "card", topic = "abg", source = "Seed p.1", front = "Normal pH?", back = "7.35-7.45" };
        var bad  = new { id = "b2", type = "mcq", topic = "abg", source = "Seed", stem = "?", options = new[] { new { text = "A", correct = true, rationale = (string?)null } } };

        var rejected = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/items", new object[] { good, bad });
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        var body = await rejected.Json();
        Assert.Equal(1, body.GetProperty("rejected").GetArrayLength());
        Assert.Equal(1, body.GetProperty("rejected")[0].GetProperty("index").GetInt32());

        var ok = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/items", new object[] { good });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);

        await InScope<LibraryDbContext>(async db => Assert.Contains("Normal pH?", (await db.Outbox.SingleAsync(m => m.Type == nameof(ItemsPublished))).Payload));

        var republished = await alice.PostAsync($"/v1/courses/{courseId}/republish", null);
        Assert.Equal(HttpStatusCode.OK, republished.StatusCode);
        Assert.Equal(1, (await republished.Json()).GetProperty("items").GetInt32());
        await InScope<LibraryDbContext>(async db => Assert.Equal(2, await db.Outbox.CountAsync(m => m.Type == nameof(ItemsPublished))));

        var listed = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/topics");
        Assert.Equal(1, listed[0].GetProperty("itemCount").GetInt32());

        var items = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/items?topic=abg");
        Assert.Equal("Normal pH?", items[0].GetProperty("payload").GetProperty("front").GetString());
        Assert.Equal("card", items[0].GetProperty("type").GetString());

        var alias = await alice.GetFromJsonAsync<JsonElement>("/v1/topics");
        Assert.Equal("ABG Interpretation", alias[0].GetProperty("name").GetString());

        var bob = As(Bob);
        Assert.Equal(HttpStatusCode.Forbidden, await bob.GetAsync($"/v1/courses/{courseId}/topics").Status());
        Assert.Empty((await bob.GetFromJsonAsync<JsonElement>("/v1/courses")).EnumerateArray());
    }

    [Fact]
    public async Task A_card_can_be_edited_in_place_and_deleted_and_learning_hears_both()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Cards" }).Id();
        await alice.PutAsJsonAsync($"/v1/courses/{courseId}/topics", new[] { new { id = "abg", name = "ABG" }, new { id = "vent", name = "Ventilation" } });
        var created = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/items", new object[] { new { id = "c1", type = "card", topic = "abg", source = "Written by hand", front = "Front one", back = "Back one" } });
        var itemId = (await created.Json()).GetProperty("ids")[0].GetGuid();

        var edited = await alice.PatchAsJsonAsync($"/v1/items/{itemId}", new { front = "Front two", topic = "vent", extra = "a note" });
        Assert.Equal(HttpStatusCode.OK, edited.StatusCode);
        var dto = await edited.Json();
        Assert.Equal(2, dto.GetProperty("version").GetInt32());
        Assert.Equal("vent", dto.GetProperty("topic").GetString());
        Assert.Equal("Front two", dto.GetProperty("payload").GetProperty("front").GetString());
        Assert.Equal("Back one", dto.GetProperty("payload").GetProperty("back").GetString());
        Assert.Equal("a note", dto.GetProperty("payload").GetProperty("extra").GetString());
        Assert.Equal("c1", dto.GetProperty("key").GetString());

        var refused = await alice.PatchAsJsonAsync($"/v1/items/{itemId}", new { back = " " });
        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Equal("Back one", (await alice.GetFromJsonAsync<JsonElement>($"/v1/items/{itemId}")).GetProperty("payload").GetProperty("back").GetString());

        var bob = As(Bob);
        Assert.Equal(HttpStatusCode.Forbidden, await bob.PatchAsJsonAsync($"/v1/items/{itemId}", new { front = "x" }).Status());
        Assert.Equal(HttpStatusCode.Forbidden, await bob.DeleteAsync($"/v1/items/{itemId}").Status());

        Assert.Equal(HttpStatusCode.NoContent, await alice.DeleteAsync($"/v1/items/{itemId}").Status());
        Assert.Equal(HttpStatusCode.NotFound, await alice.GetAsync($"/v1/items/{itemId}").Status());
        Assert.Equal(0, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}/items")).GetArrayLength());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
        Assert.Equal(2, await db.Outbox.CountAsync(m => m.Type == nameof(ItemsPublished)));
        var removed = await db.Outbox.SingleAsync(m => m.Type == nameof(ItemsRemoved));
        Assert.Contains(itemId.ToString(), removed.Payload);
    }

    [Fact]
    public async Task Import_accepts_the_generator_bundle_and_is_idempotent()
    {
        var alice = As(Alice);
        var courseId = await alice.PostAsJsonAsync("/v1/courses", new { name = "Import test" }).Id();

        var bundle = new
        {
            topics = new[] { new { id = "abg", name = "ABG", blurb = "", order = 1 } },
            notes = new[] { new { id = "n1", topic = "abg", title = "ABG notes", html = "<p>x</p>", source = "Seed" } },
            items = new object[]
            {
                new { id = "a1", type = "card", topic = "abg", source = "Seed", front = "Q", back = "A" },
                new { id = "a2", type = "recall", topic = "abg", source = "Seed", prompt = "Explain", keyPoints = new[] { "k" } },
            },
        };
        var first = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/import", bundle).Json();
        Assert.Equal(2, first.GetProperty("items").GetInt32());
        Assert.Equal(1, first.GetProperty("notes").GetInt32());

        var second = await alice.PostAsJsonAsync($"/v1/courses/{courseId}/import", bundle).Json();
        Assert.Equal(0, second.GetProperty("items").GetInt32());

        var detail = await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{courseId}");
        Assert.Equal(2, detail.GetProperty("itemCount").GetInt32());
    }

    [Fact]
    public async Task Deleting_a_user_hands_shared_courses_on_and_deletes_solo_ones()
    {
        var alice = As(Alice);
        var solo = await alice.PostAsJsonAsync("/v1/courses", new { name = "Solo" }).Id();
        var shared = await alice.PostAsJsonAsync("/v1/courses", new { name = "Shared" }).Id();
        await InScope<LibraryDbContext>(db =>
        {
            db.Members.Add(new Library.Domain.CourseMember { CourseId = shared, UserId = Bob, Role = Library.Domain.CourseRole.Member, JoinedAt = DateTimeOffset.UtcNow });
            return db.SaveChangesAsync();
        });

        var evt = new UserDeleted(Guid.NewGuid(), DateTimeOffset.UtcNow, new UserId(Alice));
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
            Assert.True(await AccountCleanup.ApplyAsync(db, evt, default));
            Assert.False(await AccountCleanup.ApplyAsync(db, evt, default));
            Assert.Equal(1, await db.Outbox.CountAsync(m => m.Type == nameof(CourseDeleted)));
            Assert.Equal(0, await db.Members.CountAsync(m => m.UserId == Alice));
        }

        var bob = As(Bob);
        var mine = await bob.GetFromJsonAsync<JsonElement>("/v1/courses");
        Assert.Equal(1, mine.GetArrayLength());
        Assert.Equal("Shared", mine[0].GetProperty("name").GetString());
        Assert.Equal("Owner", mine[0].GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.NotFound, await bob.GetAsync($"/v1/courses/{solo}").Status());
    }
}
