using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Features;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms;

namespace FootballPredictor.Core.Models;

/// <summary>
/// LightGBM on pre-match features. Trained once a season on every earlier match that has features,
/// while the feature builder is refitted every time so predictions use the latest results.
/// </summary>
public sealed class GradientBoostingModel(FeatureBuilder builder, IReadOnlyDictionary<Match, MatchFeatures> trainingFeatures)
    : IMatchModel
{
    private const int FeatureCount = 14;

    private readonly MLContext _ml = new(seed: 1);
    private PredictionEngine<Row, Score>? _engine;
    private Probabilities _fallback = new(1 / 3.0, 1 / 3.0, 1 / 3.0);
    private int? _trainedSeason;

    public string Name => "GradientBoosting";

    public int TrainCount { get; private set; }

    public void Fit(IReadOnlyList<Match> history, DateOnly asOf)
    {
        builder.FitAt(history, asOf);

        var season = Season.Of(asOf);
        if (_trainedSeason == season)
        {
            return;
        }

        _trainedSeason = season;
        TrainCount++;

        var rows = trainingFeatures
            .Where(entry => entry.Key.Date < asOf)
            .Select(entry => new Row { Features = Vector(entry.Value), Label = (uint)entry.Key.Outcome })
            .ToList();

        if (rows.Select(r => r.Label).Distinct().Count() < 3)
        {
            // Too little history to learn from; fall back to the observed frequencies.
            _engine = null;
            _fallback = Frequencies(rows);
            return;
        }

        var pipeline = _ml.Transforms.Conversion
            .MapValueToKey(nameof(Row.Label), keyOrdinality: ValueToKeyMappingEstimator.KeyOrdinality.ByValue)
            .Append(_ml.MulticlassClassification.Trainers.LightGbm(
                labelColumnName: nameof(Row.Label),
                featureColumnName: nameof(Row.Features),
                numberOfLeaves: 15,
                minimumExampleCountPerLeaf: 50,
                learningRate: 0.05,
                numberOfIterations: 200));

        // Keys are ordered by label value, so Score[0..2] is home, draw, away.
        var model = pipeline.Fit(_ml.Data.LoadFromEnumerable(rows));
        _engine = _ml.Model.CreatePredictionEngine<Row, Score>(model);
    }

    public Probabilities Predict(Fixture fixture)
    {
        if (_engine is null)
        {
            return _fallback;
        }

        var score = _engine.Predict(new Row { Features = Vector(builder.For(fixture)) }).Values;
        double total = score[0] + score[1] + score[2];
        return new Probabilities(score[0] / total, score[1] / total, score[2] / total);
    }

    private static float[] Vector(MatchFeatures f) =>
    [
        f.EloDiff, f.DcHome, f.DcDraw, f.DcAway, f.DcExpHome, f.DcExpAway,
        f.HomeGoalsFor5, f.HomeGoalsAgainst5, f.HomeSotFor5, f.HomeSotAgainst5,
        f.AwayGoalsFor5, f.AwayGoalsAgainst5, f.AwaySotFor5, f.AwaySotAgainst5,
    ];

    private static Probabilities Frequencies(List<Row> rows)
    {
        if (rows.Count == 0)
        {
            return new Probabilities(1 / 3.0, 1 / 3.0, 1 / 3.0);
        }

        double total = rows.Count;
        return new Probabilities(
            rows.Count(r => r.Label == 0) / total,
            rows.Count(r => r.Label == 1) / total,
            rows.Count(r => r.Label == 2) / total);
    }

    private sealed class Row
    {
        [VectorType(FeatureCount)]
        public float[] Features { get; set; } = [];

        public uint Label { get; set; }
    }

    private sealed class Score
    {
        [ColumnName("Score")]
        public float[] Values { get; set; } = [];
    }
}
