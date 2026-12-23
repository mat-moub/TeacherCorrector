using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

public sealed record LoginRequest([Required] string Email, [Required] string Password, bool Remember);

public sealed record PasswordRequest([Required] string CurrentPassword, [Required] string NewPassword);

/// <param name="IsHead">They head a school, whose teachers' classes they see.</param>
/// <param name="IsDemo">They try the application without an account.</param>
public sealed record SessionDto(string Id, string FirstName, string LastName, string Email, bool IsAdministrator, bool IsHead, bool IsDemo);
