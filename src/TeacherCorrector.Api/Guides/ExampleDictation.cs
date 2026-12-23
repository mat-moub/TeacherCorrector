using TeacherCorrector.Api.Grading;

namespace TeacherCorrector.Api.Guides;

/// <summary>
/// A dictation of invented pupils, to try the application without a real copy nor a credit: the photos were drawn, and what
/// a reading of them gives is known in advance, like the kinds of their mistakes.
/// </summary>
public static class ExampleDictation
{
    public const string ClassroomName = "Classe d’exemple";
    public const string Title = "Dictée d’exemple";
    public const string Text = "Le petit chat dort sur les coussins bleus. Il rêve d’une souris qui danse dans la cuisine. "
        + "Quand la nuit tombe, il ouvre un œil et s’étire longuement.";

    public static readonly IReadOnlyList<ExampleCopy> Copies = [new("Zoé", "Bernard", "zoe"), new("Lina", "Colin", "lina"), new("Adam", "Petit", "adam")];

    /// <summary>The kind of each mistake, by the word written.</summary>
    private static readonly Dictionary<string, MistakeCategory> Kinds = new()
    {
        ["cha"] = MistakeCategory.Spelling,
        ["coussin"] = MistakeCategory.Agreement,
        ["est"] = MistakeCategory.Homophone,
        ["dance"] = MistakeCategory.Spelling,
        ["tombes"] = MistakeCategory.Conjugation,
        ["peti"] = MistakeCategory.Spelling,
        ["dor"] = MistakeCategory.Conjugation,
        ["cousins"] = MistakeCategory.Spelling,
        ["bleu"] = MistakeCategory.Agreement,
        ["dune"] = MistakeCategory.Homophone,
        ["ki"] = MistakeCategory.Spelling,
        ["nui"] = MistakeCategory.Spelling,
        ["euil"] = MistakeCategory.Spelling,
        ["sétire"] = MistakeCategory.Homophone
    };

    /// <summary>Completes the kinds still unknown. A word the teacher typed themselves has none: they choose it.</summary>
    public static IReadOnlyList<GradedWord> Classify(IReadOnlyList<GradedWord> words) =>
        [.. words.Select(w => w is { Written: not null, Mistake: { Category: null } mistake } && Kinds.TryGetValue(w.Written, out var kind) ? w with { Mistake = mistake with { Category = kind } } : w)];
}

/// <param name="File">Name of the photo and of its reading among the resources of the application.</param>
public sealed record ExampleCopy(string FirstName, string LastName, string File)
{
    public const string PhotoType = "image/jpeg";

    public Stream OpenPhoto() => Open("jpg");

    /// <summary>The lines read, as they are kept in the database.</summary>
    public string ReadLines()
    {
        using var reader = new StreamReader(Open("json"));
        return reader.ReadToEnd();
    }

    private Stream Open(string extension) => typeof(ExampleCopy).Assembly.GetManifestResourceStream(typeof(ExampleCopy), $"Example.{File}.{extension}")
        ?? throw new InvalidOperationException($"The example copy {File}.{extension} is missing from the application.");
}
