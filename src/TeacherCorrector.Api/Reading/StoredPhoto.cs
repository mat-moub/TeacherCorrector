using System.Buffers.Binary;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// How the pixels of a photo are stored. A phone often stores them sideways, with a note (EXIF) that tells browsers how to
/// turn them.
/// </summary>
/// <param name="QuarterTurns">The clockwise quarter turns, from 0 to 3, that a browser makes before it shows the photo.</param>
/// <param name="IsWide">Whether the photo is wider than high before these turns.</param>
public sealed record StoredPhoto(int QuarterTurns, bool IsWide)
{
    private const byte ExifMarker = 0xE1;
    private const int OrientationTag = 0x0112;
    private const int TagLength = 12;

    /// <summary>Reads the start of a photo, without its pixels. Without a readable note, the photo is shown as it is stored.</summary>
    public static async Task<StoredPhoto> ReadAsync(Stream photo, CancellationToken ct)
    {
        var turns = 0;
        if (await ReadBytesAsync(photo, 2, ct) is not [0xFF, 0xD8]) return new(turns, false);
        while (await ReadBytesAsync(photo, 4, ct) is [0xFF, var marker, var high, var low])
        {
            // The length written in a segment counts its own two bytes.
            var length = ((high << 8) | low) - 2;
            if (length < 0) break;
            if (marker != ExifMarker && !IsSize(marker))
            {
                photo.Seek(length, SeekOrigin.Current);
                continue;
            }

            var segment = await ReadBytesAsync(photo, length, ct);
            if (segment.Length < length) break;
            if (marker != ExifMarker) return new(turns, IsWiderThanHigh(segment));
            if (segment.AsSpan().StartsWith("Exif\0\0"u8)) turns = ReadTurns(segment.AsSpan(6));
        }

        return new(turns, false);
    }

    /// <returns>Fewer bytes than asked when the photo ends before.</returns>
    private static async Task<byte[]> ReadBytesAsync(Stream photo, int count, CancellationToken ct)
    {
        var bytes = new byte[count];
        var read = await photo.ReadAtLeastAsync(bytes, count, throwOnEndOfStream: false, ct);
        return read == count ? bytes : bytes[..read];
    }

    private static bool IsWiderThanHigh(ReadOnlySpan<byte> size) =>
        size.Length >= 5 && BinaryPrimitives.ReadUInt16BigEndian(size[3..]) > BinaryPrimitives.ReadUInt16BigEndian(size[1..]);

    /// <summary>The "start of frame" segments. Three other segments have their number in the same range.</summary>
    private static bool IsSize(byte marker) => marker is >= 0xC0 and <= 0xCF and not (0xC4 or 0xC8 or 0xCC);

    private static int ReadTurns(ReadOnlySpan<byte> exif)
    {
        if (exif.Length < 8) return 0;
        var isLittleEndian = exif.StartsWith("II"u8);
        var start = isLittleEndian ? BinaryPrimitives.ReadUInt32LittleEndian(exif[4..]) : BinaryPrimitives.ReadUInt32BigEndian(exif[4..]);
        if (start > exif.Length - 2) return 0;
        var tags = exif[(int)start..];
        var count = Number(tags, isLittleEndian);
        tags = tags[2..];
        for (; count > 0 && tags.Length >= TagLength; count--, tags = tags[TagLength..])
        {
            if (Number(tags, isLittleEndian) == OrientationTag) return Turns(Number(tags[8..], isLittleEndian));
        }

        return 0;
    }

    private static int Number(ReadOnlySpan<byte> bytes, bool isLittleEndian) =>
        isLittleEndian ? BinaryPrimitives.ReadUInt16LittleEndian(bytes) : BinaryPrimitives.ReadUInt16BigEndian(bytes);

    /// <summary>The other values are mirrored photos, which no camera takes.</summary>
    private static int Turns(int orientation) => orientation switch { 6 => 1, 3 => 2, 8 => 3, _ => 0 };
}
