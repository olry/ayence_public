using System.IO.Compression;
using System.Text;
using Ayence.Contracts.Events;
using Ayence.Material.Api;
using Ayence.Material.Persistence;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace Ayence.Tests;

public abstract class MaterialTest : ServiceTest<Material.Marker>
{
    protected static readonly Guid Course = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    protected readonly string Root = Path.Combine(Path.GetTempPath(), "ayence-test-blobs", Guid.NewGuid().ToString("N"));

    protected MaterialTest() : base("Material") { }

    private sealed class FakeLibrary : ILibraryGateway
    {
        public Task<bool> IsMemberAsync(Guid userId, Guid courseId, CancellationToken ct) =>
            Task.FromResult(userId == Alice && courseId == Course);
    }

    protected override void Configure(IWebHostBuilder b)
    {
        b.UseSetting("Storage:Root", Root);
        b.ConfigureServices(s => Replace<ILibraryGateway>(s, new FakeLibrary()));
    }

    protected static Task<HttpResponseMessage> Upload(HttpClient c, byte[] bytes, string name) =>
        c.PostAsync($"/v1/courses/{Course}/files", new MultipartFormDataContent { { new ByteArrayContent(bytes), "file", name } });

    protected string[] Blobs() => Directory.Exists(Root) ? Directory.GetFiles(Root, "*", SearchOption.AllDirectories) : [];

    public override void Dispose()
    {
        base.Dispose();
        try { if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true); } catch { }
    }
}

public sealed class MaterialApiTests : MaterialTest
{
    [Fact]
    public async Task A_course_cannot_grow_past_its_storage_quota()
    {
        using var small = Build(("Storage:MaxCourseBytes", "1000"));
        var alice = As(Alice, small);
        var first = Encoding.UTF8.GetBytes(new string('a', 600));
        var second = Encoding.UTF8.GetBytes(new string('b', 600));
        Assert.Equal(HttpStatusCode.Created, await Upload(alice, first, "one.txt").Status());
        var over = await Upload(alice, second, "two.txt");
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, over.StatusCode);
        Assert.Equal("quota_exceeded", (await over.Json()).GetProperty("code").GetString());
        Assert.Equal(1, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{Course}/files")).GetArrayLength());
        Assert.Single(Blobs());
        Assert.Equal(HttpStatusCode.Created, await Upload(alice, Encoding.UTF8.GetBytes(new string('c', 300)), "three.txt").Status());
    }

