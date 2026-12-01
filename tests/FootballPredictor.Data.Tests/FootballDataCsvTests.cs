using FootballPredictor.Core.Domain;
using FootballPredictor.Data;

namespace FootballPredictor.Data.Tests;

public class FootballDataCsvTests
{
    private static StreamReader Open(string fileName) =>
        new(Path.Combine(AppContext.BaseDirectory, "TestData", fileName));

    private static IReadOnlyList<Match> Results(string fileName)
    {
        using var reader = Open(fileName);
        return FootballDataCsv.ParseResults(reader);
    }

    [Fact]
    public void ParseResults_ReadsTwoDigitYearDates()
    {
        var matches = Results("E0_1718_sample.csv");

        Assert.Equal(3, matches.Count);
        var first = matches[0];
        Assert.Equal(new DateOnly(2017, 8, 11), first.Date);
        Assert.Equal(2017, first.Season);
        Assert.Equal("Arsenal", first.Home);
        Assert.Equal("Leicester", first.Away);
        Assert.Equal(4, first.HomeGoals);
        Assert.Equal(3, first.AwayGoals);
        Assert.Equal(10, first.HomeShotsOnTarget);
        Assert.Equal(3, first.AwayShotsOnTarget);
        Assert.Equal(new ClosingOdds(1.49, 4.73, 7.25), first.Odds);
    }

    [Fact]
    public void ParseResults_ReadsFourDigitYearDates()
    {
        var first = Results("E0_2526_sample.csv")[0];

        Assert.Equal(new DateOnly(2025, 8, 15), first.Date);
        Assert.Equal(2025, first.Season);
        Assert.Equal(new ClosingOdds(1.28, 6.20, 10.00), first.Odds);
    }

    [Fact]
    public void ParseResults_SkipsBlankAndUnplayedRows()
    {
        var matches = Results("E0_2526_sample.csv");

        Assert.Equal(3, matches.Count);
        Assert.DoesNotContain(matches, m => m.Home == "Brighton");
    }

    [Fact]
    public void ParseResults_FallsBackToAverageClosingOdds()
    {
        var villa = Results("E0_2526_sample.csv").Single(m => m.Home == "Aston Villa");

        Assert.Equal(new ClosingOdds(2.30, 3.40, 3.10), villa.Odds);
    }

    [Fact]
    public void ParseResults_OddsNullWhenMissingOrInvalid()
    {
        var watford = Results("E0_1718_sample.csv").Single(m => m.Home == "Watford");
        var sunderland = Results("E0_2526_sample.csv").Single(m => m.Home == "Sunderland");

        Assert.Null(watford.Odds);
        Assert.Null(sunderland.Odds);
    }

    [Fact]
    public void ParseResults_TrimsTeamNames()
    {
        var matches = Results("E0_1718_sample.csv");

        Assert.Contains(matches, m => m.Home == "Man United");
    }

    [Fact]
    public void ParseFixtures_FiltersDivisionAndTrims()
    {
        using var reader = Open("fixtures_sample.csv");

        var fixtures = FootballDataCsv.ParseFixtures(reader, "E0");

        Assert.Equal(
            new[]
            {
                new Fixture(new DateOnly(2026, 12, 5), "Arsenal", "Chelsea"),
                new Fixture(new DateOnly(2026, 12, 6), "Leeds", "Everton"),
            },
            fixtures);
    }
}
