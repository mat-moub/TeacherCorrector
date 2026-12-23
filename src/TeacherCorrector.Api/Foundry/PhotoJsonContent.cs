using System.Buffers.Text;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace TeacherCorrector.Api.Foundry;

/// <summary>
/// A JSON question that carries a photo, as the models take it: written in an address, in base64. The photo is encoded
/// while it is sent, because its text would take several times its size in memory.
/// </summary>
public sealed class PhotoJsonContent : HttpContent
{
    /// <summary>A multiple of 3: base64 turns 3 bytes into 4 characters, and only the last piece may be padded.</summary>
    private const int PieceLength = 48 * 1024;

    private readonly PagePhoto photo;
    private readonly ReadOnlyMemory<byte> before;
    private readonly ReadOnlyMemory<byte> after;
    private readonly long length;

    /// <param name="question">Builds the question from the address of the photo, which it must contain once.</param>
    public PhotoJsonContent(PagePhoto photo, Func<string, object> question)
    {
        this.photo = photo;
        // Stands for the photo in the JSON. Drawn at random, so that no text of a copy can be taken for it.
        var mark = Guid.NewGuid().ToString("N");
        var json = JsonSerializer.SerializeToUtf8Bytes(question($"data:{photo.ContentType};base64,{mark}"), JsonSerializerOptions.Web);
        var position = json.AsSpan().IndexOf(Encoding.ASCII.GetBytes(mark));
        if (position < 0) throw new ArgumentException("The question does not contain the photo.", nameof(question));
        before = json.AsMemory(0, position);
        after = json.AsMemory(position + mark.Length);
        using var content = photo.Open();
        length = before.Length + ((content.Length + 2) / 3 * 4) + after.Length;
        Headers.ContentType = new MediaTypeHeaderValue("application/json", "utf-8");
    }

    /// <summary>Always known: Azure answers 400 to a body sent in chunks.</summary>
    protected override bool TryComputeLength(out long length)
    {
        length = this.length;
        return true;
    }

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context) => SerializeToStreamAsync(stream, context, CancellationToken.None);

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context, CancellationToken cancellationToken)
    {
        await stream.WriteAsync(before, cancellationToken);
        await WritePhotoAsync(stream, cancellationToken);
        await stream.WriteAsync(after, cancellationToken);
    }

    private async Task WritePhotoAsync(Stream stream, CancellationToken ct)
    {
        await using var content = photo.Open();
        var piece = new byte[PieceLength];
        var text = new byte[Base64.GetMaxEncodedToUtf8Length(PieceLength)];
        int read;
        while ((read = await content.ReadAtLeastAsync(piece, piece.Length, throwOnEndOfStream: false, ct)) > 0)
        {
            Base64.EncodeToUtf8(piece.AsSpan(0, read), text, out _, out var written);
            await stream.WriteAsync(text.AsMemory(0, written), ct);
        }
    }
}
