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

    /// <summary>Without a readable note, the photo is shown as it is stored.</summary>
    public static StoredPhoto Read(ReadOnlySpan<byte> photo)
    {
        var turns = 0;
        if (!photo.StartsWith<byte>([0xFF, 0xD8])) return new(turns, false);
        var position = 2;
        while (position + 4 <= photo.Length && photo[position] == 0xFF)
        {
            var marker = photo[position + 1];
            var end = position + 2 + BinaryPrimitives.ReadUInt16BigEndian(photo[(position + 2)..]);
            if (end < position + 4 || end > photo.Length) break;
            var segment = photo[(position + 4)..end];
            if (marker == ExifMarker && segment.StartsWith("Exif\0\0"u8)) turns = ReadTurns(segment[6..]);
            else if (IsSize(marker) && segment.Length >= 5) return new(turns, BinaryPrimitives.ReadUInt16BigEndian(segment[3..]) > BinaryPrimitives.ReadUInt16BigEndian(segment[1..]));
            position = end;
        }

        return new(turns, false);
    }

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
