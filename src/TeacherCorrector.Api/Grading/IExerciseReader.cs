using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Grading;

public enum ExerciseLineKind
{
    /// <summary>The number, the title or the instruction of an exercise.</summary>
    Wording,

    /// <summary>The example given by the exercise.</summary>
    Example,
    Question
}

/// <summary>A line of a photographed exercise: a blank worksheet, its answers, or a copy the teacher has marked.</summary>
/// <param name="Label">The number of the exercise and the letter of the question ("2a"). Empty when the page gives none.</param>
/// <param name="Text">The wording, or the calculation of a question without its answer. A blank to fill in is written "…".</param>
/// <param name="Answer">What is written after the calculation or in its blank, right or wrong, steps included. Null when there is none.</param>
/// <param name="Correction">The answer the teacher wrote in the place of a wrong one.</param>
/// <param name="IsMarkedWrong">Whether the teacher marked the answer as wrong.</param>
public sealed record ExerciseLine(ExerciseLineKind Kind, string Label, bool IsStarred, string Text, string? Answer = null, string? Correction = null, bool IsMarkedWrong = false);

/// <summary>Reads the exercises on a photo, exactly as they are written. It never says what the right answer is.</summary>
public interface IExerciseReader
{
    /// <summary>Reads one photo, in the order of the exercises.</summary>
    /// <exception cref="HttpRequestException">The service did not give a usable answer.</exception>
    Task<IReadOnlyList<ExerciseLine>> ReadAsync(PagePhoto photo, CancellationToken ct);
}
