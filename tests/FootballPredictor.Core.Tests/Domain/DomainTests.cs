using System.Globalization;
using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Tests.Domain;

public class DomainTests
{
    private static DateOnly D(string isoDate) =>
        DateOnly.ParseExact(isoDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Match MatchWith(int homeGoals, int awayGoals) =>
        new(D("2025-08-16"), 2025, "Arsenal", "Chelsea", homeGoals, awayGoals, null, null, null);

    [Theory]
    [InlineData(2, 1, Outcome.Home)]
    [InlineData(1, 1, Outcome.Draw)]
    [InlineData(0, 3, Outcome.Away)]
    public void Match_Outcome_FollowsGoals(int homeGoals, int awayGoals, Outcome expected)
    {
        Assert.Equal(expected, MatchWith(homeGoals, awayGoals).Outcome);
    }

    [Theory]
    [InlineData("2025-08-16", 2025)]
    [InlineData("2026-05-24", 2025)]
    [InlineData("2026-07-01", 2026)]
    public void Season_Of_StartsInJuly(string date, int expected)
    {
        Assert.Equal(expected, Season.Of(D(date)));
    }

    [Theory]
    [InlineData(2025, "2526")]
    [InlineData(2000, "0001")]
    [InlineData(2009, "0910")]
    public void Season_Code(int startYear, string expected)
    {
        Assert.Equal(expected, Season.Code(startYear));
    }

    [Fact]
    public void Season_Label()
    {
        Assert.Equal("2025/26", Season.Label(2025));
    }

    [Theory]
    [InlineData("2026-12-06", "2026-11-30")]
    [InlineData("2026-11-30", "2026-11-30")]
    public void Weeks_StartOf_ReturnsMonday(string date, string expected)
    {
        Assert.Equal(D(expected), Weeks.StartOf(D(date)));
    }

    [Fact]
    public void Probabilities_RejectsBadSum()
    {
        Assert.Throws<ArgumentException>(() => new Probabilities(0.5, 0.5, 0.5));
    }

    [Fact]
    public void Probabilities_For_ReturnsValueForOutcome()
    {
        var p = new Probabilities(0.5, 0.3, 0.2);
        Assert.Equal(0.3, p.For(Outcome.Draw));
    }
}
