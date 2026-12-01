using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Evaluation;

/// <summary>Proper scoring rules for a single three-way forecast. Lower is better for all three.</summary>
public static class ScoringRules
{
    // Keeps the log loss finite when a model gives an outcome zero probability.
    private const double MinProbability = 1e-15;

    public static double LogLoss(Probabilities p, Outcome actual) =>
        -Math.Log(Math.Max(p.For(actual), MinProbability));

    /// <summary>Multi-class Brier score, summed over the three outcomes (range 0 to 2).</summary>
    public static double Brier(Probabilities p, Outcome actual) =>
        Enum.GetValues<Outcome>().Sum(outcome => Square(p.For(outcome) - Indicator(outcome, actual)));

    /// <summary>
    /// Ranked probability score. It compares cumulative probabilities in the order home, draw, away,
    /// so predicting a draw when the home team wins is less wrong than predicting an away win.
    /// </summary>
    public static double Rps(Probabilities p, Outcome actual)
    {
        var cumulativeHome = p.Home - Indicator(Outcome.Home, actual);
        var cumulativeHomeOrDraw = p.Home + p.Draw - Indicator(Outcome.Home, actual) - Indicator(Outcome.Draw, actual);
        return (Square(cumulativeHome) + Square(cumulativeHomeOrDraw)) / 2.0;
    }

    private static double Indicator(Outcome outcome, Outcome actual) => outcome == actual ? 1.0 : 0.0;

    private static double Square(double x) => x * x;
}
