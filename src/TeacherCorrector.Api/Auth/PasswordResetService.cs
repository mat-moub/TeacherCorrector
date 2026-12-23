using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Contracts;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Auth;

/// <summary>Lets someone who forgot their password choose another one, with a link sent to their address.</summary>
public sealed class PasswordResetService(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AccountMails mails, MailboxProtection mailboxes,
    IOptions<MailOptions> mail)
{
    public bool IsAvailable => mail.Value.IsConfigured;

    /// <summary>Sends the link, or does nothing without an account. Runs once the answer has left, so that its duration does not tell which.</summary>
    public async Task SendLinkAsync(string address)
    {
        if (mailboxes.Allows(address) && await users.FindByEmailAsync(address.Trim()) is { IsActive: true } user)
            await mails.SendPasswordResetAsync(user, CancellationToken.None);
    }

    /// <summary>Changes the password, ends the other sessions and signs the person in. The link also proves that the address is theirs.</summary>
    public async Task ResetAsync(AccountLinkRequest request)
    {
        var user = await users.FindByIdAsync(request.UserId);
        if (user is not { IsActive: true }) throw BrokenLink();
        user.EmailConfirmed = true;
        user.LockoutEnd = null;
        user.AccessFailedCount = 0;
        var result = await users.ResetPasswordAsync(user, request.Token, request.Password);
        if (!result.Succeeded)
        {
            var error = result.Errors.First();
            throw error.Code == nameof(IdentityErrorDescriber.InvalidToken) ? BrokenLink() : SchoolException.Invalid(error.Description);
        }

        await signIn.SignInAsync(user, isPersistent: false);
    }

    private static SchoolException BrokenLink() => SchoolException.Invalid("Ce lien ne fonctionne plus. Demandez-en un autre.");
}
