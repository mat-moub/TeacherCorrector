namespace TeacherCorrector.Api.Grading;

public static class GradingSetup
{
    public static IServiceCollection AddGrading(this IServiceCollection services)
    {
        services.AddTransient<IMistakeClassifier, ChatMistakeClassifier>();
        services.AddTransient<ITextDeducer, ChatTextDeducer>();
        services.AddTransient<ITextReader, MistralTextReader>();
        services.AddTransient<ITextFinder, BlockTextFinder>();
        services.AddTransient<IExerciseReader, ChatExerciseReader>();
        services.AddScoped<AnswerKeyService>();
        services.AddScoped<CopiedWorksheetService>();
        services.AddScoped<SourceFrameService>();
        services.AddScoped<TextProposals>();
        services.AddScoped<ReferenceTextService>();
        services.AddScoped<GradingLock>();
        services.AddScoped<CopyGradings>();
        services.AddScoped<GradingService>();
        services.AddScoped<MathsGradingService>();
        services.AddScoped<ClassResultService>();
        return services;
    }
}
