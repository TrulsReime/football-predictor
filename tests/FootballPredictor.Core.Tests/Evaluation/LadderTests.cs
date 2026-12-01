using FootballPredictor.Core.Evaluation;

namespace FootballPredictor.Core.Tests.Evaluation;

public class LadderTests
{
    [Fact]
    public void Ladder_KeepsOnlyImprovements()
    {
        var (kept, selected) = Ladder.Select(
            [("BaseRate", 0.22), ("Elo", 0.21), ("DixonColes", 0.215), ("GradientBoosting", 0.205)]);

        Assert.Equal(new[] { true, true, false, true }, kept);
        Assert.Equal("GradientBoosting", selected);
    }

    [Fact]
    public void Ladder_FirstModelAlwaysKept()
    {
        var (kept, selected) = Ladder.Select([("BaseRate", 0.3)]);

        Assert.Equal(new[] { true }, kept);
        Assert.Equal("BaseRate", selected);
    }

    [Fact]
    public void Ladder_TieIsNotAnImprovement()
    {
        var (kept, selected) = Ladder.Select([("BaseRate", 0.2), ("Elo", 0.2)]);

        Assert.Equal(new[] { true, false }, kept);
        Assert.Equal("BaseRate", selected);
    }
}
