namespace TeacherCorrector.Api.Reading;

/// <summary>Pairs the items of two sequences in order, at the lowest total cost.</summary>
public static class SequenceAlignment
{
    /// <summary>An item that answers nothing in the other sequence.</summary>
    private const double SkippedCost = 1;

    /// <param name="main">How many items the first sequence has.</param>
    /// <param name="second">How many the second one has.</param>
    /// <param name="pairCost">What it costs to pair two items, infinite when they cannot be.</param>
    /// <returns>The positions paired. One side is null for an item that answers nothing.</returns>
    public static List<(int? Main, int? Second)> Align(int main, int second, Func<int, int, double> pairCost)
    {
        var costs = new double[main + 1, second + 1];
        for (var i = 0; i <= main; i++)
        {
            for (var j = 0; j <= second; j++)
            {
                if (i == 0 || j == 0) costs[i, j] = (i + j) * SkippedCost;
                else costs[i, j] = Math.Min(costs[i - 1, j - 1] + pairCost(i - 1, j - 1), Math.Min(costs[i - 1, j], costs[i, j - 1]) + SkippedCost);
            }
        }

        return WalkBack(costs, main, second);
    }

    private static List<(int? Main, int? Second)> WalkBack(double[,] costs, int main, int second)
    {
        var pairs = new List<(int? Main, int? Second)>();
        var (i, j) = (main, second);
        while (i > 0 || j > 0)
        {
            var skipMain = i > 0 ? costs[i - 1, j] + SkippedCost : double.MaxValue;
            var skipSecond = j > 0 ? costs[i, j - 1] + SkippedCost : double.MaxValue;
            if (costs[i, j] < Math.Min(skipMain, skipSecond)) pairs.Add((--i, --j));
            else if (skipMain <= skipSecond) pairs.Add((--i, null));
            else pairs.Add((null, --j));
        }

        pairs.Reverse();
        return pairs;
    }
}
