using System.Net.Http.Json;

namespace Ayence.Library.Api;

public sealed record MaterialPageDto(int Number, string Text);

public interface IMaterialGateway
{
    Task<IReadOnlyList<MaterialPageDto>> PagesAsync(Guid materialId, Guid asUser, CancellationToken ct);
}

public sealed class HttpMaterialGateway(HttpClient http) : IMaterialGateway
{
    public async Task<IReadOnlyList<MaterialPageDto>> PagesAsync(Guid materialId, Guid asUser, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, $"/v1/files/{materialId}/pages").AsUser(asUser);
        using var res = await http.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();
        return await res.Content.ReadFromJsonAsync<List<MaterialPageDto>>(ct) ?? [];
    }
}
