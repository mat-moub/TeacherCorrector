using System.Globalization;
using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>Gives each question a label of its own: with the same one, the second question would never be graded.</summary>
/// <param name="read">The labels read on the page, which are not given to another question.</param>
public sealed class QuestionLabels(IEnumerable<string> read)
{
    private readonly HashSet<string> known = [.. read.Select(MathsLabel.Normalize)];
    private readonly HashSet<string> taken = [];

    /// <summary>The label itself, or the first free number when it is missing, unknown or already taken.</summary>
    public string Take(string label)
    {
        var normal = MathsLabel.Normalize(label);
        if (!AnswerKey.IsLabel(normal) || !taken.Add(normal))
        {
            var number = 1;
            while (known.Contains(Text(number))) number++;
            normal = Text(number);
            known.Add(normal);
        }

        return normal;
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);
}
