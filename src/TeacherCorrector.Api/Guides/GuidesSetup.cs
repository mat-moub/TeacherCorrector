namespace TeacherCorrector.Api.Guides;

public static class GuidesSetup
{
    /// <summary>The guided discovery of each feature, and the example to practice on.</summary>
    public static IServiceCollection AddGuides(this IServiceCollection services)
    {
        services.AddScoped<GuideService>();
        services.AddScoped<ExampleService>();
        return services;
    }
}
