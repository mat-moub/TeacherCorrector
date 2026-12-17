using Microsoft.AspNetCore.Identity;

namespace TeacherCorrector.Api.Auth;

/// <summary>The account errors a person can meet, in the language of the interface.</summary>
public sealed class FrenchIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Un compte utilise déjà cette adresse e-mail.");

    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Un compte utilise déjà cette adresse e-mail.");

    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Cette adresse e-mail n'est pas valide.");

    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "Cette adresse e-mail n'est pas valide.");

    public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Le mot de passe actuel est incorrect.");

    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Le mot de passe doit contenir au moins {length} caractères.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
