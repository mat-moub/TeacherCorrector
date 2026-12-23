using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Where a graded word is on the photos of the copy.</summary>
/// <param name="Place">Null when only the page is known.</param>
public sealed record WordSpot(int PageId, WordPlace? Place);

/// <summary>The words of a page behind a graded word, as the teacher left them, to correct them again.</summary>
/// <param name="Numbers">Which words of the page, as <see cref="ReadingText.Number"/> counts them.</param>
/// <param name="Text">With their punctuation, which is graded apart.</param>
/// <param name="Alternative">What else was read there, when something was.</param>
/// <param name="IsUncertain">The two readers disagreed there, before the teacher settled it.</param>
public sealed record WordReading(IReadOnlyList<int> Numbers, string Text, string? Alternative, bool IsUncertain)
{
    public WordReading Join(WordReading next) => new([.. Numbers, .. next.Numbers], $"{Text} {next.Text}",
        Alternative is null && next.Alternative is null ? null : $"{Alternative ?? Text} {next.Alternative ?? next.Text}", IsUncertain || next.IsUncertain);
}

/// <summary>A word or a punctuation mark of a copy, with the line it was read on.</summary>
/// <param name="Line">Counted through all the pages of the copy.</param>
public sealed record WrittenPart(string Text, WordSpot Spot, int Line, WordReading Reading)
{
    /// <summary>Cuts the pupil's text, as checked by the teacher, into the parts to compare with the dictated text.</summary>
    /// <param name="pages">The number of each page and its lines, in the order of the copy.</param>
    public static IReadOnlyList<WrittenPart> Split(IEnumerable<(int PageId, string Lines)> pages)
    {
        var lines = pages.SelectMany(p => ReadingText.Number(ReadingText.Parse(p.Lines)).Select(line => (p.PageId, Words: line.Where(w => !w.Word.IsSetAside).ToList())))
            .Where(line => line.Words.Count > 0).ToList();
        var parts = new List<WrittenPart>();
        WrittenPart? cutWord = null;
        for (var number = 0; number < lines.Count; number++)
        {
            var (pageId, words) = lines[number];
            for (var i = 0; i < words.Count; i++)
            {
                var word = words[i].Word;
                var part = new WrittenPart(word.Text, new(pageId, word.Place), number, new([words[i].Number], word.Text, word.Alternative, word.WasDoubtful));

                // The end of a word cut at the end of a line: the whole word is shown where it starts.
                var whole = cutWord?.Continue(part) ?? part;
                var isCut = i == words.Count - 1 && number < lines.Count - 1 && DictationText.IsCutAtLineEnd(word.Text);
                cutWord = isCut ? whole : null;
                if (!isCut) parts.AddRange(DictationText.Split(whole.Text).Select(text => whole with { Text = text, Reading = whole.ReadingOf(text) }));
            }
        }

        return parts;
    }

    /// <summary>The spot of the parts that answer one dictated word. Null when nothing was written.</summary>
    public static WordSpot? Join(IReadOnlyList<WrittenPart> parts)
    {
        if (parts.Count == 0) return null;
        var places = parts.Where(p => p.Line == parts[0].Line).Select(p => p.Spot.Place).OfType<WordPlace>().ToList();
        return parts[0].Spot with { Place = places.Count == 0 ? null : places.Aggregate((all, place) => all.Union(place)) };
    }

    /// <summary>What was read for the parts that answer one dictated word, on the page where it starts. Null when nothing was written.</summary>
    public static WordReading? JoinReadings(IReadOnlyList<WrittenPart> parts)
    {
        if (parts.Count == 0) return null;
        return parts.Where(p => p.Spot.PageId == parts[0].Spot.PageId).Select(p => p.Reading).DistinctBy(r => r.Numbers[0])
            .Aggregate((all, reading) => all.Join(reading));
    }

    private WrittenPart Continue(WrittenPart end) => this with
    {
        Text = $"{Text}\n{end.Text}",
        Reading = end.Spot.PageId == Spot.PageId ? Reading.Join(end.Reading) : Reading
    };

    /// <summary>The readers are compared on the letters: the mark that follows a word is not what they disagreed on.</summary>
    private WordReading ReadingOf(string part) =>
        DictationText.IsMark(part) && Text.Any(char.IsLetterOrDigit) ? Reading with { IsUncertain = false } : Reading;
}
