using TeacherCorrector.Api.Data;
using TeacherCorrector.Api.Foundry;

namespace TeacherCorrector.Api.Reading;

/// <summary>The part a reader plays when a page is read.</summary>
public enum ReaderRole
{
    Main,
    Second,

    /// <summary>The second reader of a page of maths, which also needs the signs and the fractions.</summary>
    MathsSecond
}

public static class ReadingSetup
{
    /// <summary>The reading of the pages, and the choice of the readers.</summary>
    public static IServiceCollection AddPageReading(this IServiceCollection services)
    {
        services.AddFoundryClient<DocumentIntelligenceReader>();
        services.AddFoundryClient<MistralOcr>();
        services.AddTransient<MistralReader>();
        services.AddKeyedTransient<IPageReader>(ReaderRole.Main, (provider, _) => provider.GetRequiredService<DocumentIntelligenceReader>());
        services.AddKeyedTransient<IPageReader>(ReaderRole.Second, (provider, _) => provider.GetRequiredService<MistralReader>());
        services.AddKeyedTransient<IPageReader, MathsOcrReader>(ReaderRole.MathsSecond);
        services.AddTransient<IZoneFinder, ChatZoneFinder>();
        services.AddTransient<MathsZoning>();
        services.AddTransient<IMathsReader, ChatMathsReader>();
        services.AddTransient<MathsZoneReader>();
        services.AddTransient<IPageSorter, ChatPageSorter>();
        services.AddKeyedScoped<IAssignmentReader, DictationPageReader>(AssignmentKind.Dictation);
        services.AddKeyedScoped<IAssignmentReader, MathsPageReader>(AssignmentKind.Maths);
        services.AddScoped<PageReadingQueue>();
        services.AddScoped<PageReadingService>();
        services.AddScoped<PageZoneService>();
        services.AddHostedService<PageReadingWorker>();
        return services;
    }
}
