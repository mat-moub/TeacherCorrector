namespace TeacherCorrector.Api.Services;

public sealed class StorageOptions
{
    /// <summary>Folder of the photographed pages; relative paths start at the application folder.</summary>
    public string Path { get; set; } = "../private/copies";
    public int MaxPageMegabytes { get; set; } = 15;
    public long MaxPageBytes => MaxPageMegabytes * 1024L * 1024L;
}
