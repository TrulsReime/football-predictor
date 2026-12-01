using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;

namespace FootballPredictor.Core.Tests.Evaluation;

public class ScoringTests
{
    private static readonly Probabilities P = new(0.5, 0.3, 0.2);

    [Fact]
    public void LogLoss_Home()
    {
        Assert.Equal(0.693147, ScoringRules.LogLoss(P, Outcome.Home), 6);
    }

    [Fact]
    public void LogLoss_ZeroProbability_IsFinite()
    {
        var loss = ScoringRules.LogLoss(new Probabilities(1, 0, 0), Outcome.Away);

        Assert.True(double.IsFinite(loss));
        Assert.True(loss > 30);
    }

    [Fact]
    public void Brier_Home()
    {
        Assert.Equal(0.38, ScoringRules.Brier(P, Outcome.Home), 10);
    }

    [Theory]
    [InlineData(Outcome.Home, 0.145)]
    [InlineData(Outcome.Draw, 0.145)]
    [InlineData(Outcome.Away, 0.445)]
    public void Rps(Outcome actual, double expected)
    {
        Assert.Equal(expected, ScoringRules.Rps(P, actual), 10);
    }

    [Fact]
    public void Odds_RemovesMargin()
    {
        var p = OddsConverter.ToProbabilities(new ClosingOdds(1.9, 3.8, 3.8));

        Assert.Equal(0.5, p.Home, 9);
        Assert.Equal(0.25, p.Draw, 9);
        Assert.Equal(0.25, p.Away, 9);
    }

    [Fact]
    public void Calibration_BinsAndObservedRate()
    {
        var rows = new[]
        {
            (new Probabilities(0.95, 0.03, 0.02), Outcome.Home),
            (new Probabilities(0.05, 0.15, 0.80), Outcome.Away),
        };

        var bins = Calibration.Build(rows);

        var high = Assert.Single(bins, b => b.Outcome == Outcome.Home && b.BinLow > 0.85);
        Assert.Equal(0.9, high.BinLow, 10);
        Assert.Equal(1.0, high.BinHigh, 10);
        Assert.Equal(0.95, high.MeanPredicted, 10);
        Assert.Equal(1.0, high.Observed, 10);
        Assert.Equal(1, high.Count);

        var low = Assert.Single(bins, b => b.Outcome == Outcome.Home && b.BinLow < 0.05);
        Assert.Equal(0.05, low.MeanPredicted, 10);
        Assert.Equal(0.0, low.Observed, 10);
    }

    [Fact]
    public void Calibration_ProbabilityOneGoesInLastBin()
    {
        var bins = Calibration.Build([(new Probabilities(1, 0, 0), Outcome.Home)]);

        var home = Assert.Single(bins, b => b.Outcome == Outcome.Home);
        Assert.Equal(0.9, home.BinLow, 10);
    }

    [Fact]
    public void Calibration_OmitsEmptyBins()
    {
        var bins = Calibration.Build([(new Probabilities(0.5, 0.3, 0.2), Outcome.Draw)]);

        Assert.Equal(3, bins.Count);
    }
}
