using Microsoft.Extensions.Options;

namespace TeacherCorrector.Api.Services;

/// <summary>Keeps the photographed pages. They are pupils' data: never served without an access check.</summary>
public interface IPageStore
{
    Task<string> SaveAsync(Stream content, CancellationToken ct);

    Stream OpenRead(string key);

    void Delete(string key);
}

public sealed class DiskPageStore : IPageStore
{
    private readonly string root;

    public DiskPageStore(IOptions<StorageOptions> options, IHostEnvironment environment)
    {
        root = Path.GetFullPath(options.Value.Path, environment.ContentRootPath);
        Directory.CreateDirectory(root);
    }

    public async Task<string> SaveAsync(Stream content, CancellationToken ct)
    {
        // The name is ours, never the uploaded one: it cannot hold a path or a pupil's name.
        var key = Guid.NewGuid().ToString("N");
        try
        {
            await using var file = new FileStream(FilePath(key), FileMode.CreateNew, FileAccess.Write);
            await content.CopyToAsync(file, ct);
        }
        catch
        {
            Delete(key);
            throw;
        }

        return key;
    }

    public Stream OpenRead(string key) => new FileStream(FilePath(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);

    public void Delete(string key) => File.Delete(FilePath(key));

    private string FilePath(string key) => Path.Combine(root, key);
}
