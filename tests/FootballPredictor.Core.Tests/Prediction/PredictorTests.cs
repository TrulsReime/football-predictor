using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Core.Models;
using FootballPredictor.Core.Prediction;
using static FootballPredictor.Core.Tests.Models.SyntheticLeague;

namespace FootballPredictor.Core.Tests.Prediction;

public class PredictorTests
{
    private static readonly DateOnly Today = new(2025, 8, 11);
    private static readonly DateTimeOffset Now = new(2025, 8, 11, 6, 0, 0, TimeSpan.Zero);

    private static ModelConfig Config(string model) =>
        new(model, new EloParameters(20, 60), new DixonColesParameters(0.002), 2023);

    // Two seasons of results, plus one result dated after "today" (as when --today is set in the past).
    private static List<Match> History()
    {
        var matches = StrongAndWeak(2023);
        matches.Add(Result(new DateOnly(2025, 8, 16), "C", "D", 1, 0));
        return matches;
    }

    [Fact]
    public void SkipsPastAndAlreadyPlayedFixtures()
    {
        Fixture[] fixtures =
        [
            new(new DateOnly(2025, 8, 9), "Strong", "Weak"),
            new(new DateOnly(2025, 8, 16), "C", "D"),
            new(new DateOnly(2025, 8, 17), "Strong", "Weak"),
        ];

        var file = Predictor.Predict(History(), fixtures, Config("Elo"), Today, Now);

        var only = Assert.Single(file.Fixtures);
        Assert.Equal(new DateOnly(2025, 8, 17), only.Date);
        Assert.Equal("Elo", file.Model);
        Assert.Equal(Now, file.GeneratedAt);
    }

    [Fact]
    public void UnknownTeam_AddsWarningAndStillPredicts()
    {
        Fixture[] fixtures = [new(new DateOnly(2025, 8, 17), "Newcomer", "Strong")];

        var file = Predictor.Predict(History(), fixtures, Config("Elo"), Today, Now);

        Assert.Single(file.Fixtures);
        Assert.Contains("Unknown team 'Newcomer'; using promoted-team prior.", file.Warnings);
    }

    [Fact]
    public void ExpectedGoals_OnlyForDixonColes()
    {
        Fixture[] fixtures = [new(new DateOnly(2025, 8, 17), "Strong", "Weak")];

        var dixonColes = Predictor.Predict(History(), fixtures, Config("DixonColes"), Today, Now).Fixtures[0];
        var elo = Predictor.Predict(History(), fixtures, Config("Elo"), Today, Now).Fixtures[0];

        Assert.NotNull(dixonColes.ExpHomeGoals);
        Assert.NotNull(dixonColes.ExpAwayGoals);
        Assert.Null(elo.ExpHomeGoals);
        Assert.Null(elo.ExpAwayGoals);
    }

    [Fact]
    public void OrdersByDateThenHome()
    {
        Fixture[] fixtures =
        [
            new(new DateOnly(2025, 8, 17), "Weak", "C"),
            new(new DateOnly(2025, 8, 16), "E", "F"),
            new(new DateOnly(2025, 8, 16), "D", "Strong"),
        ];

        var file = Predictor.Predict(History(), fixtures, Config("BaseRate"), Today, Now);

        Assert.Equal(new[] { "D", "E", "Weak" }, file.Fixtures.Select(f => f.Home));
    }
}
