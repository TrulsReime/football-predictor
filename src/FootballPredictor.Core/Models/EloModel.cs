using FootballPredictor.Core.Domain;
using Microsoft.ML;
using Microsoft.ML.Transforms;

namespace FootballPredictor.Core.Models;

public sealed record EloParameters(double K, double HomeAdvantage);

/// <summary>Elo ratings, turned into home, draw and away probabilities by a multinomial logistic regression.</summary>
public sealed class EloModel(EloParameters parameters) : IMatchModel
{
    private const double InitialRating = 1500;
    private const int MinimumMappingRows = 20;
    private const double DefaultDrawShare = 0.25;

    private readonly Dictionary<string, double> _ratings = new(StringComparer.Ordinal);
    private readonly SortedDictionary<int, HashSet<string>> _teamsBySeason = new();
    private readonly MLContext _ml = new(seed: 1);
    private PredictionEngine<MappingRow, MappingScore>? _mapping;
    private int? _mappingSeason;
    private double _drawShare = DefaultDrawShare;

    public string Name => "Elo";

    public IReadOnlyDictionary<string, double> Ratings => _ratings;

    /// <summary>Home rating plus home advantage minus away rating.</summary>
    public double RatingDifference(Fixture fixture) =>
        CurrentRating(fixture.Home) + parameters.HomeAdvantage - CurrentRating(fixture.Away);

    private int? LatestSeason => _teamsBySeason.Count > 0 ? _teamsBySeason.Keys.Last() : null;

    public void Fit(IReadOnlyList<Match> history, DateOnly asOf)
    {
        _ratings.Clear();
        _teamsBySeason.Clear();
        var ordered = history.OrderBy(m => m.Date).ToList();
        var firstSeason = ordered.Count > 0 ? ordered[0].Season : Season.Of(asOf);
        var mappingRows = new List<MappingRow>();

        foreach (var match in ordered)
        {
            var inFirstSeason = match.Season == firstSeason;
            var previousSeason = _teamsBySeason.Keys.Where(s => s < match.Season).Select(s => (int?)s).LastOrDefault();
            var home = RatingOrStart(match.Home, inFirstSeason, previousSeason);
            var away = RatingOrStart(match.Away, inFirstSeason, previousSeason);
            if (!_teamsBySeason.TryGetValue(match.Season, out var teams))
            {
                teams = new HashSet<string>(StringComparer.Ordinal);
                _teamsBySeason[match.Season] = teams;
            }

            teams.Add(match.Home);
            teams.Add(match.Away);
            var difference = home + parameters.HomeAdvantage - away;

            // The first season is a warm-up: ratings are not settled yet.
            if (!inFirstSeason)
            {
                mappingRows.Add(new MappingRow { Difference = (float)(difference / 400), Label = (uint)match.Outcome });
            }

            var actual = match.Outcome switch
            {
                Outcome.Home => 1.0,
                Outcome.Draw => 0.5,
                _ => 0.0,
            };
            var change = parameters.K * (actual - ExpectedHomeScore(difference));
            _ratings[match.Home] = home + change;
            _ratings[match.Away] = away - change;
        }

        // The mapping from rating difference to probabilities changes slowly, so it is refitted once a season.
        var season = Season.Of(asOf);
        if (_mappingSeason != season)
        {
            FitMapping(mappingRows, ordered);
            _mappingSeason = season;
        }
    }

    public Probabilities Predict(Fixture fixture)
    {
        var difference = RatingDifference(fixture);
        if (_mapping is null)
        {
            // Not enough history for the regression: split the expected score around the draw share.
            var expected = ExpectedHomeScore(difference);
            return new Probabilities((1 - _drawShare) * expected, _drawShare, (1 - _drawShare) * (1 - expected));
        }

        var score = _mapping.Predict(new MappingRow { Difference = (float)(difference / 400) }).Score;
        double total = score[0] + score[1] + score[2];
        return new Probabilities(score[0] / total, score[1] / total, score[2] / total);
    }

    private static double ExpectedHomeScore(double difference) => 1.0 / (1.0 + Math.Pow(10, -difference / 400));

    private double CurrentRating(string team) =>
        _ratings.TryGetValue(team, out var rating) ? rating : StartingRating(inFirstSeason: false, LatestSeason);

    private double RatingOrStart(string team, bool inFirstSeason, int? referenceSeason)
    {
        if (!_ratings.TryGetValue(team, out var rating))
        {
            rating = StartingRating(inFirstSeason, referenceSeason);
            _ratings[team] = rating;
        }

        return rating;
    }

    // A team that joins after the first season is usually promoted, so it starts at the mean of the
    // three weakest teams of the reference season. Teams that left the league long ago keep a frozen
    // rating and must not count, so all rated teams are only used when that season is too small.
    private double StartingRating(bool inFirstSeason, int? referenceSeason)
    {
        if (inFirstSeason || _ratings.Count < 3)
        {
            return InitialRating;
        }

        var pool = referenceSeason is int season && _teamsBySeason.TryGetValue(season, out var teams) && teams.Count >= 3
            ? teams.Select(t => _ratings[t])
            : _ratings.Values;
        return pool.OrderBy(r => r).Take(3).Average();
    }

    private void FitMapping(List<MappingRow> rows, List<Match> history)
    {
        _drawShare = history.Count > 0 ? history.Count(m => m.Outcome == Outcome.Draw) / (double)history.Count : DefaultDrawShare;

        var outcomesSeen = rows.Select(r => r.Label).Distinct().Count();
        if (rows.Count < MinimumMappingRows || outcomesSeen < 3)
        {
            _mapping = null;
            return;
        }

        var data = _ml.Data.LoadFromEnumerable(rows);
        var pipeline = _ml.Transforms.Conversion
            .MapValueToKey(nameof(MappingRow.Label), keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(_ml.Transforms.Concatenate("Features", nameof(MappingRow.Difference)))
            .Append(_ml.MulticlassClassification.Trainers.LbfgsMaximumEntropy());

        // Keys are ordered by label value, so Score[0..2] is home, draw, away.
        _mapping = _ml.Model.CreatePredictionEngine<MappingRow, MappingScore>(pipeline.Fit(data));
    }

    private sealed class MappingRow
    {
        public float Difference { get; set; }

        public uint Label { get; set; }
    }

    private sealed class MappingScore
    {
        public float[] Score { get; set; } = [];
    }
}
