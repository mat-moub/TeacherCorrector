namespace TeacherCorrector.Api.Demo;

public static class DemoSetup
{
    /// <summary>The trial without an account, its quotas and its erasure.</summary>
    public static IServiceCollection AddDemo(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DemoOptions>()
            .Bind(configuration.GetSection("Demo"))
            .Validate(o => o.CopiesPerTrial is >= 1 and <= 9, "Demo:CopiesPerTrial must be between 1 and 9.")
            .Validate(o => o is { MinutesBetweenTrials: >= 1, TrialsPerAddress: >= 1, MaxOpenTrials: >= 1 }, "The limits of the Demo section must be at least 1.")
            // A trial is what remembers the visitor: it must last as long as they have to wait.
            .Validate(o => TimeSpan.FromHours(o.HoursKept) >= o.Interval, "Demo:HoursKept cannot be shorter than Demo:MinutesBetweenTrials.")
            .ValidateOnStart();
        services.AddScoped<DemoQuota>();
        services.AddScoped<DemoCleaner>();
        services.AddScoped<DemoService>();
        services.AddHostedService<DemoCleaningWorker>();
        return services;
    }
}
