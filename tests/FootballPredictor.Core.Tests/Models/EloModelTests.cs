using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;
using static FootballPredictor.Core.Tests.Models.SyntheticLeague;

namespace FootballPredictor.Core.Tests.Models;

public class EloModelTests
{
    private static readonly DateOnly August17 = new(2024, 8, 17);

    [Fact]
    public void HomeWin_BetweenEqualTeams_MovesTenPoints()
    {
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 0));

        model.Fit([Result(August17, "A", "B", 1, 0)], new DateOnly(2024, 8, 19));

        Assert.Equal(1510, model.Ratings["A"], 9);
        Assert.Equal(1490, model.Ratings["B"], 9);
    }

    [Fact]
    public void Draw_WithHomeAdvantage_LowersHomeRating()
    {
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 100));

        model.Fit([Result(August17, "A", "B", 1, 1)], new DateOnly(2024, 8, 19));

        Assert.True(model.Ratings["A"] < 1500);
        Assert.Equal(1500 - model.Ratings["A"], model.Ratings["B"] - 1500, 9);
    }

    [Fact]
    public void LaterNewTeam_StartsAtMeanOfThreeLowest()
    {
        // After 2024/25 the ratings are 1510, 1510, 1510, 1490, 1490, 1490, so a newcomer starts at 1490.
        // A draw between two 1490 teams without home advantage changes nothing.
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 0));
        List<Match> history =
        [
            Result(August17, "A", "B", 1, 0),
            Result(August17, "C", "D", 1, 0),
            Result(August17, "G", "F", 1, 0),
            Result(new DateOnly(2025, 8, 16), "New", "B", 0, 0),
        ];

        model.Fit(history, new DateOnly(2025, 8, 18));

        Assert.Equal(1490, model.Ratings["New"], 9);
    }

    [Fact]
    public void NewTeam_StartsFromLastSeasonsWeakestTeams()
    {
        // "Old" collapses in 2022/23 and never plays again, so its low rating stays frozen.
        // B, C and D draw every match and stay at 1500. A newcomer in 2024/25 should start
        // from the weakest teams of 2023/24 (all 1500), not from Old's stale rating.
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 0));
        var history = new List<Match>();
        for (var i = 0; i < 10; i++)
        {
            history.Add(Result(new DateOnly(2022, 8, 13).AddDays(i), "A", "Old", 3, 0));
        }

        foreach (var year in new[] { 2022, 2023 })
        {
            history.Add(Result(new DateOnly(year, 9, 1), "B", "C", 0, 0));
            history.Add(Result(new DateOnly(year, 9, 8), "C", "D", 0, 0));
            history.Add(Result(new DateOnly(year, 9, 15), "D", "B", 0, 0));
        }

        model.Fit(history, new DateOnly(2024, 8, 12));

        Assert.Equal(0, model.RatingDifference(new Fixture(new DateOnly(2024, 8, 17), "Newcomer", "B")), 9);
    }

    [Fact]
    public void RatingDifference_IncludesHomeAdvantage()
    {
        var model = new EloModel(new EloParameters(K: 0, HomeAdvantage: 60));

        model.Fit([Result(August17, "A", "B", 3, 0)], new DateOnly(2024, 8, 19));

        Assert.Equal(60, model.RatingDifference(new Fixture(new DateOnly(2024, 8, 24), "A", "B")), 9);
    }

    [Fact]
    public void StrongTeam_FavouredOverWeak()
    {
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 60));
        var date = new DateOnly(2025, 8, 16);

        model.Fit(StrongAndWeak(2023), new DateOnly(2025, 8, 11));
        var strongAtHome = model.Predict(new Fixture(date, "Strong", "Weak"));
        var weakAtHome = model.Predict(new Fixture(date, "Weak", "Strong"));

        Assert.True(strongAtHome.Home > strongAtHome.Away);
        Assert.True(weakAtHome.Away > weakAtHome.Home);
        Assert.Equal(1.0, strongAtHome.Home + strongAtHome.Draw + strongAtHome.Away, 6);
    }

    [Fact]
    public void UnknownTeam_DoesNotThrow()
    {
        var model = new EloModel(new EloParameters(K: 20, HomeAdvantage: 60));

        model.Fit(StrongAndWeak(2023), new DateOnly(2025, 8, 11));
        var p = model.Predict(new Fixture(new DateOnly(2025, 8, 16), "Newcomer", "Strong"));

        Assert.True(p.Away > p.Home);
    }
}
