using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

/// <param name="IsHead">They head the school given.</param>
/// <param name="IsConfirmed">False while someone who signed up has not opened the link sent to their address: they cannot sign in yet.</param>
public sealed record TeacherDto(string Id, string FirstName, string LastName, string Email, bool IsActive, bool IsAdministrator, int? SchoolId, bool IsHead,
    bool IsConfirmed, int Classrooms, CreditsDto Credits);

/// <param name="Password">Required for a new account; on an existing one, replaces the password when given.</param>
/// <param name="SchoolId">The school a new account starts in, null for none. A later change is ignored: only the teacher decides who sees their classes.</param>
public sealed record TeacherRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName,
    [Required, EmailAddress, StringLength(256)] string Email, string? Password, bool IsActive = true, int? SchoolId = null);
