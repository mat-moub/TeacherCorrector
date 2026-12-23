namespace TeacherCorrector.Api.Grading;

/// <summary>The teachers' scale: each counted mistake takes one word away from the length asked of the pupil.</summary>
public static class DictationScore
{
    /// <summary>A copy handed in with care earns one word back.</summary>
    private const int CareBonus = 1;

    /// <summary>Which words belong to the length asked of the pupil. Mistakes after it are only reported.</summary>
    public static IReadOnlyList<bool> WithinLength(IReadOnlyList<GradedWord> words, int length)
    {
        var position = 0;
        var within = new List<bool>();
        foreach (var word in words)
        {
            if (word.Expected is not null) position += DictationText.CountWords(word.Expected);
            within.Add(position <= length);
        }

        return within;
    }

    public static int CountedMistakes(IReadOnlyList<GradedWord> words, int length) => Counted(words, length).Count();

    /// <summary>The mistakes that lower the score.</summary>
    public static IEnumerable<Mistake> Counted(IReadOnlyList<GradedWord> words, int length) =>
        words.Zip(WithinLength(words, length)).Where(w => w.Second).Select(w => w.First.Mistake).OfType<Mistake>().Where(m => m.IsCounted);

    /// <summary>The words earned, out of the length asked.</summary>
    public static int Points(int length, int mistakes, bool hasCareBonus) =>
        Math.Clamp(length - mistakes + (hasCareBonus ? CareBonus : 0), 0, length);

    public static decimal Score(int points, int length, int maxScore) => Math.Round((decimal)points * maxScore / length, 1, MidpointRounding.AwayFromZero);

    public static int Percent(int points, int length) => (int)Math.Round(100m * points / length, MidpointRounding.AwayFromZero);
}
