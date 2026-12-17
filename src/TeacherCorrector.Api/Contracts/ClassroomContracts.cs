using System.ComponentModel.DataAnnotations;
using TeacherCorrector.Api.Data;

namespace TeacherCorrector.Api.Contracts;

public sealed record ClassroomDto(int Id, string Name, SchoolLevel Level, string TeacherId, string TeacherName, int Students, int Assignments);

/// <param name="TeacherId">Only an administrator chooses it; a teacher's classes are their own.</param>
public sealed record ClassroomRequest([Required, StringLength(100)] string Name, SchoolLevel Level, string? TeacherId);

public sealed record StudentDto(int Id, string FirstName, string LastName, int ClassroomId, string ClassroomName);

public sealed record StudentRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName);
