namespace TeacherCorrector.Api.Grading;

/// <summary>Finds the text that was dictated from the copies of several pupils. It proposes: the teacher reads it over.</summary>
public interface ITextDeducer
{
    /// <summary>The dictated text, without mistakes.</summary>
    /// <param name="copies">What each pupil wrote, without their name.</param>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<string> DeduceAsync(IReadOnlyList<string> copies, CancellationToken ct);
}
