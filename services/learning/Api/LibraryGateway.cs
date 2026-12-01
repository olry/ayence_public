using System.Net.Http.Json;

namespace Ayence.Learning.Api;

public sealed record LibraryCourse(Guid Id, string Name);

public interface ILibraryGateway
{
    Task<IReadOnlyList<LibraryCourse>> CoursesAsync(Guid userId, CancellationToken ct);
}

public sealed class HttpLibraryGateway(HttpClient http) : ILibraryGateway
{
    public async Task<IReadOnlyList<LibraryCourse>> CoursesAsync(Guid userId, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, "/v1/courses").AsUser(userId);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<List<LibraryCourse>>(ct) ?? [];
    }
}
