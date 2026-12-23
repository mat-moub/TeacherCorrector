using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Mail;

/// <summary>Sends through the HTTP API of Brevo: shared hosting often blocks SMTP.</summary>
public sealed class BrevoMailSender(HttpClient http, IOptions<MailOptions> options, ILogger<BrevoMailSender> logger) : IMailSender
{
    public static readonly Uri Address = new("https://api.brevo.com/v3/smtp/email");
    private const string SenderName = "TeacherCorrector";

    public async Task SendAsync(Message message, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Address);
        request.Headers.Add("api-key", options.Value.ApiKey);
        request.Content = JsonContent.Create(new
        {
            sender = new { name = SenderName, email = options.Value.SenderAddress },
            replyTo = new { email = options.Value.ContactAddress },
            to = new[] { new { email = message.To } },
            subject = message.Subject,
            htmlContent = message.Html,
            textContent = message.Text
        });
        // Gives the request its length: some services refuse one sent in chunks.
        await request.Content.LoadIntoBufferAsync(ct);
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.IsSuccessStatusCode) return;
            // The answer can quote the address: only its status is kept.
            logger.LogError("The mail service refused a message with status {Status}", (int)response.StatusCode);
        }
        catch (Exception exception) when (exception is HttpRequestException || (exception is TaskCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogError(exception, "The mail service did not answer");
        }

        throw SchoolException.Unavailable("L'e-mail n'a pas pu partir. Réessayez dans quelques minutes.");
    }
}
