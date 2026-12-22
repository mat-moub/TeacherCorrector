using Microsoft.Extensions.Options;

namespace TeacherCorrector.Api.Services;

/// <summary>What a photo must be before the application does anything with it.</summary>
public sealed class PhotoCheck(IOptions<StorageOptions> options)
{
    /// <returns>The type of the photo, read from its content.</returns>
    public async Task<string> CheckAsync(Stream photo, CancellationToken ct)
    {
        if (photo.Length == 0) throw SchoolException.Invalid("Cette photo est vide.");
        if (photo.Length > options.Value.MaxPageBytes)
            throw SchoolException.Invalid($"Cette photo dépasse {options.Value.MaxPageMegabytes} Mo.");
        return await ImageFormat.DetectAsync(photo, ct)
            ?? throw SchoolException.Invalid("Ce fichier n'est pas une photo JPEG, PNG ou WebP.");
    }
}
