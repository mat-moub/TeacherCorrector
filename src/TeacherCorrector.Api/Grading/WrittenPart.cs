using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Where a graded word is on the photos of the copy.</summary>
/// <param name="Place">Null when only the page is known.</param>
public sealed record WordSpot(int PageId, WordPlace? Place);

/// <summary>A word or a punctuation mark of a copy, with the line it was read on.</summary>
/// <param name="Line">Counted through all the pages of the copy.</param>
public sealed record WrittenPart(string Text, WordSpot Spot, int Line)
{
    /// <summary>Cuts the pupil's text, as checked by the teacher, into the parts to compare with the dictated text.</summary>
    /// <param name="pages">The number of each page and its lines, in the order of the copy.</param>
    public static IReadOnlyList<WrittenPart> Split(IEnumerable<(int PageId, string Lines)> pages)
    {
        var lines = pages.SelectMany(p => ReadingText.Parse(p.Lines).Select(line => (p.PageId, Words: line.Where(w => !w.IsSetAside).ToList())))
            .Where(line => line.Words.Count > 0).ToList();
        var parts = new List<WrittenPart>();
        WrittenPart? cutWord = null;
        for (var number = 0; number < lines.Count; number++)
        {
            var (pageId, words) = lines[number];
            foreach (var word in words)
            {
                // The end of a word cut at the end of a line: the whole word is shown where it starts.
                var whole = cutWord is null
                    ? new WrittenPart(word.Text, new(pageId, word.Place), number)
                    : cutWord with { Text = $"{cutWord.Text}\n{word.Text}" };
                var isCut = ReferenceEquals(word, words[^1]) && number < lines.Count - 1 && DictationText.IsCutAtLineEnd(word.Text);
                cutWord = isCut ? whole : null;
                if (!isCut) parts.AddRange(DictationText.Split(whole.Text).Select(text => whole with { Text = text }));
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
}
