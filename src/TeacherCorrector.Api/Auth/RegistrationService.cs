using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Auth;

/// <summary>
/// Teachers create their account themselves, then confirm their address. The answer never tells whether an address
/// already has an account: only a message sent to it does.
/// </summary>
public sealed class RegistrationService(AppDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AccountMails mails,
    MailboxProtection mailboxes, IOptions<RegistrationOptions> options, IOptions<MailOptions> mail, TimeProvider clock)
{
    /// <summary>An address that nobody confirms is forgotten after this delay.</summary>
    private static readonly TimeSpan UnconfirmedKeptFor = TimeSpan.FromDays(7);

    public bool IsOpen => options.Value.IsOpen && mail.Value.IsConfigured;

    public async Task SignUpAsync(SignUpRequest request, CancellationToken ct)
    {
        if (!IsOpen) throw new SchoolException(StatusCodes.Status403Forbidden, "Les inscriptions ne sont pas ouvertes. Adressez-vous à l'administrateur.");
        await ForgetUnconfirmedAsync(ct);
        var typed = new ApplicationUser { SignedUpUtc = clock.GetUtcNow().UtcDateTime };
        Fill(typed, request);
        foreach (var validator in users.PasswordValidators) Check(await validator.ValidateAsync(users, typed, request.Password));
        CheckMailbox(typed.Email!);

        var known = await users.FindByEmailAsync(typed.Email!);
        if (known is { EmailConfirmed: true })
        {
            // As long as creating an account, for the duration not to tell the difference either.
            users.PasswordHasher.HashPassword(known, request.Password);
            await mails.SendAlreadyRegisteredAsync(known.Email!, ct);
            return;
        }

        var user = known is null ? await CreateAsync(typed, request.Password, ct) : await ReplaceAsync(known, request);
        await mails.SendConfirmationAsync(user, ct);
    }

    /// <summary>
    /// Opens the account and signs its owner in. The link proves they own the address, and the password that they are the
    /// one who signed up: otherwise, someone could open an account in their name, with a password they do not know.
    /// </summary>
    public async Task ConfirmAsync(AccountLinkRequest request)
    {
        var user = await users.FindByIdAsync(request.UserId);
        if (user is not { IsActive: true } || !await users.VerifyUserTokenAsync(user, users.Options.Tokens.EmailConfirmationTokenProvider,
            UserManager<ApplicationUser>.ConfirmEmailTokenPurpose, request.Token))
            throw SchoolException.Invalid("Ce lien ne fonctionne plus. Connectez-vous pour en recevoir un autre, ou créez de nouveau votre compte.");
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (result.IsLockedOut) throw new SchoolException(StatusCodes.Status429TooManyRequests, "Trop d'essais. Réessayez dans 10 minutes.");
        if (!result.Succeeded) throw SchoolException.Invalid("Ce n'est pas le mot de passe choisi à l'inscription. S'il est oublié, demandez-en un nouveau.");
        Check(await users.ConfirmEmailAsync(user, request.Token));
        await signIn.SignInAsync(user, isPersistent: false);
    }

    /// <summary>For someone who signs in before opening the link, or once it no longer works.</summary>
    public async Task SendAnotherLinkAsync(ApplicationUser user, CancellationToken ct)
    {
        CheckMailbox(user.Email!);
        await mails.SendConfirmationAsync(user, ct);
    }

    private async Task<ApplicationUser> CreateAsync(ApplicationUser user, string password, CancellationToken ct)
    {
        await db.InTransactionAsync(async () =>
        {
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, Roles.Teacher));
        }, ct);
        return user;
    }

    /// <summary>Nobody has proved to own this address yet: the last person who signs up with it is right, and the previous links stop working.</summary>
    private async Task<ApplicationUser> ReplaceAsync(ApplicationUser user, SignUpRequest request)
    {
        Fill(user, request);
        user.PasswordHash = users.PasswordHasher.HashPassword(user, request.Password);
        Check(await users.UpdateSecurityStampAsync(user));
        return user;
    }

    private Task ForgetUnconfirmedAsync(CancellationToken ct)
    {
        var before = clock.GetUtcNow().UtcDateTime - UnconfirmedKeptFor;
        return db.Users.Where(u => !u.EmailConfirmed && u.SignedUpUtc < before && !db.Schools.Any(s => s.HeadId == u.Id)).ExecuteDeleteAsync(ct);
    }

    private void CheckMailbox(string address)
    {
        if (!mailboxes.Allows(address))
            throw new SchoolException(StatusCodes.Status429TooManyRequests, "Plusieurs e-mails sont déjà partis vers cette adresse. Regardez aussi dans les indésirables, ou réessayez dans une heure.");
    }

    private static void Fill(ApplicationUser user, SignUpRequest request)
    {
        user.Email = user.UserName = request.Email.Trim();
        user.FirstName = request.FirstName.Trim();
        user.LastName = request.LastName.Trim();
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw SchoolException.Invalid(result.Errors.First().Description);
    }
}
