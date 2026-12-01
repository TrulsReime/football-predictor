using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Features;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Evaluation;

/// <summary>
/// Tunes the models on the validation seasons, picks one with the ladder, and scores every model
/// and the closing odds on the test seasons.
/// </summary>
public static class Backtest
{
    public const string League = "Premier League";
    public const string BenchmarkName = "ClosingOdds";

    public static IReadOnlyList<double> EloK { get; } = [10, 15, 20, 25, 30];

    public static IReadOnlyList<double> EloHomeAdvantage { get; } = [40, 60, 80, 100];

    public static IReadOnlyList<double> DixonColesXi { get; } = [0, 0.001, 0.002, 0.004];

    public static (BacktestReport Report, ModelConfig Config) Run(
        IReadOnlyList<Match> matches, BacktestSettings settings, DateTimeOffset now)
    {
        var validation = settings.ValidationSeasons;

        var elo = EloK
            .SelectMany(k => EloHomeAdvantage.Select(h => new EloParameters(k, h)))
            .MinBy(p => MeanRps(WalkForward.Run(matches, new EloModel(p), validation)))!;
        var dixonColes = DixonColesXi
            .Select(xi => new DixonColesParameters(xi))
            .MinBy(p => MeanRps(WalkForward.Run(matches, new DixonColesModel(p), validation)))!;

        // Features are computed once, walk-forward, and shared by every gradient boosting run.
        var features = new FeatureBuilder(elo, dixonColes).BuildWalkForward(matches, settings.FeatureFromSeason);

        // In ladder order: each one has to beat the last one kept.
        Func<IMatchModel>[] ladder =
        [
            () => new BaseRateModel(),
            () => new EloModel(elo),
            () => new DixonColesModel(dixonColes),
            () => new GradientBoostingModel(new FeatureBuilder(elo, dixonColes), features),
        ];

        var validationRps = ladder
            .Select(create =>
            {
                var model = create();
                return (model.Name, Rps: MeanRps(WalkForward.Run(matches, model, validation)));
            })
            .ToList();
        var (kept, selected) = Ladder.Select(validationRps);

        // Every model and the benchmark are scored on the same matches: test matches with closing odds.
        var testMatches = matches.Where(m => settings.TestSeasons.Contains(m.Season)).ToList();
        var benchmarkRows = testMatches
            .Where(m => m.Odds is not null)
            .Select(m => (OddsConverter.ToProbabilities(m.Odds!), m.Outcome))
            .ToList();

        var scores = ladder
            .Select((create, i) =>
            {
                var model = create();
                var rows = WalkForward.Run(matches, model, settings.TestSeasons)
                    .Where(r => r.Match.Odds is not null)
                    .Select(r => (r.Probabilities, r.Match.Outcome))
                    .ToList();
                return Score(model.Name, rows, validationRps[i].Rps, kept[i]);
            })
            .ToList();

        var report = new BacktestReport(
            now,
            League,
            Labels(validation),
            Labels(settings.TestSeasons),
            selected,
            benchmarkRows.Count,
            testMatches.Count - benchmarkRows.Count,
            scores,
            Score(BenchmarkName, benchmarkRows, validationRps: null, kept: true));

        return (report, new ModelConfig(selected, elo, dixonColes, settings.FeatureFromSeason));
    }

    private static double MeanRps(IReadOnlyList<PredictionRecord> records) =>
        records.Count == 0
            ? double.PositiveInfinity
            : records.Average(r => ScoringRules.Rps(r.Probabilities, r.Match.Outcome));

    private static ModelScore Score(
        string name, List<(Probabilities P, Outcome Actual)> rows, double? validationRps, bool kept)
    {
        if (rows.Count == 0)
        {
            return new ModelScore(name, 0, double.NaN, double.NaN, double.NaN, validationRps, kept, []);
        }

        return new ModelScore(
            name,
            rows.Count,
            rows.Average(r => ScoringRules.LogLoss(r.P, r.Actual)),
            rows.Average(r => ScoringRules.Brier(r.P, r.Actual)),
            rows.Average(r => ScoringRules.Rps(r.P, r.Actual)),
            validationRps,
            kept,
            Calibration.Build(rows));
    }

    private static List<string> Labels(IReadOnlySet<int> seasons) => seasons.Order().Select(Season.Label).ToList();
}
