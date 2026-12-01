using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Features;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Tests.Models;

public class GradientBoostingModelTests
{
    private static readonly EloParameters Elo = new(K: 20, HomeAdvantage: 60);
    private static readonly DixonColesParameters Dc = new(Xi: 0.002);

    // About three seasons, a match every second day: 90 % home wins, 5 % draws, 5 % away wins.
    private static readonly Lazy<List<Match>> League = new(() =>
    {
        string[] teams = ["A", "B", "C", "D", "E", "F"];
        var matches = new List<Match>();
        var date = new DateOnly(2022, 8, 1);
        for (var i = 0; i < 600; i++)
        {
            var home = teams[i % 6];
            var away = teams[(i % 6 + 1 + (i / 6) % 5) % 6];
            var (hg, ag) = (i % 20) switch
            {
                0 => (1, 1),
                1 => (0, 1),
                _ => (2, 0),
            };
            matches.Add(new Match(date, Season.Of(date), home, away, hg, ag, 5, 2, null));
            date = date.AddDays(2);
        }

        return matches;
    });

    private static readonly Lazy<IReadOnlyDictionary<Match, MatchFeatures>> Features =
        new(() => new FeatureBuilder(Elo, Dc).BuildWalkForward(League.Value, fromSeason: 2023));

    private static List<Match> Before(DateOnly asOf) => League.Value.Where(m => m.Date < asOf).ToList();

    [Fact]
    public void Gbm_SkewedHomeData_FavoursHome()
    {
        var model = new GradientBoostingModel(new FeatureBuilder(Elo, Dc), Features.Value);
        var asOf = new DateOnly(2025, 8, 11);

        model.Fit(Before(asOf), asOf);
        var p = model.Predict(new Fixture(new DateOnly(2025, 8, 16), "A", "B"));

        Assert.True(p.Home > p.Draw && p.Home > p.Away);
        Assert.Equal(1.0, p.Home + p.Draw + p.Away, 6);
    }

    [Fact]
    public void Gbm_RetrainsOncePerSeason()
    {
        var model = new GradientBoostingModel(new FeatureBuilder(Elo, Dc), Features.Value);

        foreach (var asOf in new DateOnly[] { new(2025, 5, 5), new(2025, 5, 12), new(2025, 8, 11), new(2025, 8, 18) })
        {
            model.Fit(Before(asOf), asOf);
        }

        Assert.Equal(2, model.TrainCount);
    }
}
