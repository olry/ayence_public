namespace Ayence.Learning.Api;

public sealed class Courses(ILibraryGateway library, LearningCache cache)
{
    public async Task<List<Guid>> For(Guid userId, Guid? course, CancellationToken ct)
    {
        var mine = await cache.CoursesAsync(userId, () => FromLibrary(userId, ct));
        if (course is not Guid one) return mine;
        if (mine.Contains(one)) return [one];
        return (await FromLibrary(userId, ct)).Contains(one) ? [one] : [];
    }

    public async Task<bool> IsMember(Guid userId, Guid courseId, CancellationToken ct) => (await For(userId, courseId, ct)).Count > 0;

    private async Task<List<Guid>> FromLibrary(Guid userId, CancellationToken ct) => (await library.CoursesAsync(userId, ct)).Select(c => c.Id).ToList();
}
