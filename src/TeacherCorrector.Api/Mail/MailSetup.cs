namespace TeacherCorrector.Api.Mail;

public static class MailSetup
{
    private const int TimeoutSeconds = 15;

    public static IServiceCollection AddMail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MailOptions>()
            .Bind(configuration.GetSection("Mail"))
            .Validate(o => o.HasValidSite, "Mail:SiteAddress must be an https address.")
            .ValidateOnStart();
        services.AddHttpClient<IMailSender, BrevoMailSender>(http => http.Timeout = TimeSpan.FromSeconds(TimeoutSeconds));
        return services;
    }
}
