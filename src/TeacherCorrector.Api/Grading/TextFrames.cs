using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Frames the blocks of a text: a single frame for each column, so that the teacher has few of them to look at.</summary>
public static class TextFrames
{
    /// <summary>The share of the narrower one that two blocks of a same column have in common, side to side.</summary>
    private const double ColumnShare = 0.5;

    /// <param name="blocks">Every block of the page.</param>
    /// <param name="text">The numbers of those of the text, in the order they are read.</param>
    public static IReadOnlyList<WordPlace> Around(IReadOnlyList<WordPlace> blocks, IReadOnlyList<int> text)
    {
        List<WordPlace> others = [.. blocks.Index().Where(b => !text.Contains(b.Index)).Select(b => b.Item)];
        List<WordPlace> frames = [];
        foreach (var block in text.Select(number => blocks[number]))
        {
            if (frames.Count > 0 && IsSameColumn(frames[^1], block) && !others.Exists(frames[^1].Union(block).Holds)) frames[^1] = frames[^1].Union(block);
            else frames.Add(block);
        }

        return frames;
    }

    private static bool IsSameColumn(WordPlace a, WordPlace b) =>
        Math.Min(a.Left + a.Width, b.Left + b.Width) - Math.Max(a.Left, b.Left) >= ColumnShare * Math.Min(a.Width, b.Width);
}
