namespace TeacherCorrector.Api.Services;

public static class ImageFormat
{
    private const int HeaderLength = 12;

    /// <summary>Reads the type from the first bytes of a seekable stream, then rewinds it.</summary>
    public static async Task<string?> DetectAsync(Stream image, CancellationToken ct)
    {
        var header = new byte[HeaderLength];
        var read = await image.ReadAtLeastAsync(header, header.Length, throwOnEndOfStream: false, ct);
        image.Position = 0;
        return Detect(header.AsSpan(0, read));
    }

    /// <summary>The image type given by the file's first bytes, or null: the declared type cannot be trusted.</summary>
    public static string? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith<byte>([0xFF, 0xD8, 0xFF])) return "image/jpeg";
        if (header.StartsWith<byte>([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return "image/png";
        if (header.Length >= HeaderLength && header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        return null;
    }
}
