using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Evaluation;

public static class OddsConverter
{
    /// <summary>
    /// Turns decimal odds into probabilities. The inverse odds sum to more than 1 because of the
    /// bookmaker's margin, which is removed by scaling them proportionally.
    /// </summary>
    public static Probabilities ToProbabilities(ClosingOdds odds)
    {
        var home = 1.0 / odds.Home;
        var draw = 1.0 / odds.Draw;
        var away = 1.0 / odds.Away;
        var total = home + draw + away;
        return new Probabilities(home / total, draw / total, away / total);
    }
}
