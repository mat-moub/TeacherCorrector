using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Mail;

namespace TeacherCorrector.Api.Auth;

/// <summary>
/// Writes the messages about an account. The links carry their token after a #, which browsers never send: it stays out
/// of the logs. The messages repeat nothing typed in the form, which could carry an advertisement to someone else.
/// </summary>
public sealed class AccountMails(UserManager<ApplicationUser> users, IMailSender sender, IOptions<MailOptions> options)
{
    public async Task SendConfirmationAsync(ApplicationUser user, CancellationToken ct) => await sender.SendAsync(
        Write(user.Email!, "Confirmez votre adresse e-mail",
            "Un compte TeacherCorrector vient d'être demandé avec cette adresse. Pour l'ouvrir, confirmez-la avec le mot de passe que vous avez choisi.",
            "Confirmer mon adresse", Link("confirmer", user, await users.GenerateEmailConfirmationTokenAsync(user)),
            "Ce lien fonctionne pendant 24 heures. Si la demande ne vient pas de vous, ne faites rien : le compte sera supprimé."), ct);

    public Task SendAlreadyRegisteredAsync(string address, CancellationToken ct) => sender.SendAsync(
        Write(address, "Vous avez déjà un compte",
            "Quelqu'un a voulu créer un compte TeacherCorrector avec cette adresse, qui en a déjà un. Connectez-vous avec votre mot de passe habituel, ou choisissez-en un autre si vous l'avez oublié.",
            "Ouvrir TeacherCorrector", new Uri(options.Value.SiteAddress).ToString(),
            "Si la demande ne vient pas de vous, ne faites rien : votre compte n'a pas changé."), ct);

    public async Task SendPasswordResetAsync(ApplicationUser user, CancellationToken ct) => await sender.SendAsync(
        Write(user.Email!, "Choisissez un nouveau mot de passe",
            "Vous avez demandé un nouveau mot de passe pour votre compte TeacherCorrector.",
            "Choisir un mot de passe", Link("nouveau-mot-de-passe", user, await users.GeneratePasswordResetTokenAsync(user)),
            "Ce lien fonctionne pendant 24 heures. Si la demande ne vient pas de vous, ne faites rien : votre mot de passe n'a pas changé."), ct);

    private string Link(string page, ApplicationUser user, string token) =>
        new Uri(new Uri(options.Value.SiteAddress), $"/{page}#compte={Uri.EscapeDataString(user.Id)}&jeton={Uri.EscapeDataString(token)}").AbsoluteUri;

    private static Message Write(string to, string subject, string intro, string action, string link, string note)
    {
        var html = $"""
            <div style="max-width:32rem;font:16px/1.5 sans-serif;color:#1e2a5a">
            <p>Bonjour,</p>
            <p>{WebUtility.HtmlEncode(intro)}</p>
            <p><a href="{WebUtility.HtmlEncode(link)}" style="display:inline-block;padding:12px 20px;border-radius:6px;background:#1e2a5a;color:#ffffff;font-weight:bold;text-decoration:none">{WebUtility.HtmlEncode(action)}</a></p>
            <p style="color:#555d80">{WebUtility.HtmlEncode(note)}</p>
            </div>
            """;
        return new(to, subject, html, $"Bonjour,\n\n{intro}\n\n{action} :\n{link}\n\n{note}\n");
    }
}

/// <summary>Counts the messages sent to an address, so that nobody floods someone else's mailbox.</summary>
public sealed class MailboxProtection : IDisposable
{
    public const int MessagesPerHour = 5;

    private readonly PartitionedRateLimiter<string> limiter = PartitionedRateLimiter.Create<string, string>(address =>
        RateLimitPartition.GetFixedWindowLimiter(address.Trim().ToUpperInvariant(), _ => new() { PermitLimit = MessagesPerHour, Window = TimeSpan.FromHours(1) }));

    /// <summary>False when this address has received enough.</summary>
    public bool Allows(string address)
    {
        using var lease = limiter.AttemptAcquire(address);
        return lease.IsAcquired;
    }

    public void Dispose() => limiter.Dispose();
}
