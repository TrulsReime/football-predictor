using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Features;
using FootballPredictor.Core.Models;
using FootballPredictor.Core.Tests.Models;

namespace FootballPredictor.Core.Tests.Features;

public class FeatureBuilderTests
{
    private static readonly EloParameters Elo = new(K: 20, HomeAdvantage: 60);
    private static readonly DixonColesParameters Dc = new(Xi: 0.002);

    private static Match M(int month, int day, string home, string away, int hg, int ag, int? hst, int? ast) =>
        new(new DateOnly(2025, month, day), 2025, home, away, hg, ag, hst, ast, null);

    [Fact]
    public void Form_UsesOnlyEarlierMatches()
    {
        var builder = new FeatureBuilder(Elo, Dc);
        builder.FitAt(
            [M(8, 10, "A", "X", 2, 0, 6, 1), M(8, 10, "B", "Y", 1, 1, 3, 3), M(8, 20, "A", "Y", 4, 0, 9, 0)],
            new DateOnly(2025, 8, 25));

        var f = builder.For(new Fixture(new DateOnly(2025, 8, 15), "A", "B"));

        Assert.Equal(2f, f.HomeGoalsFor5);
        Assert.Equal(0f, f.HomeGoalsAgainst5);
        Assert.Equal(6f, f.HomeSotFor5);
        Assert.Equal(1f, f.HomeSotAgainst5);
        Assert.Equal(1f, f.AwayGoalsFor5);
        Assert.Equal(3f, f.AwaySotAgainst5);
    }

    [Fact]
    public void Form_UsesLastFiveMatches()
    {
        var builder = new FeatureBuilder(Elo, Dc);
        int[] goals = [0, 1, 1, 1, 1, 1];
        builder.FitAt(
            goals.Select((g, i) => M(8, 1 + i, "A", "X", g, 0, 3, 3)).ToList(),
            new DateOnly(2025, 8, 11));

        var f = builder.For(new Fixture(new DateOnly(2025, 8, 16), "A", "X"));

        Assert.Equal(1f, f.HomeGoalsFor5);
    }

    [Fact]
    public void Form_NoHistory_IsNaN()
    {
        var builder = new FeatureBuilder(Elo, Dc);
        builder.FitAt([M(8, 10, "A", "X", 2, 0, 6, 1)], new DateOnly(2025, 8, 11));

        var f = builder.For(new Fixture(new DateOnly(2025, 8, 16), "Unknown", "A"));

        Assert.True(float.IsNaN(f.HomeGoalsFor5));
        Assert.True(float.IsNaN(f.HomeSotAgainst5));
        Assert.Equal(2f, f.AwayGoalsFor5);
    }

    [Fact]
    public void Form_MissingShots_IsNaN()
    {
        var builder = new FeatureBuilder(Elo, Dc);
        builder.FitAt([M(8, 10, "A", "X", 2, 0, null, null)], new DateOnly(2025, 8, 11));

        var f = builder.For(new Fixture(new DateOnly(2025, 8, 16), "A", "X"));

        Assert.Equal(2f, f.HomeGoalsFor5);
        Assert.True(float.IsNaN(f.HomeSotFor5));
    }

    [Fact]
    public void WalkForward_MatchesFitAtForSameWeek()
    {
        var matches = SyntheticLeague.StrongAndWeak(2023);

        var features = new FeatureBuilder(Elo, Dc).BuildWalkForward(matches, fromSeason: 2024);

        Assert.Equal(30, features.Count);
        Assert.All(features.Keys, m => Assert.Equal(2024, m.Season));

        var match = matches.Where(m => m.Season == 2024).ElementAt(10);
        var week = Weeks.StartOf(match.Date);
        var check = new FeatureBuilder(Elo, Dc);
        check.FitAt(matches.Where(m => m.Date < week).ToList(), week);
        Assert.Equal(check.For(new Fixture(match.Date, match.Home, match.Away)), features[match]);
    }
}
