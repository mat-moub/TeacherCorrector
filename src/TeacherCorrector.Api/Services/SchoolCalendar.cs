namespace TeacherCorrector.Api.Services;

public static class SchoolCalendar
{
    /// <summary>The days turn at midnight where the schools are.</summary>
    private static readonly TimeZoneInfo SchoolTime = TimeZoneInfo.FindSystemTimeZoneById("Europe/Paris");

    public static DateOnly Today(TimeProvider clock) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(clock.GetUtcNow(), SchoolTime).DateTime);
}
