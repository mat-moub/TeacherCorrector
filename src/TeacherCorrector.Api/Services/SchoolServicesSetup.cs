namespace TeacherCorrector.Api.Services;

public static class SchoolServicesSetup
{
    /// <summary>The business services and the storage of the photographed pages.</summary>
    public static IServiceCollection AddSchoolServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection("Storage"))
            .Validate(o => o.MaxPageMegabytes is >= 1 and <= 25, "Storage:MaxPageMegabytes must be between 1 and 25.")
            .Validate(o => !string.IsNullOrWhiteSpace(o.Path), "Storage:Path is required.")
            .ValidateOnStart();
        services.AddSingleton<IPageStore, DiskPageStore>();
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<SchoolAccess>();
        services.AddScoped<SchoolService>();
        services.AddScoped<MembershipService>();
        services.AddScoped<TeacherService>();
        services.AddScoped<ClassroomService>();
        services.AddScoped<AccountDeletionService>();
        services.AddScoped<HomeService>();
        services.AddScoped<StudentService>();
        services.AddScoped<AssignmentService>();
        services.AddScoped<SubmissionService>();
        services.AddScoped<CopyAttributionService>();
        services.AddSingleton<PhotoCheck>();
        return services;
    }
}
