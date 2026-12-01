using FootballPredictor.Core.Domain;
using FootballPredictor.Data;

namespace FootballPredictor.Data.Tests;

public sealed class MatchStoreTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"football-predictor-{Guid.NewGuid():N}.duckdb");

    public void Dispose()
    {
        foreach (var file in new[] { _path, _path + ".wal" })
        {
            try
            {
                File.Delete(file);
            }
            catch (IOException)
            {
                // A temp file left behind is harmless.
            }
        }
    }

    private static Match M(int year, int month, int day, string home, string away = "Opponent") =>
        new(new DateOnly(year, month, day), 2025, home, away, 1, 0, 5, 2, new ClosingOdds(1.8, 3.6, 4.5));

    [Fact]
    public void Matches_RoundTrip_PreservesNulls()
    {
        var store = new MatchStore(_path);
        var withValues = M(2025, 8, 16, "Arsenal");
        var withNulls = new Match(new DateOnly(2025, 8, 17), 2025, "Chelsea", "Fulham", 2, 2, null, null, null);

        store.ReplaceMatches([withValues, withNulls]);

        Assert.Equal(new[] { withValues, withNulls }, store.LoadMatches());
    }

    [Fact]
    public void ReplaceMatches_RemovesPreviousRows()
    {
        var store = new MatchStore(_path);
        var latest = M(2025, 8, 23, "Everton");

        store.ReplaceMatches([M(2025, 8, 16, "Arsenal"), M(2025, 8, 17, "Chelsea")]);
        store.ReplaceMatches([latest]);

        Assert.Equal(latest, Assert.Single(store.LoadMatches()));
    }

    [Fact]
    public void LoadMatches_OrdersByDateThenHome()
    {
        var store = new MatchStore(_path);

        store.ReplaceMatches([M(2025, 8, 17, "Burnley"), M(2025, 8, 16, "Wolves"), M(2025, 8, 16, "Arsenal")]);

        Assert.Equal(new[] { "Arsenal", "Wolves", "Burnley" }, store.LoadMatches().Select(m => m.Home));
    }

    [Fact]
    public void Fixtures_RoundTrip()
    {
        var store = new MatchStore(_path);
        var fixtures = new[]
        {
            new Fixture(new DateOnly(2026, 12, 5), "Arsenal", "Chelsea"),
            new Fixture(new DateOnly(2026, 12, 6), "Leeds", "Everton"),
        };

        store.ReplaceFixtures(fixtures);

        Assert.Equal(fixtures, store.LoadFixtures());
    }
}
