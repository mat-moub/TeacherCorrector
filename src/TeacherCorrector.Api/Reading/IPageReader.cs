namespace TeacherCorrector.Api.Reading;

/// <summary>A photographed page, held in memory because it is sent to several readers.</summary>
public sealed record PagePhoto(byte[] Content, string ContentType)
{
    /// <summary>The photo written in an address, as the models take it.</summary>
    public string DataUrl => $"data:{ContentType};base64,{Convert.ToBase64String(Content)}";
}

/// <summary>
/// Reads the words of a page, line by line from top to bottom, exactly as the pupil wrote them. Throws
/// <see cref="HttpRequestException"/> when the reading fails, and never puts the text of the page in the message.
/// </summary>
public interface IPageReader
{
    Task<IReadOnlyList<IReadOnlyList<string>>> ReadAsync(PagePhoto photo, CancellationToken ct);
}
