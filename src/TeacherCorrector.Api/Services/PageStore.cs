using Microsoft.Extensions.Options;

namespace TeacherCorrector.Api.Services;

public sealed class StorageOptions
{
    /// <summary>Folder of the photographed pages; relative paths start at the application folder.</summary>
    public string Path { get; set; } = "App_Data/copies";
    public int MaxPageMegabytes { get; set; } = 15;
    public long MaxPageBytes => MaxPageMegabytes * 1024L * 1024L;
}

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

public static class ImageFormat
{
    /// <summary>The image type given by the file's first bytes, or null: the declared type cannot be trusted.</summary>
    public static string? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith<byte>([0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (header.Length >= 12 && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
