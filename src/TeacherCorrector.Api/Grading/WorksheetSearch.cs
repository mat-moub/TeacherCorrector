using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <param name="IsSure">False when the copy does not tell it: the sheet is then only a proposal.</param>
public sealed record WorksheetChoice(Worksheet Sheet, bool IsSure);

/// <summary>Finds which worksheet of the assignment a pupil had.</summary>
public static class WorksheetSearch
{
    /// <summary>
    /// The one whose calculations are on the copy, those of a worksheet glued there included. Without any, the one that
    /// makes the pupil right the most often, which the teacher has to confirm.
    /// </summary>
    /// <param name="sheets">At least one.</param>
    /// <param name="calculations">Every calculation of the copy, printed or not.</param>
    /// <param name="lines">What the pupil wrote.</param>
    public static WorksheetChoice Find(IReadOnlyList<Worksheet> sheets, IReadOnlyList<MathsExpression> calculations, IReadOnlyList<CopyLine> lines)
    {
        if (sheets is [var only]) return new(only, true);
        var ranked = sheets.Select(sheet => (Sheet: sheet, Copied: sheet.Questions.Count(q => calculations.Any(q.Statement.IsWrittenAs))))
            .OrderByDescending(s => s.Copied).ThenByDescending(s => MathsGrader.Grade(lines, s.Sheet.Questions, false).Questions.Count(q => q.IsRight == true)).ToList();
        return new(ranked[0].Sheet, ranked[0].Copied > ranked[1].Copied);
    }

    /// <summary>What every line of a page starts with, printed or not, when it is a calculation.</summary>
    /// <param name="lines">As they are kept in the database.</param>
    public static IReadOnlyList<MathsExpression> Calculations(string lines) =>
        [.. ReadingText.Parse(lines).Select(line => MathsLabel.Take(string.Join(' ', line.Select(w => w.Text))).Text).SelectMany(MathsChain.Split).Select(chain => chain.Sides[0]).Where(side => !side.IsEmpty)];
}
