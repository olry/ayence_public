using Ayence.Identity.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ayence.Identity.Api;

public sealed class TokenPruner(IServiceScopeFactory scopes, ILogger<TokenPruner> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
                var now = DateTimeOffset.UtcNow;
                var tokens = await db.RefreshTokens
                    .Where(t => (t.RevokedAt != null && t.RevokedAt < now.AddDays(-30)) || t.ExpiresAt < now.AddDays(-30))
                    .ExecuteDeleteAsync(ct);
                var events = await db.AuthEvents.Where(e => e.At < now.AddDays(-400)).ExecuteDeleteAsync(ct);
                if (tokens + events > 0) log.LogInformation("pruned {Tokens} refresh tokens and {Events} audit events", tokens, events);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "prune failed");
            }
            await Task.Delay(TimeSpan.FromHours(6), ct).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
