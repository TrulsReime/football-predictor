using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;
using static FootballPredictor.Core.Tests.Models.SyntheticLeague;

namespace FootballPredictor.Core.Tests.Models;

public class DixonColesModelTests
{
    private const double TrueHomeFactor = 1.3;

    // Attack and defensive weakness per team. Mean attack is 1, matching the model's scaling.
    private static readonly Dictionary<string, (double Attack, double Weakness)> Teams = new()
    {
        ["T1"] = (1.4, 0.7),
        ["T2"] = (1.2, 0.9),
        ["T3"] = (1.0, 1.0),
        ["T4"] = (1.0, 1.0),
        ["T5"] = (0.8, 1.1),
        ["T6"] = (0.6, 1.3),
    };

    private static readonly DateOnly Start = new(2024, 8, 1);

    // 2000 matches, ten a day, so they span 200 days.
    private static readonly DateOnly AfterLeague = Start.AddDays(201);

    private static DixonColesModel FitSyntheticLeague()
    {
        var model = new DixonColesModel(new DixonColesParameters(Xi: 0));
        model.Fit(Generate(Teams, TrueHomeFactor, 2000, Start, seed: 42), AfterLeague);
        return model;
    }

    [Fact]
    public void RecoversKnownParameters()
    {
        var model = FitSyntheticLeague();

        Assert.InRange(model.HomeFactor, TrueHomeFactor - 0.1, TrueHomeFactor + 0.1);
        foreach (var (home, h) in Teams)
        {
            foreach (var (away, a) in Teams.Where(t => t.Key != home))
            {
                var (expectedHome, expectedAway) = model.ExpectedGoals(new Fixture(AfterLeague, home, away));
                var trueHome = h.Attack * a.Weakness * TrueHomeFactor;
                var trueAway = a.Attack * h.Weakness;
                Assert.InRange(expectedHome / trueHome, 0.85, 1.15);
                Assert.InRange(expectedAway / trueAway, 0.85, 1.15);
            }
        }
    }

    [Fact]
    public void NoHomeAdvantage_GivesSymmetricForecast()
    {
        var day = new DateOnly(2025, 8, 1);
        List<Match> mirrored =
        [
            Result(day, "A", "B", 1, 1), Result(day.AddDays(7), "B", "A", 1, 1),
            Result(day.AddDays(14), "A", "B", 2, 0), Result(day.AddDays(21), "B", "A", 2, 0),
            Result(day.AddDays(28), "A", "B", 0, 2), Result(day.AddDays(35), "B", "A", 0, 2),
        ];
        var model = new DixonColesModel(new DixonColesParameters(Xi: 0));

        model.Fit(mirrored, day.AddDays(40));
        var p = model.Predict(new Fixture(day.AddDays(42), "A", "B"));

        Assert.Equal(p.Home, p.Away, 6);
    }

    [Fact]
    public void Probabilities_SumToOne()
    {
        var p = FitSyntheticLeague().Predict(new Fixture(AfterLeague, "T1", "T6"));

        Assert.Equal(1.0, p.Home + p.Draw + p.Away, 9);
    }

    [Fact]
    public void TimeDecay_FavoursRecentForm()
    {
        var asOf = new DateOnly(2026, 8, 1);
        string[] others = ["X", "Y", "Z"];
        var history = new List<Match>();
        foreach (var (start, riserGoals, otherGoals) in new[] { (asOf.AddDays(-700), 0, 2), (asOf.AddDays(-30), 2, 0) })
        {
            var day = start;
            foreach (var other in others)
            {
                history.Add(Result(day, "Riser", other, riserGoals, otherGoals));
                history.Add(Result(day.AddDays(1), other, "Riser", otherGoals, riserGoals));
                day = day.AddDays(2);
            }

            history.Add(Result(day, "X", "Y", 1, 1));
            history.Add(Result(day, "Y", "Z", 1, 1));
            history.Add(Result(day, "Z", "X", 1, 1));
        }

        var flat = new DixonColesModel(new DixonColesParameters(Xi: 0));
        var decayed = new DixonColesModel(new DixonColesParameters(Xi: 0.004));
        flat.Fit(history, asOf);
        decayed.Fit(history, asOf);
        var fixture = new Fixture(asOf.AddDays(5), "Riser", "X");

        Assert.True(decayed.Predict(fixture).Home > flat.Predict(fixture).Home);
    }

    [Fact]
    public void Window_ExcludesOldMatches()
    {
        var asOf = new DateOnly(2026, 8, 1);
        var history = new List<Match>();
        for (var i = 0; i < 10; i++)
        {
            history.Add(Result(asOf.AddDays(-2000 + i), "A", "B", 5, 0));
        }

        history.Add(Result(asOf.AddDays(-60), "A", "B", 1, 1));
        history.Add(Result(asOf.AddDays(-50), "B", "A", 1, 1));
        var model = new DixonColesModel(new DixonColesParameters(Xi: 0, WindowDays: 1095));

        model.Fit(history, asOf);
        var p = model.Predict(new Fixture(asOf.AddDays(3), "A", "B"));

        Assert.Equal(p.Home, p.Away, 6);
    }

    [Fact]
    public void UnknownTeam_GetsWeakPrior()
    {
        var p = FitSyntheticLeague().Predict(new Fixture(AfterLeague, "T1", "Promoted"));

        Assert.True(p.Home > 0.5);
    }

    [Fact]
    public void Rho_StaysInBounds()
    {
        Assert.InRange(FitSyntheticLeague().Rho, -0.2, 0.2);
    }
}
