using System.Net.Http.Headers;
using Ayence.Identity.Mail;

namespace Ayence.Tests;

public abstract class IdentityTest : ServiceTest<Identity.Marker>
{
    private readonly string _keyPath = Path.Combine(Path.GetTempPath(), $"ayence-test-key-{Guid.NewGuid():N}.pem");
    protected readonly CapturingMail Mail = new();

    protected IdentityTest() : base("Identity") { }

    protected override void Configure(IWebHostBuilder b)
    {
        b.UseSetting("Jwt:KeyPath", _keyPath);
        b.UseSetting("Cookie:Path", "/");
        b.UseSetting("Passwords:CheckBreached", "false");
        b.ConfigureServices(s => Replace<IEmailSender>(s, Mail));
    }

    protected sealed class CapturingMail : IEmailSender
    {
        public List<EmailMessage> Sent { get; } = [];
        public Task SendAsync(EmailMessage message, CancellationToken ct) { Sent.Add(message); return Task.CompletedTask; }
    }

    protected static HttpRequestMessage Req(HttpMethod method, string path, string token, object? body = null)
    {
        var req = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return req;
    }

    public override void Dispose()
    {
        base.Dispose();
        try { File.Delete(_keyPath); } catch { }
    }
}
