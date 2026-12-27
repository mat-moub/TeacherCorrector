using TeacherCorrector.Api.Foundry;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Mistral OCR, whose habit of correcting mistakes spoils a copy, but helps here.</summary>
public sealed class MistralTextReader(MistralOcr ocr) : ITextReader
{
    /// <summary>How Markdown shows a picture that has no text.</summary>
    private const string Picture = "![";

    /// <summary>How Markdown starts the line of a list: a paragraph with a hanging letter is taken for one.</summary>
    private const string ListMark = "-";

    public async Task<string> ReadAsync(PagePhoto photo, CancellationToken ct) =>
        string.Join('\n', (await ocr.ReadBlocksAsync(photo, ct)).SelectMany(block => block.Lines).Where(line => !line.StartsWith(Picture, StringComparison.Ordinal)).Select(Plain).Where(line => line.Any(char.IsLetterOrDigit)));

    /// <summary>
    /// The line without its Markdown marks. The marks of punctuation stay, even alone: in French, a space comes before "?",
    /// and a pupil who writes it must not be told that it is one too many.
    /// </summary>
    private static string Plain(string line) =>
        string.Join(' ', line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(word => word.Trim('#', '*', '|', '$')).Where(word => word.Length > 0).SkipWhile(word => word == ListMark));
}
