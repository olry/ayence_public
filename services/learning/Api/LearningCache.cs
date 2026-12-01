using Ayence.Messaging;

namespace Ayence.Learning.Api;

public sealed class LearningCache(Cache cache, MessagingOptions options)
{
    private string P => options.Stream;
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan MembershipTtl = TimeSpan.FromSeconds(30);

    public Task BumpUserAsync(Guid userId) => cache.BumpAsync($"{P}:v:user:{userId}");
    public Task BumpCourseAsync(Guid courseId) => cache.BumpAsync($"{P}:v:course:{courseId}");

    public async Task<List<Guid>> CoursesAsync(Guid userId, Func<Task<List<Guid>>> fromLibrary)
    {
        var key = $"{P}:learning:courses:{userId}";
        var cached = await cache.GetAsync<List<Guid>>(key);
        if (cached is { Count: > 0 }) return cached;
        var fresh = await fromLibrary();
        if (fresh.Count > 0) await cache.SetAsync(key, fresh, MembershipTtl);
        return fresh;
    }

    public async Task<T> ReadAsync<T>(string name, Guid userId, Guid? course, IReadOnlyList<Guid> courseIds, Func<Task<T>> compute)
    {
        var keys = new List<string>(courseIds.Count + 1) { $"{P}:v:user:{userId}" };
        keys.AddRange(courseIds.Select(c => $"{P}:v:course:{c}"));
        var versions = await cache.VersionsAsync(keys);
        if (versions is null) return await compute();
        var key = $"{P}:learning:{name}:{userId}:{(course?.ToString() ?? "all")}:{string.Join('.', versions)}";
        return await cache.GetOrSetAsync(key, Ttl, compute);
    }
}
