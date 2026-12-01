using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Tests.Evaluation;

public class WalkForwardTests
{
    private sealed class SpyModel : IMatchModel
    {
        private DateOnly _asOf;

        public string Name => "Spy";

        public List<(DateOnly AsOf, DateOnly? LatestInHistory)> Fits { get; } = [];

        public List<(DateOnly AsOf, DateOnly Predicted)> Predictions { get; } = [];

        public void Fit(IReadOnlyList<Match> history, DateOnly asOf)
        {
            _asOf = asOf;
            Fits.Add((asOf, history.Count == 0 ? null : history.Max(m => m.Date)));
        }

        public Probabilities Predict(Fixture fixture)
        {
            Predictions.Add((_asOf, fixture.Date));
            return new Probabilities(1 / 3.0, 1 / 3.0, 1 / 3.0);
        }
    }

    private static Match M(int year, int month, int day) =>
        new(new DateOnly(year, month, day), Season.Of(new DateOnly(year, month, day)), "A", "B", 1, 0, null, null, null);

    // One match in 2024/25, then four 2025/26 matches spread over three weeks
    // (weeks starting Monday 11, 18 and 25 August 2025).
    private static readonly Match[] Matches =
    [
        M(2024, 9, 14), M(2025, 8, 16), M(2025, 8, 17), M(2025, 8, 23), M(2025, 8, 30),
    ];

    [Fact]
    public void Run_NeverFitsOnSameWeekOrLater()
    {
        var spy = new SpyModel();

        WalkForward.Run(Matches, spy, new HashSet<int> { 2025 });

        Assert.All(spy.Fits, fit => Assert.True(fit.LatestInHistory is null || fit.LatestInHistory < fit.AsOf));
        Assert.All(spy.Predictions, p => Assert.True(p.Predicted >= p.AsOf && p.Predicted < p.AsOf.AddDays(7)));
        Assert.Equal(new DateOnly(2025, 8, 23), spy.Fits[^1].LatestInHistory);
    }

    [Fact]
    public void Run_FitsOncePerWeek()
    {
        var spy = new SpyModel();

        WalkForward.Run(Matches, spy, new HashSet<int> { 2025 });

        Assert.Equal(
            new[] { new DateOnly(2025, 8, 11), new DateOnly(2025, 8, 18), new DateOnly(2025, 8, 25) },
            spy.Fits.Select(f => f.AsOf));
    }

    [Fact]
    public void Run_OnlyPredictsRequestedSeasons()
    {
        var records = WalkForward.Run(Matches, new SpyModel(), new HashSet<int> { 2025 });

        Assert.Equal(4, records.Count);
        Assert.All(records, r => Assert.Equal(2025, r.Match.Season));
        Assert.All(records, r => Assert.Equal("Spy", r.Model));
    }
}
