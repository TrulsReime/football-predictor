using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Evaluation;

public sealed record CalibrationBin(
    Outcome Outcome, double BinLow, double BinHigh, double MeanPredicted, double Observed, int Count);

/// <summary>Compares predicted probabilities with how often the outcome actually happened.</summary>
public static class Calibration
{
    public static IReadOnlyList<CalibrationBin> Build(
        IEnumerable<(Probabilities P, Outcome Actual)> rows, int bins = 10)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(bins, 1);
        var list = rows.ToList();
        var result = new List<CalibrationBin>();

        foreach (var outcome in Enum.GetValues<Outcome>())
        {
            var groups = list
                .GroupBy(row => BinIndex(row.P.For(outcome), bins))
                .OrderBy(group => group.Key);

            foreach (var group in groups)
            {
                result.Add(new CalibrationBin(
                    outcome,
                    group.Key / (double)bins,
                    (group.Key + 1) / (double)bins,
                    group.Average(row => row.P.For(outcome)),
                    group.Average(row => row.Actual == outcome ? 1.0 : 0.0),
                    group.Count()));
            }
        }

        return result;
    }

    // Equal-width bins; a probability of exactly 1 belongs to the last bin.
    private static int BinIndex(double probability, int bins) => Math.Min((int)(probability * bins), bins - 1);
}
