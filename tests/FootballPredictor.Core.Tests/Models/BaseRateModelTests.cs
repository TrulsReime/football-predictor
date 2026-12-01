using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Tests.Models;

public class BaseRateModelTests
{
    private static readonly DateOnly AsOf = new(2025, 8, 11);
    private static readonly Fixture AnyFixture = new(new DateOnly(2025, 8, 16), "A", "B");

    private static IEnumerable<Match> Results(int season, int home, int draw, int away)
    {
        var date = new DateOnly(season, 9, 1);
        return Enumerable.Repeat((2, 0), home)
            .Concat(Enumerable.Repeat((1, 1), draw))
            .Concat(Enumerable.Repeat((0, 2), away))
            .Select(score => new Match(date, season, "A", "B", score.Item1, score.Item2, null, null, null));
    }

    [Fact]
    public void BaseRate_UsesFrequencies()
    {
        var model = new BaseRateModel();

        model.Fit(Results(2024, home: 6, draw: 2, away: 2).ToList(), AsOf);
        var p = model.Predict(AnyFixture);

        Assert.Equal(0.6, p.Home, 10);
        Assert.Equal(0.2, p.Draw, 10);
        Assert.Equal(0.2, p.Away, 10);
    }

    [Fact]
    public void BaseRate_IgnoresOlderThanThreeSeasons()
    {
        var model = new BaseRateModel();
        var history = Results(2021, home: 0, draw: 0, away: 10).Concat(Results(2024, home: 6, draw: 2, away: 2)).ToList();

        model.Fit(history, AsOf);

        Assert.Equal(0.6, model.Predict(AnyFixture).Home, 10);
    }

    [Fact]
    public void BaseRate_EmptyHistory_IsUniform()
    {
        var model = new BaseRateModel();

        model.Fit([], AsOf);
        var p = model.Predict(AnyFixture);

        Assert.Equal(1 / 3.0, p.Home, 10);
        Assert.Equal(1 / 3.0, p.Draw, 10);
        Assert.Equal(1 / 3.0, p.Away, 10);
    }
}
