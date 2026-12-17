using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Grading;

public static class GradingSetup
{
    public static IServiceCollection AddGrading(this IServiceCollection services)
    {
        services.AddFoundryClient<ChatMistakeClassifier>();
        services.AddTransient<IMistakeClassifier>(provider => provider.GetRequiredService<ChatMistakeClassifier>());
        services.AddScoped<GradingLock>();
        services.AddScoped<GradingService>();
        return services;
    }
}
