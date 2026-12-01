using System.Net;

namespace Ayence.Material.Api;

public interface ILibraryGateway
{
    Task<bool> IsMemberAsync(Guid userId, Guid courseId, CancellationToken ct);
}

public sealed class HttpLibraryGateway(HttpClient http) : ILibraryGateway
{
    public async Task<bool> IsMemberAsync(Guid userId, Guid courseId, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"/v1/courses/{courseId}").AsUser(userId);
        using var res = await http.SendAsync(req, ct);
        if (res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound) return false;
        res.EnsureSuccessStatusCode();
        return true;
    }
}
