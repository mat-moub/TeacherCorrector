using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

/// <summary>A school as the administrator manages it.</summary>
public sealed record SchoolDto(int Id, string Name, string HeadId);

public sealed record SchoolRequest([Required, StringLength(100)] string Name, [Required] string HeadId);

/// <summary>The school of the person asking.</summary>
/// <param name="Code">What teachers type to join it. Only its head knows it: null for the others.</param>
public sealed record MySchoolDto(string Name, string HeadName, bool IsHead, string? Code);

/// <summary>What a teacher reads before joining a school.</summary>
public sealed record SchoolPreviewDto(string Name, string HeadName);

public sealed record SchoolCodeRequest([Required, StringLength(50)] string Code);

/// <summary>A teacher as the head of their school sees them.</summary>
public sealed record SchoolTeacherDto(string Id, string FirstName, string LastName, bool IsActive, int Classrooms);
