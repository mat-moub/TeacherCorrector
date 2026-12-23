using System.ComponentModel.DataAnnotations;

namespace TeacherCorrector.Api.Contracts;

/// <summary>What the pages shown before signing in can offer.</summary>
/// <param name="Contact">Who answers questions about personal data, null until it is set up.</param>
/// <param name="CanTryDemo">Whether a dictation can be graded without an account.</param>
public sealed record AccountOptionsDto(bool CanSignUp, bool CanResetPassword, string? Contact, bool CanTryDemo);

public sealed record SignUpRequest([Required, StringLength(100)] string FirstName, [Required, StringLength(100)] string LastName,
    [Required, EmailAddress, StringLength(256)] string Email, [Required, StringLength(200)] string Password);

public sealed record PasswordResetRequest([Required, StringLength(256)] string Email);

/// <summary>What the link of a message carries, with the password typed on the page it opens.</summary>
public sealed record AccountLinkRequest([Required] string UserId, [Required] string Token, [Required, StringLength(200)] string Password);

public sealed record AccountDeletionRequest([Required] string Password);
