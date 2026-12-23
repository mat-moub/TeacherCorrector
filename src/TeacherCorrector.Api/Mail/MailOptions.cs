namespace TeacherCorrector.Api.Mail;

/// <summary>The "Mail" section: the Brevo account that sends the messages. Without it, nobody can sign up nor renew a forgotten password.</summary>
public sealed class MailOptions
{
    public string ApiKey { get; set; } = string.Empty;

    /// <summary>On a domain authenticated in Brevo: others end up in the spam folder.</summary>
    public string SenderAddress { get; set; } = string.Empty;

    /// <summary>Who answers the teachers. Receives the replies and is shown with the information about personal data.</summary>
    public string ContactAddress { get; set; } = string.Empty;

    /// <summary>The https address of the site, for the links. Never taken from the request, where a visitor could write another site.</summary>
    public string SiteAddress { get; set; } = string.Empty;

    public bool IsConfigured => new[] { ApiKey, SenderAddress, ContactAddress, SiteAddress }.All(value => !string.IsNullOrWhiteSpace(value));

    /// <summary>Empty, or an https address.</summary>
    public bool HasValidSite => SiteAddress.Length == 0 || (Uri.TryCreate(SiteAddress, UriKind.Absolute, out var site) && site.Scheme == Uri.UriSchemeHttps);
}
