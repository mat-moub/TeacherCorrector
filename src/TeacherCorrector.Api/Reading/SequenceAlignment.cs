namespace TeacherCorrector.Api.Reading;

/// <summary>Pairs the items of two sequences in order, at the lowest total cost.</summary>
public static class SequenceAlignment
{
    /// <summary>An item that answers nothing in the other sequence.</summary>
    private const double SkippedCost = 1;

    /// <summary>The same in a longer sequence that is searched: at equal cost, two equal items a little further apart are still paired.</summary>
    private const double PassedCost = 0.97;

    /// <summary>Pairs two whole sequences.</summary>
    /// <param name="main">How many items the first sequence has.</param>
    /// <param name="second">How many the second one has.</param>
    /// <param name="pairCost">What it costs to pair two items, infinite when they cannot be.</param>
    /// <returns>The positions paired. One side is null for an item that answers nothing.</returns>
    public static List<(int? Main, int? Second)> Align(int main, int second, Func<int, int, double> pairCost) =>
        WalkBack(Costs(main, second, pairCost, SkippedCost, SkippedCost), main, second, SkippedCost);

    /// <summary>Pairs a sequence with the part of a longer one that is the closest to it. What stands before and after that part is left out.</summary>
    /// <param name="main">How many items the sequence has.</param>
    /// <param name="second">How many the longer one has.</param>
    /// <param name="pairCost">What it costs to pair two items, infinite when they cannot be.</param>
    /// <returns>The positions paired. One side is null for an item that answers nothing.</returns>
    public static List<(int? Main, int? Second)> Find(int main, int second, Func<int, int, double> pairCost)
    {
        var costs = Costs(main, second, pairCost, PassedCost, 0);
        var end = Enumerable.Range(0, second + 1).MinBy(j => costs[main, j]);
        return [.. WalkBack(costs, main, end, PassedCost).SkipWhile(p => p.Main is null)];
    }

    /// <param name="main">How many items the first sequence has.</param>
    /// <param name="second">How many the second one has.</param>
    /// <param name="pairCost">What it costs to pair two items.</param>
    /// <param name="secondCost">What it costs to skip an item of the second sequence.</param>
    /// <param name="startCost">The same before the first pair.</param>
    private static double[,] Costs(int main, int second, Func<int, int, double> pairCost, double secondCost, double startCost)
    {
        var costs = new double[main + 1, second + 1];
        for (var i = 0; i <= main; i++)
        {
            for (var j = 0; j <= second; j++)
            {
                if (i == 0) costs[i, j] = j * startCost;
                else if (j == 0) costs[i, j] = i * SkippedCost;
                else costs[i, j] = Math.Min(costs[i - 1, j - 1] + pairCost(i - 1, j - 1), Math.Min(costs[i - 1, j] + SkippedCost, costs[i, j - 1] + secondCost));
            }
        }

        return costs;
    }

    private static List<(int? Main, int? Second)> WalkBack(double[,] costs, int main, int second, double secondCost)
    {
        var pairs = new List<(int? Main, int? Second)>();
        var (i, j) = (main, second);
        while (i > 0 || j > 0)
        {
            var skipMain = i > 0 ? costs[i - 1, j] + SkippedCost : double.MaxValue;
            var skipSecond = j > 0 ? costs[i, j - 1] + secondCost : double.MaxValue;
            // Nothing is left to pair before the first item of a sequence, even where skipping is free.
            if (i > 0 && j > 0 && costs[i, j] < Math.Min(skipMain, skipSecond)) pairs.Add((--i, --j));
            else if (skipMain <= skipSecond) pairs.Add((--i, null));
            else pairs.Add((null, --j));
        }

        pairs.Reverse();
        return pairs;
    }
}
