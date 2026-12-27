using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The second reader of maths, Mistral OCR: it corrects little, but takes a 1 for a 7. It only serves to raise doubts.</summary>
public sealed class MathsOcrReader(MistralOcr ocr) : IPageReader
{
    public async Task<IReadOnlyList<IReadOnlyList<SeenWord>>> ReadAsync(PagePhoto photo, CancellationToken ct) =>
        [.. (await ocr.ReadLinesAsync(photo, ct)).Select(line => MathsText.Split(line).Select(part => new SeenWord(part)).ToList()).Where(parts => parts.Count > 0)];
}
