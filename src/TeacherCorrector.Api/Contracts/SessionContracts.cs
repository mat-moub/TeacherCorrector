using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

public sealed record LoginRequest([Required] string Email, [Required] string Password, bool Remember);

public sealed record PasswordRequest([Required] string CurrentPassword, [Required] string NewPassword);

public sealed record SessionDto(string Id, string FirstName, string LastName, string Email, bool IsAdministrator);
