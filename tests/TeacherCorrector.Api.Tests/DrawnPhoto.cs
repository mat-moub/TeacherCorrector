using SkiaSharp;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Tests;

/// <summary>A photo drawn for a test: four rectangles of color, to tell which part of it is seen.</summary>
internal static class DrawnPhoto
{
    public const int Width = 400;
    public const int Height = 800;

    /// <summary>Red and green above, blue and black below.</summary>
    public static byte[] Jpeg()
    {
        using var bitmap = new SKBitmap(Width, Height);
        using (var canvas = new SKCanvas(bitmap))
        {
            Fill(SKColors.Red, 0, 0);
            Fill(SKColors.Lime, Width / 2, 0);
            Fill(SKColors.Blue, 0, Height / 2);
            Fill(SKColors.Black, Width / 2, Height / 2);

            void Fill(SKColor color, int left, int top)
            {
                using var paint = new SKPaint { Color = color };
                canvas.DrawRect(left, top, Width / 2, Height / 2, paint);
            }
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Jpeg, 95);
        return data.ToArray();
    }

    /// <summary>The same pixels with the note that asks a browser to turn them.</summary>
    public static byte[] Jpeg(byte orientation)
    {
        var note = ReaderTests.Jpeg(orientation, (Width, Height)).AsSpan(2, 36);
        var jpeg = Jpeg();
        return [.. jpeg[..2], .. note, .. jpeg[2..]];
    }

    /// <summary>The color of a photo at a place given in fractions of its size, by its name.</summary>
    public static string ColorAt(PagePhoto photo, double x, double y)
    {
        using var content = photo.Open();
        using var bitmap = SKBitmap.Decode(content);
        var pixel = bitmap.GetPixel((int)(x * bitmap.Width), (int)(y * bitmap.Height));
        return (pixel.Red > 128, pixel.Green > 128, pixel.Blue > 128) switch
        {
            (true, false, false) => "red",
            (false, true, false) => "green",
            (false, false, true) => "blue",
            (false, false, false) => "black",
            _ => "paper"
        };
    }
}