    private static byte[] OfficeZip(params (string path, string xml)[] parts)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var (path, xml) in parts)
            {
                using var w = new StreamWriter(zip.CreateEntry(path).Open());
                w.Write(xml);
            }
        return ms.ToArray();
    }

    [Fact]
    public async Task Word_and_PowerPoint_files_are_read_page_by_page()
    {
        var alice = As(Alice);
        const string w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
        var docx = OfficeZip(("word/document.xml", $"""<w:document xmlns:w="{w}"><w:body><w:p><w:r><w:t>Arterial blood gases.</w:t></w:r></w:p><w:p><w:r><w:t>Normal pH is 7.35 to 7.45.</w:t></w:r></w:p><w:p><w:r><w:lastRenderedPageBreak/><w:t>Second page: hypoxia.</w:t></w:r></w:p></w:body></w:document>"""));
        var created = await Upload(alice, docx, "week3.docx");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Json()).GetProperty("id").GetGuid();
        var done = await WaitForExtraction(alice, id);
        Assert.Equal("extracted", done.GetProperty("status").GetString());
        Assert.Equal(2, done.GetProperty("pageCount").GetInt32());
        var pages = await alice.GetFromJsonAsync<JsonElement>($"/v1/files/{id}/pages");
        Assert.Contains("Normal pH is 7.35 to 7.45.", pages[0].GetProperty("text").GetString());
        Assert.StartsWith("Second page", pages[1].GetProperty("text").GetString());

        const string a = "http://schemas.openxmlformats.org/drawingml/2006/main";
        var pptx = OfficeZip(
            ("ppt/slides/slide2.xml", $"""<p:sld xmlns:p="x" xmlns:a="{a}"><a:p><a:r><a:t>Slide two</a:t></a:r></a:p></p:sld>"""),
            ("ppt/slides/slide1.xml", $"""<p:sld xmlns:p="x" xmlns:a="{a}"><a:p><a:r><a:t>Oxygen </a:t></a:r><a:r><a:t>delivery</a:t></a:r></a:p><a:p><a:r><a:t>Target 88 to 92 percent</a:t></a:r></a:p></p:sld>"""),
            ("ppt/slides/slide10.xml", $"""<p:sld xmlns:p="x" xmlns:a="{a}"><a:p><a:r><a:t>Slide ten</a:t></a:r></a:p></p:sld>"""));
        var slides = await Upload(alice, pptx, "lecture.pptx");
        Assert.Equal(HttpStatusCode.Created, slides.StatusCode);
        var sid = (await slides.Json()).GetProperty("id").GetGuid();
        var sdone = await WaitForExtraction(alice, sid);
        Assert.Equal(3, sdone.GetProperty("pageCount").GetInt32());
        var stext = await alice.GetFromJsonAsync<JsonElement>($"/v1/files/{sid}/pages");
        Assert.Equal("Oxygen delivery\nTarget 88 to 92 percent", stext[0].GetProperty("text").GetString());
        Assert.Equal("Slide ten", stext[2].GetProperty("text").GetString());
    }

    private static async Task<JsonElement> WaitForExtraction(HttpClient c, Guid id)
    {
        for (var i = 0; i < 80; i++)
        {
            var file = await c.GetFromJsonAsync<JsonElement>($"/v1/files/{id}");
            var status = file.GetProperty("status").GetString();
            if (status is "extracted" or "failed") return file;
            await Task.Delay(250);
        }
        throw new TimeoutException("extraction did not finish");
    }

    [Fact]
    public async Task Text_upload_is_extracted_deduplicated_scoped_and_removable()
    {
        var alice = As(Alice);
        var bytes = Encoding.UTF8.GetBytes("Normal arterial pH is 7.35 to 7.45.\r\nHypoxia is low tissue oxygen.\0");

        var created = await Upload(alice, bytes, "notes.txt");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var dto = await created.Json();
        var id = dto.GetProperty("id").GetGuid();
        Assert.Equal("uploaded", dto.GetProperty("status").GetString());
        Assert.Equal("text/plain", dto.GetProperty("contentType").GetString());

        var done = await WaitForExtraction(alice, id);
        Assert.Equal("extracted", done.GetProperty("status").GetString());
        Assert.Equal(1, done.GetProperty("pageCount").GetInt32());

        var pages = await alice.GetFromJsonAsync<JsonElement>($"/v1/files/{id}/pages");
        Assert.Equal(1, pages.GetArrayLength());
        Assert.Equal("Normal arterial pH is 7.35 to 7.45.\nHypoxia is low tissue oxygen.", pages[0].GetProperty("text").GetString());

        var text = await alice.GetStringAsync($"/v1/files/{id}/text");
        Assert.StartsWith("[notes.txt p.1]", text);

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MaterialDbContext>();
            var evt = await db.Outbox.SingleAsync(m => m.Type == nameof(MaterialExtracted));
            Assert.Contains("notes.txt", evt.Payload);
            Assert.Contains(Alice.ToString(), evt.Payload);
        }

        var again = await Upload(alice, bytes, "notes-copy.txt");
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal(id, (await again.Json()).GetProperty("id").GetGuid());
        Assert.Equal(1, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{Course}/files")).GetArrayLength());

        var bob = As(Bob);
        Assert.Equal(HttpStatusCode.Forbidden, await bob.GetAsync($"/v1/courses/{Course}/files").Status());
        Assert.Equal(HttpStatusCode.Forbidden, await bob.GetAsync($"/v1/files/{id}/pages").Status());
        Assert.Equal(HttpStatusCode.Forbidden, await Upload(bob, bytes, "x.txt").Status());

        var bad = await Upload(alice, bytes, "slides.key");
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, await alice.DeleteAsync($"/v1/files/{id}").Status());
        Assert.Equal(0, (await alice.GetFromJsonAsync<JsonElement>($"/v1/courses/{Course}/files")).GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, await alice.GetAsync($"/v1/files/{id}").Status());
        Assert.Empty(Blobs());
        await InScope<MaterialDbContext>(async db => Assert.Equal(1, await db.Outbox.CountAsync(m => m.Type == nameof(MaterialRemoved))));
    }

    [Fact]
    public async Task Pdf_upload_is_extracted_page_by_page()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        builder.AddPage(PageSize.A4).AddText("Page one covers alveolar ventilation.", 12, new PdfPoint(50, 700), font);
        builder.AddPage(PageSize.A4).AddText("Page two covers oxygen dissociation.", 12, new PdfPoint(50, 700), font);
        var pdf = builder.Build();

        var alice = As(Alice);
        var created = await Upload(alice, pdf, "Week 3 lecture.pdf");
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var id = (await created.Json()).GetProperty("id").GetGuid();

        var done = await WaitForExtraction(alice, id);
        Assert.Equal("extracted", done.GetProperty("status").GetString());
        Assert.Equal(2, done.GetProperty("pageCount").GetInt32());

        var pages = await alice.GetFromJsonAsync<JsonElement>($"/v1/files/{id}/pages");
        Assert.Equal(2, pages.GetArrayLength());
        Assert.Equal(1, pages[0].GetProperty("number").GetInt32());
        Assert.Contains("alveolar ventilation", pages[0].GetProperty("text").GetString());
        Assert.Contains("oxygen dissociation", pages[1].GetProperty("text").GetString());
    }

    [Fact]
    public async Task Pdf_without_a_text_layer_fails_with_a_reason_and_can_be_requeued()
    {
        var builder = new PdfDocumentBuilder();
        builder.AddPage(PageSize.A4);
        var alice = As(Alice);
        var id = await Upload(alice, builder.Build(), "scan.pdf").Id();

        var done = await WaitForExtraction(alice, id);
        Assert.Equal("failed", done.GetProperty("status").GetString());
        Assert.Contains("OCR", done.GetProperty("error").GetString());

        var requeued = await alice.PostAsync($"/v1/files/{id}/extract", null);
        Assert.Equal(HttpStatusCode.Accepted, requeued.StatusCode);
        Assert.Equal("failed", (await WaitForExtraction(alice, id)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Deleting_the_course_removes_files_and_blobs()
    {
        var alice = As(Alice);
        var id = await Upload(alice, Encoding.UTF8.GetBytes("Some notes."), "notes.txt").Id();
        await WaitForExtraction(alice, id);
        Assert.Single(Blobs());

        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MaterialDbContext>();
        var store = scope.ServiceProvider.GetRequiredService<Material.Storage.IBlobStore>();
        var evt = new CourseDeleted(Guid.NewGuid(), DateTimeOffset.UtcNow, new Contracts.CourseId(Course));
        Assert.True(await MaterialCleanup.CourseDeletedAsync(db, store, evt, default));
        Assert.False(await MaterialCleanup.CourseDeletedAsync(db, store, evt, default));
        Assert.Equal(0, await db.Files.CountAsync());
        Assert.Equal(0, await db.Pages.CountAsync());
        Assert.Empty(Blobs());
    }
}
