using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TeacherCorrector.Api.Mail;
using TeacherCorrector.Api.Services;

namespace TeacherCorrector.Api.Tests;

public sealed class MailTests
{
    private static readonly Message Hello = new("anne@ecole.test", "Bonjour", "<p>Bonjour</p>", "Bonjour");

    [Fact]
    public async Task Message_IsSentThroughBrevoWithTheKeyInAHeader()
    {
        using var brevo = new FakeBrevo(HttpStatusCode.Created);
        await Sender(brevo).SendAsync(Hello, CancellationToken.None);
        Assert.Equal(("https://api.brevo.com/v3/smtp/email", "clé-de-test"), (brevo.Address, brevo.Key));
        Assert.True(brevo.HasLength);
        var body = JsonDocument.Parse(brevo.Body).RootElement;
        Assert.Equal("bonjour@site.test", body.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("contact@site.test", body.GetProperty("replyTo").GetProperty("email").GetString());
        Assert.Equal("anne@ecole.test", body.GetProperty("to")[0].GetProperty("email").GetString());
        Assert.Equal(("Bonjour", "<p>Bonjour</p>", "Bonjour"),
            (body.GetProperty("subject").GetString(), body.GetProperty("htmlContent").GetString(), body.GetProperty("textContent").GetString()));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(null)]
    public async Task Message_RefusedOrUnanswered_IsReportedToThePerson(HttpStatusCode? status)
    {
        using var brevo = new FakeBrevo(status);
        var refusal = await Assert.ThrowsAsync<SchoolException>(() => Sender(brevo).SendAsync(Hello, CancellationToken.None));
        Assert.Equal(503, refusal.StatusCode);
    }

    private static BrevoMailSender Sender(FakeBrevo brevo) => new(new HttpClient(brevo, disposeHandler: false),
        Options.Create(new MailOptions { ApiKey = "clé-de-test", SenderAddress = "bonjour@site.test", ContactAddress = "contact@site.test", SiteAddress = "https://site.test" }),
        NullLogger<BrevoMailSender>.Instance);

    /// <summary>Answers with a status, or not at all without one.</summary>
    private sealed class FakeBrevo(HttpStatusCode? status) : HttpMessageHandler
    {
        public string Address { get; private set; } = "";
        public string Key { get; private set; } = "";
        public string Body { get; private set; } = "";
        public bool HasLength { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (status is not { } answer) throw new HttpRequestException("No route.");
            Address = request.RequestUri!.ToString();
            HasLength = request.Content!.Headers.ContentLength is not null;
            Key = request.Headers.GetValues("api-key").Single();
            Body = await request.Content.ReadAsStringAsync(cancellationToken);
            return new(answer);
        }
    }
}
