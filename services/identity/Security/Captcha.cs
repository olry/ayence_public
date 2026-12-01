using System.Text.Json;

namespace Ayence.Identity.Security;

public sealed record CaptchaOptions
{
    public string Provider { get; init; } = "none";
    public string SiteKey { get; init; } = "";
    public string Secret { get; init; } = "";
    public int TimeoutMs { get; init; } = 4000;

    public bool Enabled => !Provider.Equals("none", StringComparison.OrdinalIgnoreCase);
}

public interface ICaptcha
{
    bool Enabled { get; }
    Task<bool> VerifyAsync(string? token, string? ip, CancellationToken ct);
}

public sealed class NoCaptcha : ICaptcha
{
    public bool Enabled => false;
    public Task<bool> VerifyAsync(string? token, string? ip, CancellationToken ct) => Task.FromResult(true);
}

public sealed class TurnstileCaptcha(HttpClient http, CaptchaOptions options, ILogger<TurnstileCaptcha> log) : ICaptcha
{
    public bool Enabled => true;

    public async Task<bool> VerifyAsync(string? token, string? ip, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var form = new Dictionary<string, string> { ["secret"] = options.Secret, ["response"] = token };
        if (!string.IsNullOrEmpty(ip)) form["remoteip"] = ip;
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(options.TimeoutMs);
            using var res = await http.PostAsync("turnstile/v0/siteverify", new FormUrlEncodedContent(form), cts.Token);
            if (!res.IsSuccessStatusCode) { log.LogWarning("turnstile answered {Status}", (int)res.StatusCode); return false; }
            using var doc = await JsonDocument.ParseAsync(await res.Content.ReadAsStreamAsync(cts.Token), cancellationToken: cts.Token);
            var ok = doc.RootElement.TryGetProperty("success", out var s) && s.ValueKind == JsonValueKind.True;
            if (!ok && doc.RootElement.TryGetProperty("error-codes", out var errors)) log.LogInformation("turnstile refused: {Errors}", errors.ToString());
            return ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(ex, "turnstile unavailable; refusing registration");
            return false;
        }
    }
}
