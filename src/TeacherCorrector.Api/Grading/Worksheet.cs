using System.Text.RegularExpressions;

namespace TeacherCorrector.Api.Grading;

/// <summary>What a part of the class had to do. An assignment has several of them when the pupils do not all have the same level.</summary>
/// <param name="Name">What follows "Fiche" in the text of the teacher. Null for the only worksheet of an assignment.</param>
public sealed partial record Worksheet(string? Name, IReadOnlyList<ExpectedAnswer> Questions)
{
    /// <summary>
    /// The worksheets typed by the teacher, each under its own line "Fiche B". Those without any question are left out, and
    /// the same name twice is a single worksheet on two photos.
    /// </summary>
    public static IReadOnlyList<Worksheet> Parse(string text)
    {
        List<(string? Name, List<string> Lines)> parts = [(null, [])];
        foreach (var line in text.Split('\n'))
        {
            if (Heading().Match(line) is { Success: true } heading) parts.Add((heading.Groups["name"].Value.ToUpperInvariant(), []));
            else parts[^1].Lines.Add(line);
        }

        List<Worksheet> sheets = [.. parts.GroupBy(p => p.Name, p => p.Lines).Select(p => new Worksheet(p.Key, AnswerKey.Parse(string.Join('\n', p.SelectMany(lines => lines)))))
            .Where(sheet => sheet.Questions.Count > 0)];
        if (sheets is [var only]) return [only with { Name = null }];

        // Typed above the first heading: the teacher only named the other ones.
        return [.. sheets.Select(sheet => sheet.Name is null ? sheet with { Name = FreeName(sheets) } : sheet)];
    }

    private static string FreeName(List<Worksheet> sheets) =>
        Enumerable.Range('A', 26).Select(letter => ((char)letter).ToString()).FirstOrDefault(name => !sheets.Exists(sheet => sheet.Name == name), "?");

    // A single word: "Fiche B" or "Fiche verte", but not "Fiche de calcul". `answerSheets.ts` writes these lines.
    [GeneratedRegex(@"^\s*fiche\s+(?<name>[\p{L}\d]{1,20})\s*[:.]?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Heading();
}
