using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Core.Features;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Prediction;

/// <summary>Fits the selected model on everything played before today and predicts the coming fixtures.</summary>
public static class Predictor
{
    public static PredictionFile Predict(
        IReadOnlyList<Match> matches,
        IReadOnlyList<Fixture> fixtures,
        ModelConfig config,
        DateOnly today,
        DateTimeOffset now)
    {
        var history = matches.Where(m => m.Date < today).OrderBy(m => m.Date).ToList();
        var played = matches.Select(m => (m.Date, m.Home, m.Away)).ToHashSet();
        var upcoming = fixtures
            .Where(f => f.Date >= today && !played.Contains((f.Date, f.Home, f.Away)))
            .OrderBy(f => f.Date)
            .ThenBy(f => f.Home, StringComparer.Ordinal)
            .ToList();

        var model = CreateModel(config, history);
        model.Fit(history, today);

        var predictions = upcoming
            .Select(fixture =>
            {
                var p = model.Predict(fixture);
                (double Home, double Away)? goals = model is DixonColesModel dixonColes ? dixonColes.ExpectedGoals(fixture) : null;
                return new FixturePrediction(fixture.Date, fixture.Home, fixture.Away, p.Home, p.Draw, p.Away, goals?.Home, goals?.Away);
            })
            .ToList();

        return new PredictionFile(now, config.SelectedModel, predictions, UnknownTeamWarnings(history, upcoming));
    }

    private static IMatchModel CreateModel(ModelConfig config, List<Match> history) => config.SelectedModel switch
    {
        "BaseRate" => new BaseRateModel(),
        "Elo" => new EloModel(config.Elo),
        "DixonColes" => new DixonColesModel(config.DixonColes),
        "GradientBoosting" => new GradientBoostingModel(
            new FeatureBuilder(config.Elo, config.DixonColes),
            new FeatureBuilder(config.Elo, config.DixonColes).BuildWalkForward(history, config.FeatureFromSeason)),
        _ => throw new ArgumentException($"Unknown model '{config.SelectedModel}' in the model config."),
    };

    // A team missing from the latest season of results is usually newly promoted, or its name is
    // spelled differently in the fixtures file. Either way the models fall back to a weak-team prior.
    private static List<string> UnknownTeamWarnings(List<Match> history, List<Fixture> upcoming)
    {
        if (history.Count == 0)
        {
            return [];
        }

        var latestSeason = history.Max(m => m.Season);
        var known = history
            .Where(m => m.Season == latestSeason)
            .SelectMany(m => new[] { m.Home, m.Away })
            .ToHashSet(StringComparer.Ordinal);

        return upcoming
            .SelectMany(f => new[] { f.Home, f.Away })
            .Where(team => !known.Contains(team))
            .Distinct(StringComparer.Ordinal)
            .Select(team => $"Unknown team '{team}'; using promoted-team prior.")
            .ToList();
    }
}
