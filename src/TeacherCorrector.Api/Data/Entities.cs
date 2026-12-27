using Microsoft.AspNetCore.Identity;

namespace TeacherCorrector.Api.Data;

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string Teacher = "Teacher";

    /// <summary>The temporary account of someone trying without one. It only reaches the routes open to the demo.</summary>
    public const string Demo = "Demo";
}

public sealed class ApplicationUser : IdentityUser
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    /// <summary>An inactive account keeps its classes but can no longer sign in.</summary>
    public bool IsActive { get; set; } = true;

    /// <summary>Null for a teacher who works on their own: nobody else sees their classes.</summary>
    public int? SchoolId { get; set; }
    public School? School { get; set; }

    /// <summary>When this teacher signed up on their own. Null for an account created by an administrator.</summary>
    public DateTime? SignedUpUtc { get; set; }

    /// <summary>The guides this teacher no longer wants to see.</summary>
    public Guide HiddenGuides { get; set; }
}

/// <summary>The guided discovery of a feature. A new one takes the next power of two: they are kept together in one number.</summary>
[Flags]
public enum Guide
{
    None = 0,
    Dictation = 1,
    Classroom = 2
}

/// <summary>Teachers who share their classes with the person heading their school.</summary>
public sealed class School
{
    public int Id { get; set; }
    public required string Name { get; set; }

    /// <summary>What a teacher types to join. The head can renew it, which detaches nobody.</summary>
    public required string JoinCode { get; set; }

    /// <summary>Always one of its teachers, and the head of no other school.</summary>
    public required string HeadId { get; set; }
    public ApplicationUser? Head { get; set; }
    public List<ApplicationUser> Teachers { get; } = [];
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

/// <summary>Where the reading of a page stands. A page waiting or being read is pending, one given up or cancelled by the teacher is failed, a checked one was approved by the teacher.</summary>
public enum ReadingStatus
{
    Pending,
    Done,
    Failed,
    Checked
}

/// <summary>What the AI calls made for a teacher cost, in millionths of a euro. It holds nothing about the copies.</summary>
public sealed class AiCharge
{
    public long Id { get; set; }

    /// <summary>Null once the account is deleted: what it spent still counts in the common budget.</summary>
    public string? TeacherId { get; set; }

    /// <summary>The Monday of the week it counts in.</summary>
    public DateOnly WeekStart { get; set; }

    /// <summary>Spent by a teacher without a school, from the budget they share.</summary>
    public bool IsFromCommonBudget { get; set; }

    /// <summary>Spent by a trial without an account, from the budget that the trials share.</summary>
    public bool IsFromDemoBudget { get; set; }
    public long MicroEuros { get; set; }
    public DateTime CreatedUtc { get; set; }
}

/// <summary>Credits that an administrator added to one week of an account.</summary>
public sealed class CreditGrant
{
    public int Id { get; set; }
    public required string TeacherId { get; set; }
    public DateOnly WeekStart { get; set; }
    public int Credits { get; set; }
    public DateTime CreatedUtc { get; set; }
}

/// <summary>A trial without an account. It outlives its temporary account, to tell when the same visitor can try again.</summary>
public sealed class DemoTrial
{
    public int Id { get; set; }

    /// <summary>The temporary account. Null once the visitor has erased it.</summary>
    public string? UserId { get; set; }

    /// <summary>The network it was started from, forgotten with the trial.</summary>
    public required string Address { get; set; }

    /// <summary>The random number kept by the browser it was started from.</summary>
    public Guid DeviceId { get; set; }
    public DateTime StartedUtc { get; set; }

    /// <summary>When everything in it is erased.</summary>
    public DateTime EndsUtc { get; set; }

    /// <summary>The photos it holds: those deleted no longer count.</summary>
    public int PhotosSent { get; set; }
}

public sealed class Classroom
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public SchoolLevel Level { get; set; }
    public required string TeacherId { get; set; }
    public ApplicationUser? Teacher { get; set; }

    /// <summary>The class of invented pupils given to practice. Only its teacher sees it, and it counts in no result.</summary>
    public bool IsExample { get; set; }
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

    /// <summary>In maths, the questions marked with a star do not count in the score.</summary>
    public bool AreStarsOptional { get; set; }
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

    /// <summary>Null until the pupil is recognized by the name on the copy, or chosen by the teacher.</summary>
    public int? StudentId { get; set; }
    public Student? Student { get; set; }

    /// <summary>With the last name, what was read on a copy that could not be given to a pupil for sure. It helps the teacher choose.</summary>
    public string? ReadFirstName { get; set; }
    public string? ReadLastName { get; set; }
    public SubmissionStatus Status { get; set; }
    public DateTime CreatedUtc { get; set; }
    public List<SubmissionPage> Pages { get; } = [];
    public CopyGrading? Grading { get; set; }
}

/// <summary>The grading proposed for a copy, as the teacher left it. Removed when the text it compares changes, unless the change is made in it.</summary>
public sealed class CopyGrading
{
    public int SubmissionId { get; set; }
    public Submission? Submission { get; set; }

    /// <summary>The words of a dictation next to the dictated ones, or the answers of a maths copy next to the expected ones, as JSON.</summary>
    public required string Details { get; set; }

    /// <summary>The number of words asked of the pupil, or of questions that count.</summary>
    public int Length { get; set; }
    public bool HasCareBonus { get; set; }

    /// <summary>The words, or the questions, earned out of <see cref="Length"/>, kept to list the scores without reading the copies.</summary>
    public int Points { get; set; }

    /// <summary>The teacher made this score final. It no longer changes unless they reopen it.</summary>
    public bool IsApproved { get; set; }
}

public sealed class SubmissionPage
{
    public int Id { get; set; }
    public int SubmissionId { get; set; }
    public Submission? Submission { get; set; }
    public int Number { get; set; }
    public required string StorageKey { get; set; }
    public required string ContentType { get; set; }
    public ReadingStatus ReadingStatus { get; set; }
    public int ReadingAttempts { get; set; }

    /// <summary>Not to be read before this moment: another attempt is running or has just failed. Null to read at once.</summary>
    public DateTime? ReadAfterUtc { get; set; }
    public PageReading? Reading { get; set; }
}

/// <summary>What was read on a page, then corrected by the teacher. Apart from the page, so that listing the copies does not load their text.</summary>
public sealed class PageReading
{
    public int PageId { get; set; }

    /// <summary>The lines of words and their doubts, as JSON.</summary>
    public required string Lines { get; set; }

    /// <summary>The lines as they were read, to undo the corrections. Null for the pages read before this was kept.</summary>
    public string? OriginalLines { get; set; }

    /// <summary>The zones of a page of maths, as the teacher left them, as JSON. Null for a dictation, and for the pages read before they were kept.</summary>
    public string? Zones { get; set; }

    /// <summary>The zones as they were found, to go back to them.</summary>
    public string? FoundZones { get; set; }
}
