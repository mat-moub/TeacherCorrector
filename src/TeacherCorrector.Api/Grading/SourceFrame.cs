using TeacherCorrector.Api.Reading;

namespace TeacherCorrector.Api.Grading;

/// <summary>What a frame holds on the photo of a dictated text or of an answer key.</summary>
public enum SourceFrameKind
{
    /// <summary>A part of the dictated text.</summary>
    Text,

    /// <summary>The questions, without any answer.</summary>
    Questions,

    /// <summary>The questions and their answers, on the same sheet.</summary>
    AnsweredQuestions,

    /// <summary>The answers written outside of the sheet.</summary>
    Answers
}

/// <summary>A part of a photo to read, proposed to the teacher.</summary>
/// <param name="Place">On the photo as a browser shows it.</param>
public sealed record SourceFrame(SourceFrameKind Kind, WordPlace Place);
