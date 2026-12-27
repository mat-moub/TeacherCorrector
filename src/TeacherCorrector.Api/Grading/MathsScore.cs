namespace TeacherCorrector.Api.Grading;

/// <summary>The teachers' scale: one point of the score is for the care, the questions share the others equally.</summary>
public static class MathsScore
{
    private const int CarePoint = 1;

    /// <summary>Which questions are part of the score.</summary>
    public static IEnumerable<GradedQuestion> Counted(IEnumerable<GradedQuestion> questions) => questions.Where(q => !q.IsOptional);

    /// <param name="right">The right answers.</param>
    /// <param name="counted">Out of these questions.</param>
    /// <param name="hasCare">The copy was handed in with care.</param>
    /// <param name="maxScore">A score out of one is left whole to the questions.</param>
    public static decimal Score(int right, int counted, bool hasCare, int maxScore)
    {
        var care = maxScore > CarePoint ? CarePoint : 0;
        return Math.Round(((decimal)right * (maxScore - care) / counted) + (hasCare ? care : 0), 1, MidpointRounding.AwayFromZero);
    }
}
