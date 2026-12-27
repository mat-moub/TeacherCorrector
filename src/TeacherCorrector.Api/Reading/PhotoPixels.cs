using SkiaSharp;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>
/// The pixels of a photo, to draw parts of it. They take up to 64 MB outside the memory of the runtime, so a single photo is
/// open at a time: close it soon, never wait for an answer with it, and never open another one before.
/// </summary>
public sealed class PhotoPixels : IDisposable
{
    private const int MaxPixels = 16_000_000;

    /// <summary>A JPEG can be decoded to any number of eighths of its size.</summary>
    private const int JpegSizes = 8;
    private const int Quality = 90;

    /// <summary>The color of the paper, over what a reader must not see.</summary>
    private static readonly SKColor Hidden = new(0xD8, 0xDC, 0xD8);

    private static readonly SemaphoreSlim Room = new(1);

    private readonly SKBitmap stored;
    private readonly int quarterTurns;

    private PhotoPixels(SKBitmap stored, int quarterTurns)
    {
        this.stored = stored;
        this.quarterTurns = quarterTurns;
    }

    private bool IsSideways => quarterTurns % 2 == 1;

    /// <summary>The size of the photo as a browser shows it.</summary>
    private SKSize Size => IsSideways ? new(stored.Height, stored.Width) : new(stored.Width, stored.Height);

    /// <summary>Null when the photo cannot be decoded, or is too large for the memory of the server.</summary>
    public static async Task<PhotoPixels?> OpenAsync(PagePhoto photo, CancellationToken ct)
    {
        await Room.WaitAsync(ct);
        PhotoPixels? pixels = null;
        try
        {
            pixels = await DecodeAsync(photo, ct);
            return pixels;
        }
        finally
        {
            if (pixels is null) Room.Release();
        }
    }

    /// <summary>Draws a part of the photo, upright, as a photo of its own.</summary>
    /// <param name="part">What to draw.</param>
    /// <param name="hidden">What must not be seen in it.</param>
    /// <param name="shown">What is seen even where something hidden covers it.</param>
    /// <param name="longestSide">In pixels: a small part is enlarged to it.</param>
    public PagePhoto Draw(WordPlace part, IEnumerable<WordPlace> hidden, IEnumerable<WordPlace> shown, int longestSide)
    {
        var area = ToPixels(part);
        var scale = longestSide / Math.Max(area.Width, area.Height);
        using var drawn = new SKBitmap(new SKImageInfo(Pixels(area.Width * scale), Pixels(area.Height * scale), SKColorType.Rgba8888, SKAlphaType.Opaque));
        using (var canvas = new SKCanvas(drawn))
        using (var image = SKImage.FromPixels(stored.PeekPixels()))
        using (var paper = new SKPaint { Color = Hidden })
        {
            canvas.Scale(scale);
            canvas.Translate(-area.Left, -area.Top);
            // Shrunk without its mipmaps, a photo would lose the thin strokes of the pen.
            var sampling = scale < 1 ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear) : new SKSamplingOptions(SKCubicResampler.Mitchell);
            DrawPhoto(canvas, image, sampling);
            foreach (var place in hidden) canvas.DrawRect(ToPixels(place), paper);
            foreach (var place in shown)
            {
                canvas.Save();
                canvas.ClipRect(ToPixels(place));
                DrawPhoto(canvas, image, sampling);
                canvas.Restore();
            }
        }

        using var encoded = drawn.Encode(SKEncodedImageFormat.Jpeg, Quality);
        var bytes = encoded.ToArray();
        return new(() => new MemoryStream(bytes, writable: false), "image/jpeg");
    }

    /// <summary>The longest side to draw the whole photo with: its own, up to a limit.</summary>
    public int LongestSide(int limit) => Math.Min(limit, Math.Max(stored.Width, stored.Height));

    public void Dispose()
    {
        stored.Dispose();
        Room.Release();
    }

    private static async Task<PhotoPixels?> DecodeAsync(PagePhoto photo, CancellationToken ct)
    {
        await using var content = photo.Open();
        var turns = (await StoredPhoto.ReadAsync(content, ct)).QuarterTurns;
        content.Position = 0;
        using var codec = SKCodec.Create(content);
        return codec is not null && Decode(codec) is { } bitmap ? new(bitmap, turns) : null;
    }

    private static int Pixels(float length) => Math.Max(1, (int)Math.Round(length));

    /// <summary>A large JPEG is decoded smaller at once: it is never whole in memory. The other formats only have their full size.</summary>
    private static SKBitmap? Decode(SKCodec codec)
    {
        var size = Enumerable.Range(1, JpegSizes).Reverse().Select(eighths => codec.GetScaledDimensions((float)eighths / JpegSizes)).FirstOrDefault(s => (long)s.Width * s.Height <= MaxPixels);
        if (size.IsEmpty) return null;
        var bitmap = new SKBitmap(new SKImageInfo(size.Width, size.Height, SKColorType.Rgba8888, SKAlphaType.Opaque));
        if (codec.GetPixels(bitmap.Info, bitmap.GetPixels()) == SKCodecResult.Success) return bitmap;
        bitmap.Dispose();
        return null;
    }

    private void DrawPhoto(SKCanvas canvas, SKImage image, SKSamplingOptions sampling)
    {
        canvas.Save();
        canvas.Translate(quarterTurns is 1 or 2 ? Size.Width : 0, quarterTurns is 2 or 3 ? Size.Height : 0);
        canvas.RotateDegrees(quarterTurns * 90);
        canvas.DrawImage(image, 0, 0, sampling);
        canvas.Restore();
    }

    private SKRect ToPixels(WordPlace place) => SKRect.Create(
        (float)(place.Left * Size.Width), (float)(place.Top * Size.Height), (float)(place.Width * Size.Width), (float)(place.Height * Size.Height));
}
