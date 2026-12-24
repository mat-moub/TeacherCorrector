namespace TeacherCorrector.Api.Demo;

/// <summary>The "Demo" section: what someone can try without an account. What a trial may spend on AI is in the "Credits" section.</summary>
public sealed class DemoOptions
{
    /// <summary>Whether the demo can be tried. It also needs the "OpenAI" section.</summary>
    public bool IsOpen { get; set; }

    /// <summary>How many copies a trial can hold, of one photo each. Deleting one leaves room for another.</summary>
    public int CopiesPerTrial { get; set; } = 3;

    /// <summary>How long the same device waits before another trial.</summary>
    public int MinutesBetweenTrials { get; set; } = 30;

    /// <summary>How many trials one network can start in that time: a whole school can share one address.</summary>
    public int TrialsPerAddress { get; set; } = 5;

    /// <summary>After this, a trial is erased with its photos.</summary>
    public int HoursKept { get; set; } = 2;

    /// <summary>How many trials can exist at once: their photos take room on the disk.</summary>
    public int MaxOpenTrials { get; set; } = 20;

    public TimeSpan Interval => TimeSpan.FromMinutes(MinutesBetweenTrials);
}
