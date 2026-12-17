namespace TeacherCorrector.Api.Grading;

/// <summary>Tells what kind of mistake each wrong word is. It proposes: the teacher decides, and the score does not depend on it.</summary>
public interface IMistakeClassifier
{
    /// <summary>The words given back in the same order, with a category for the mistakes that had none.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<IReadOnlyList<GradedWord>> ClassifyAsync(IReadOnlyList<GradedWord> words, CancellationToken ct);
}
