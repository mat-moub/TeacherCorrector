using System.Text.Json;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Tests;

/// <summary>The photo written in a question, which the server cannot hold in memory.</summary>
public sealed class PhotoJsonContentTests
{
    private const int PieceLength = 48 * 1024;

    /// <summary>Around the end of a piece, and for each padding of base64.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(PieceLength)]
    [InlineData(PieceLength + 1)]
    [InlineData((2 * PieceLength) - 1)]
    public async Task Photo_IsWrittenWhole_WithTheLengthAnnounced(int size)
    {
        var photo = Photo(size);
        using var content = new PhotoJsonContent(new(() => new MemoryStream(photo), "image/jpeg"), address => new { text = "é", image = address });
        var announced = content.Headers.ContentLength;

        var body = await content.ReadAsByteArrayAsync();

        Assert.Equal(announced, body.Length);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("é", json.RootElement.GetProperty("text").GetString());
        Assert.Equal($"data:image/jpeg;base64,{Convert.ToBase64String(photo)}", json.RootElement.GetProperty("image").GetString());
    }

    [Fact]
    public async Task LargePhoto_IsNotHeldInMemory()
    {
        var photo = Photo(5 * 1024 * 1024);
        var start = GC.GetAllocatedBytesForCurrentThread();
        using var content = new PhotoJsonContent(new(() => new MemoryStream(photo), "image/jpeg"), address => new { image = address });
        // Nothing waits here: the whole copy runs on this thread.
        var copy = content.CopyToAsync(Stream.Null);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.True(copy.IsCompleted);
        await copy;
        Assert.InRange(allocated, 0, 1024 * 1024);
    }

    [Fact]
    public void Question_WithoutThePhoto_IsRefused() =>
        Assert.Throws<ArgumentException>(() => new PhotoJsonContent(new(() => new MemoryStream([1]), "image/jpeg"), _ => new { }));

    private static byte[] Photo(int size)
    {
        var photo = new byte[size];
        new Random(1).NextBytes(photo);
        return photo;
    }
}
