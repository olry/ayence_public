using System.Security.Cryptography;
using System.Text;

namespace Ayence.Identity.Security;

public sealed record BreachCheckOptions
{
    public bool CheckBreached { get; init; } = true;
    public int TimeoutMs { get; init; } = 2500;
}

public sealed class BreachedPasswords(HttpClient http, BreachCheckOptions options, ILogger<BreachedPasswords> log)
{
    public const string Message = "That password appears in a known data breach. Choose a different one.";

    internal static bool Contains(string body, string suffix)
    {
        foreach (var line in body.AsSpan().EnumerateLines())
        {
            var colon = line.IndexOf(':');
            if (colon <= 0 || !line[..colon].Equals(suffix, StringComparison.OrdinalIgnoreCase)) continue;
            return !line[(colon + 1)..].Trim().Equals("0", StringComparison.Ordinal);
        }
        return false;
    }

    public async Task<bool> IsBreachedAsync(string password, CancellationToken ct)
    {
        if (!options.CheckBreached) return false;
        var sha = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes(password)));
        var prefix = sha[..5];
        var suffix = sha[5..];
        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(options.TimeoutMs);
            using var res = await http.GetAsync($"range/{prefix}", cts.Token);
            if (!res.IsSuccessStatusCode) return false;
            var body = await res.Content.ReadAsStringAsync(cts.Token);
            return Contains(body, suffix);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            log.LogWarning(ex, "breached-password check unavailable; accepting password unchecked");
            return false;
        }
    }
}
