namespace TeacherCorrector.Api.Credits;

/// <summary>
/// The "Credits" section: what each teacher may spend on AI every week, and the price of each call. Amounts are in euros
/// here only: people are shown credits.
/// </summary>
public sealed class CreditOptions
{
    public decimal WeeklyBudgetInEuros { get; set; } = 5;

    /// <summary>The same for a teacher without a school, whom nobody has vouched for.</summary>
    public decimal WeeklyBudgetWithoutSchoolInEuros { get; set; } = 1;

    /// <summary>What the teachers without a school may spend all together: anyone can sign up.</summary>
    public decimal CommonBudgetWithoutSchoolInEuros { get; set; } = 20;

    /// <summary>What one trial without an account may spend.</summary>
    public decimal DemoBudgetInEuros { get; set; } = 0.05m;

    /// <summary>What the trials may spend all together, apart from the teachers: anyone can start one.</summary>
    public decimal CommonDemoBudgetInEuros { get; set; } = 5;

    /// <summary>With the prices below, reading one page costs about one credit.</summary>
    public decimal EurosPerCredit { get; set; } = 0.005m;
    public decimal DocumentIntelligenceEurosPerThousandPages { get; set; } = 1.5m;
    public decimal MistralEurosPerThousandPages { get; set; } = 4;
    public decimal ChatEurosPerMillionInputTokens { get; set; } = 0.10m;
    public decimal ChatEurosPerMillionOutputTokens { get; set; } = 0.50m;
}
