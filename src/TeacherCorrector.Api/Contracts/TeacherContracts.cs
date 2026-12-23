using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

public sealed record TeacherDto(string Id, string FirstName, string LastName, string Email, bool IsActive, bool IsAdministrator, int Classrooms,
    CreditsDto Credits);

/// <param name="Password">Required for a new account; on an existing one, replaces the password when given.</param>
public sealed record TeacherRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName,
    [Required, EmailAddress, StringLength(256)] string Email, string? Password, bool IsActive = true);
