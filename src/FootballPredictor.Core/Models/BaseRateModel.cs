using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Models;

/// <summary>League-wide home, draw and away frequencies over the three seasons before the current one.</summary>
public sealed class BaseRateModel : IMatchModel
{
    private const int SeasonsUsed = 3;
    private static readonly Probabilities Uniform = new(1 / 3.0, 1 / 3.0, 1 / 3.0);

    private Probabilities _rates = Uniform;

    public string Name => "BaseRate";

    public void Fit(IReadOnlyList<Match> history, DateOnly asOf)
    {
        var current = Season.Of(asOf);
        var window = history.Where(m => m.Season >= current - SeasonsUsed && m.Season < current).ToList();
        if (window.Count == 0)
        {
            _rates = Uniform;
            return;
        }

        double total = window.Count;
        _rates = new Probabilities(
            window.Count(m => m.Outcome == Outcome.Home) / total,
            window.Count(m => m.Outcome == Outcome.Draw) / total,
            window.Count(m => m.Outcome == Outcome.Away) / total);
    }

    public Probabilities Predict(Fixture fixture) => _rates;
}
