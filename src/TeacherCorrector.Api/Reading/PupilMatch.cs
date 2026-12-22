using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Reading;

/// <summary>Whose copy it is, from the name read on it.</summary>
/// <param name="Student">The closest pupil. Null when nobody in the class has a name like this one.</param>
/// <param name="IsCertain">A single pupil has exactly this name, but for the accents and capitals.</param>
public sealed record PupilMatch(Student? Student, bool IsCertain)
{
    /// <summary>The cost of <see cref="WordDistance"/> for two names that differ only by accents or capitals.</summary>
    private const double SameNameCost = 0.2;

    /// <summary>Up to about one wrong letter out of three: perhaps the same pupil, misread. "Léo" and "Léa" are this close.</summary>
    private const double CloseNameCost = 0.9;

    public static PupilMatch Find(PupilName name, IEnumerable<Student> students)
    {
        var close = students.Select(s => (Student: s, Cost: Cost(name, s))).Where(s => s.Cost <= CloseNameCost).OrderBy(s => s.Cost).ToList();
        return close.Count == 0 ? new(null, false) : new(close[0].Student, close.Count(s => s.Cost <= SameNameCost) == 1);
    }

    private static double Cost(PupilName name, Student student)
    {
        var (first, last) = (Letters(name.FirstName), Letters(name.LastName));
        var (studentFirst, studentLast) = (Letters(student.FirstName), Letters(student.LastName));

        // Either side may only know the first name.
        if (last.Length == 0 || studentLast.Length == 0) return WordDistance.Cost(first, studentFirst);
        return Math.Min(
            Math.Max(WordDistance.Cost(first, studentFirst), LastNameCost(last, studentLast)),
            Math.Max(WordDistance.Cost(last, studentFirst), LastNameCost(first, studentLast)));
    }

    /// <summary>Pupils who share a first name often add the initial of the last one.</summary>
    private static double LastNameCost(string read, string expected) => WordDistance.Cost(read, read.Length == 1 ? expected[..1] : expected);

    /// <summary>"Jean-Paul" and "Jean Paul" are one name.</summary>
    private static string Letters(string name) => string.Concat(name.Where(char.IsLetter));
}
