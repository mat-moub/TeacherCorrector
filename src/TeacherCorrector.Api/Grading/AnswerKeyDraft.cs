namespace TeacherCorrector.Api.Grading;

/// <summary>Where the answer of a drafted question comes from.</summary>
public enum AnswerSource
{
    /// <summary>Read on the photo, and worth its calculation.</summary>
    Photo,

    /// <summary>Computed: the photo gave none.</summary>
    Computed,

    /// <summary>Computed in the place of the one on the photo, which was wrong.</summary>
    Replaced,

    /// <summary>Read on the photo, but the calculation cannot be done to check it.</summary>
    Unverified,

    /// <summary>To be written by the teacher.</summary>
    Missing,

    /// <summary>The grading does not know this kind of question.</summary>
    Ungradable
}

public sealed record DraftedQuestion(string Label, AnswerSource Source);

/// <param name="Text">As the teacher would have typed it: <see cref="AnswerKey"/> finds the questions in it.</param>
public sealed record AnswerKeyDraft(string Text, IReadOnlyList<DraftedQuestion> Questions)
{
    /// <summary>
    /// Writes the expected answers of the exercises read on a photo. An answer is only taken from the photo when it is worth its
    /// calculation: a pupil's mistake, or a misread one, never becomes the expected answer without a word.
    /// </summary>
    public static AnswerKeyDraft Write(IReadOnlyList<ExerciseLine> lines)
    {
        var labels = new QuestionLabels(lines.Where(line => line.Kind == ExerciseLineKind.Question).Select(line => line.Label));
        var (text, questions) = (new List<string>(), new List<DraftedQuestion>());

        // Shown by the example, or by an answer, until the next exercise.
        var isDecomposed = false;
        foreach (var line in lines.Select(OnOneLine).Where(line => line.Text.Length > 0))
        {
            if (line.Kind == ExerciseLineKind.Wording) isDecomposed = false;
            else if (ExpectedEquality.Result(line.Answer) is { } result) isDecomposed = AnswerForm.IsDecomposed(MathsExpression.Parse(result));
            if (line.Kind == ExerciseLineKind.Question)
            {
                var label = labels.Take(line.Label);
                var (equality, source) = ExpectedEquality.Find(line, isDecomposed);
                var written = AnswerKey.Write(label, line.IsStarred, equality);
                var isGraded = source == AnswerSource.Missing || AnswerKey.Parse(written).Count > 0;
                text.Add(written);
                questions.Add(new(label, isGraded ? source : AnswerSource.Ungradable));
            }
            else if (WriteAround(line) is var around && AnswerKey.Parse(around).Count == 0)
            {
                text.Add(around);
            }
        }

        return new(string.Join('\n', text), questions);
    }

    private static string WriteAround(ExerciseLine line) =>
        line.Kind == ExerciseLineKind.Wording ? line.Text : $"ex : {line.Text}{(line.Answer is { Length: > 0 } answer ? $" = {answer}" : "")}";

    private static ExerciseLine OnOneLine(ExerciseLine line) =>
        line with { Text = Clean(line.Text) ?? "", Answer = WithoutBlanks(Clean(line.Answer)), Correction = Clean(line.Correction) };

    /// <summary>The dots of a blank worksheet are sometimes read as an answer.</summary>
    private static string? WithoutBlanks(string? answer) => answer is null || answer.Contains('…', StringComparison.Ordinal) || answer.Contains("...", StringComparison.Ordinal) ? null : answer;

    private static string? Clean(string? text) => text is null ? null : string.Join(' ', text.Split(default(char[]), StringSplitOptions.RemoveEmptyEntries));
}
