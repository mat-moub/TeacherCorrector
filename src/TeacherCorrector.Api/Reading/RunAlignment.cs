namespace TeacherCorrector.Api.Reading;

/// <summary>Some marks in a row.</summary>
public readonly record struct Run(int Start, int Count);

/// <summary>Shares a sequence of marks between items, in order: each item takes a run of marks, or none, at the lowest total cost.</summary>
public static class RunAlignment
{
    /// <param name="items">The most marks that each item may take.</param>
    /// <param name="skippedCosts">What it costs to leave out each mark.</param>
    /// <param name="cost">What it costs to give a run, which may be empty, to an item.</param>
    /// <returns>The run of each item.</returns>
    public static IReadOnlyList<Run> Find(IReadOnlyList<int> items, IReadOnlyList<double> skippedCosts, Func<int, Run, double> cost)
    {
        var costs = new double[items.Count + 1, skippedCosts.Count + 1];
        // How many marks an item takes when its run ends at this one, null when it ends before.
        var taken = new int?[items.Count + 1, skippedCosts.Count + 1];
        for (var j = 1; j <= skippedCosts.Count; j++) costs[0, j] = costs[0, j - 1] + skippedCosts[j - 1];
        for (var i = 1; i <= items.Count; i++)
        {
            for (var j = 0; j <= skippedCosts.Count; j++)
            {
                costs[i, j] = j == 0 ? double.PositiveInfinity : costs[i, j - 1] + skippedCosts[j - 1];
                for (var count = 0; count <= Math.Min(j, items[i - 1]); count++)
                {
                    var total = costs[i - 1, j - count] + cost(i - 1, new(j - count, count));
                    if (total < costs[i, j]) (costs[i, j], taken[i, j]) = (total, count);
                }
            }
        }

        return WalkBack(taken, items.Count, skippedCosts.Count);
    }

    private static Run[] WalkBack(int?[,] taken, int items, int marks)
    {
        var runs = new Run[items];
        for (var i = items; i > 0; i--)
        {
            while (taken[i, marks] is null) marks--;
            var count = taken[i, marks]!.Value;
            marks -= count;
            runs[i - 1] = new(marks, count);
        }

        return runs;
    }
}
