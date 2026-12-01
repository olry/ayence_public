using System.Net;
using System.Net.Mail;
using System.Text;

namespace Ayence.Identity.Mail;

public sealed record EmailMessage(string To, string Subject, string Body);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}

public sealed record MailOptions
{
    public string Provider { get; init; } = "file";
    public string From { get; init; } = "Ayence <no-reply@localhost>";
    public string Directory { get; init; } = ".mail";
    public SmtpOptions Smtp { get; init; } = new();
}

public sealed record SmtpOptions
{
    public string Host { get; init; } = "";
    public int Port { get; init; } = 587;
    public string User { get; init; } = "";
    public string Password { get; init; } = "";
    public bool UseSsl { get; init; } = true;
}

public sealed class FileEmailSender(MailOptions options, IHostEnvironment env, ILogger<FileEmailSender> log) : IEmailSender
{
    public async Task SendAsync(EmailMessage m, CancellationToken ct)
    {
        var dir = Path.IsPathRooted(options.Directory) ? options.Directory : Path.Combine(env.ContentRootPath, options.Directory);
        System.IO.Directory.CreateDirectory(dir);
        var safeTo = string.Concat(m.To.Select(c => char.IsLetterOrDigit(c) || c is '@' or '.' or '-' or '_' ? c : '_'));
        var path = Path.Combine(dir, $"{DateTimeOffset.UtcNow:yyyyMMdd-HHmmss-fff}-{safeTo}.txt");
        var text = new StringBuilder()
            .AppendLine($"From: {options.From}").AppendLine($"To: {m.To}").AppendLine($"Subject: {m.Subject}")
            .AppendLine($"Date: {DateTimeOffset.UtcNow:R}").AppendLine().Append(m.Body).ToString();
        await File.WriteAllTextAsync(path, text, ct);
        log.LogInformation("mail to {To}: {Subject}\n{Body}", m.To, m.Subject, m.Body);
    }
}

public sealed class SmtpEmailSender(MailOptions options) : IEmailSender
{
    public async Task SendAsync(EmailMessage m, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(options.Smtp.Host)) throw new InvalidOperationException("Mail:Smtp:Host is not set.");
        using var client = new SmtpClient(options.Smtp.Host, options.Smtp.Port)
        {
            EnableSsl = options.Smtp.UseSsl,
            Credentials = string.IsNullOrEmpty(options.Smtp.User) ? null : new NetworkCredential(options.Smtp.User, options.Smtp.Password),
        };
        using var mail = new MailMessage(options.From, m.To, m.Subject, m.Body) { BodyEncoding = Encoding.UTF8, SubjectEncoding = Encoding.UTF8 };
        await client.SendMailAsync(mail, ct);
    }
}
