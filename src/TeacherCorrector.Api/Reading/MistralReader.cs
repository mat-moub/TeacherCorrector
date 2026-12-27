using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The second reader, Mistral OCR. It corrects more mistakes than the main one: it only serves to raise doubts.</summary>
public sealed class MistralReader(MistralOcr ocr) : IPageReader
{
    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct) =>
        [.. (await ocr.ReadBlocksAsync(photo, ct)).SelectMany(block => block.Lines).Select(Words).Where(words => words.Count > 0)];

    /// <summary>The words of a line, without the Markdown marks around them (titles, lists, tables).</summary>
    private static List<SeenWord> Words(string line) =>
        [.. line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(w => w.Trim('#', '*', '|', '$')).Where(w => w.Any(char.IsLetterOrDigit)).Select(w => new SeenWord(w))];
}
