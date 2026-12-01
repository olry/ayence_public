namespace Ayence.Material.Storage;

public interface IBlobStore
{
    Task PutAsync(string key, Stream content, CancellationToken ct);
    Task<Stream> OpenAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}

public sealed record StorageOptions
{
    public string Root { get; init; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ayence", "material");
    public long MaxCourseBytes { get; init; } = 2L * 1024 * 1024 * 1024;
}

public sealed class FileSystemBlobStore(StorageOptions options) : IBlobStore
{
    private string PathOf(string key)
    {
        if (key.Length < 4 || key.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '-')) throw new ArgumentException("bad blob key", nameof(key));
        return Path.Combine(options.Root, key[..2], key);
    }

    public async Task PutAsync(string key, Stream content, CancellationToken ct)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var tmp = path + ".part";
        await using (var f = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 16, useAsync: true))
            await content.CopyToAsync(f, ct);
        File.Move(tmp, path, overwrite: true);
    }

    public Task<Stream> OpenAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream>(new FileStream(PathOf(key), FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16, useAsync: true));

    public Task DeleteAsync(string key, CancellationToken ct)
    {
        var path = PathOf(key);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }
}
