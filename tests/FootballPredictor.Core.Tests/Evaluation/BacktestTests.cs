using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Core.Tests.Models;

namespace FootballPredictor.Core.Tests.Evaluation;

public class BacktestTests
{
    private static readonly BacktestSettings Settings = new(
        new HashSet<int> { 2002 }, new HashSet<int> { 2003 }, FeatureFromSeason: 2001);

    // Seasons 2000/01 to 2003/04, 90 matches each. Two test-season matches have no odds.
    private static readonly Lazy<(BacktestReport Report, ModelConfig Config)> Result = new(() =>
    {
        var matches = SyntheticLeague.Seasons(2000, 4, seed: 7);
        var firstTestMatch = matches.FindIndex(m => m.Season == 2003);
        matches[firstTestMatch] = matches[firstTestMatch] with { Odds = null };
        matches[firstTestMatch + 1] = matches[firstTestMatch + 1] with { Odds = null };
        return Backtest.Run(matches, Settings, DateTimeOffset.UnixEpoch);
    });

    [Fact]
    public void Backtest_ScoresAllOnSameOddsSubset()
    {
        var report = Result.Value.Report;

        Assert.Equal(2, report.ExcludedWithoutOdds);
        Assert.Equal(88, report.Matches);
        Assert.All(report.Models, m => Assert.Equal(88, m.Matches));
        Assert.Equal(88, report.Benchmark.Matches);
    }

    [Fact]
    public void Backtest_ReportsFourModelsInLadderOrder()
    {
        var report = Result.Value.Report;

        Assert.Equal(new[] { "BaseRate", "Elo", "DixonColes", "GradientBoosting" }, report.Models.Select(m => m.Name));
        Assert.All(report.Models, m => Assert.NotNull(m.ValidationRps));
        Assert.Equal(report.Models.Last(m => m.Kept).Name, report.SelectedModel);
    }

    [Fact]
    public void Backtest_ConfigMatchesSelection()
    {
        var (report, config) = Result.Value;

        Assert.Equal(report.SelectedModel, config.SelectedModel);
        Assert.Equal(2001, config.FeatureFromSeason);
        Assert.Contains(config.Elo.K, new[] { 10.0, 15, 20, 25, 30 });
        Assert.Contains(config.DixonColes.Xi, new[] { 0, 0.001, 0.002, 0.004 });
    }

    [Fact]
    public void Backtest_UsesSeasonLabels()
    {
        var report = Result.Value.Report;

        Assert.Equal("Premier League", report.League);
        Assert.Equal(new[] { "2002/03" }, report.ValidationSeasons);
        Assert.Equal(new[] { "2003/04" }, report.TestSeasons);
    }
}
