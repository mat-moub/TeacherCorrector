namespace TeacherCorrector.Api.Reading;

/// <summary>A part of a page as Mistral OCR cuts it: most often a line, sometimes the whole page.</summary>
/// <param name="Lines">In Markdown, with the calculations in LaTeX.</param>
public sealed record OcrBlock(IReadOnlyList<string> Lines, WordPlace Place);
