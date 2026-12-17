using Microsoft.AspNetCore.Identity;

namespace TeacherCorrector.Api.Data;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Teacher = "Teacher";
}

public sealed class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    /// <summary>An inactive account keeps its classes but can no longer sign in.</summary>
    public bool IsActive { get; set; } = true;
}

public enum SchoolLevel
{
    CP,
    CE1,
    CE2,
    CM1,
    CM2
}

public enum AssignmentKind
{
    Dictation,
    Maths
}

/// <summary>Where a copy stands. Later steps (reading, grading, review) are added with the grading pipeline.</summary>
public enum SubmissionStatus
{
    Received
}

public sealed class Classroom
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public SchoolLevel Level { get; set; }
    public required string TeacherId { get; set; }
    public ApplicationUser? Teacher { get; set; }
    public List<Student> Students { get; } = [];
    public List<Assignment> Assignments { get; } = [];
}

public sealed class Student
{
    public int Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public int ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }
    public List<Submission> Submissions { get; } = [];
}

public sealed class Assignment
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public AssignmentKind Kind { get; set; }
    public DateOnly GivenOn { get; set; }

    /// <summary>The dictated text, or the expected answers of a maths assignment.</summary>
    public string ReferenceText { get; set; } = string.Empty;
    public int MaxScore { get; set; } = 20;
    public int ClassroomId { get; set; }
    public Classroom? Classroom { get; set; }
    public List<Submission> Submissions { get; } = [];
}

/// <summary>The copy one student handed in for one assignment.</summary>
public sealed class Submission
{
    public int Id { get; set; }
    public int AssignmentId { get; set; }
    public Assignment? Assignment { get; set; }
    public int StudentId { get; set; }
    public Student? Student { get; set; }
    public SubmissionStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; }
    public List<SubmissionPage> Pages { get; } = [];
}

public sealed class SubmissionPage
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public Submission? Submission { get; set; }
    public int Number { get; set; }
    public required string StorageKey { get; set; }
    public required string ContentType { get; set; }
}
