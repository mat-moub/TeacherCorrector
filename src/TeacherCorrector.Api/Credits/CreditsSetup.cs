namespace TeacherCorrector.Api.Credits;

public static class CreditsSetup
{
    /// <summary>The weekly AI quota of the teachers.</summary>
    public static IServiceCollection AddAiCredits(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CreditOptions>()
            .Bind(configuration.GetSection("Credits"))
            .Validate(o => o.EurosPerCredit > 0, "Credits:EurosPerCredit must be positive.")
            .Validate(o => o.WeeklyBudgetInEuros >= o.EurosPerCredit, "Credits:WeeklyBudgetInEuros must be worth at least one credit.")
            .Validate(o => o is { WeeklyBudgetWithoutSchoolInEuros: >= 0, CommonBudgetWithoutSchoolInEuros: >= 0 }, "The budgets without a school cannot be negative.")
            .Validate(o => o is { DemoBudgetInEuros: >= 0, CommonDemoBudgetInEuros: >= 0 }, "The budgets of the demo cannot be negative.")
            .Validate(o => o is { DocumentIntelligenceEurosPerThousandPages: >= 0, MistralEurosPerThousandPages: >= 0, ChatEurosPerMillionInputTokens: >= 0, ChatEurosPerMillionOutputTokens: >= 0 },
                "The prices of the Credits section cannot be negative.")
            .ValidateOnStart();
        services.AddScoped<AiMeter>();
        services.AddScoped<CreditService>();
        return services;
    }
}
