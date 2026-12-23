namespace TeacherCorrector.Api.Mail;

/// <summary>An e-mail to one person.</summary>
/// <param name="Text">For the mail readers that do not show HTML.</param>
public sealed record Message(string To, string Subject, string Html, string Text);

public interface IMailSender
{
    /// <summary>Returns once the mail service has accepted the message.</summary>
    /// <exception cref="Services.SchoolException">The message could not be sent.</exception>
    Task SendAsync(Message message, CancellationToken ct);
}
