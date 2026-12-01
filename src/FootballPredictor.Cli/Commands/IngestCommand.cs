using FootballPredictor.Core.Domain;
using FootballPredictor.Data;

namespace FootballPredictor.Cli.Commands;

/// <summary>Downloads every Premier League season and the current fixtures, and stores them in DuckDB.</summary>
public static class IngestCommand
{
    public static async Task<int> RunAsync(CliArgs options, HttpClient http, CancellationToken ct)
    {
        var today = options.Today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var currentSeason = Season.Of(today);
        var client = new FootballDataClient(http, Path.Combine(options.DataDir, "raw"));

        var matches = new List<Match>();
        for (var season = options.FromSeason; season <= currentSeason; season++)
        {
            var csv = await client.GetResultsCsvAsync(season, currentSeason, ct);
            if (csv is null)
            {
                Console.WriteLine($"{Season.Label(season)}: no file published yet");
                continue;
            }

            using var reader = new StringReader(csv);
            var parsed = FootballDataCsv.ParseResults(reader);
            Console.WriteLine($"{Season.Label(season)}: {parsed.Count} matches");
            matches.AddRange(parsed);
        }

        using var fixturesReader = new StringReader(await client.GetFixturesCsvAsync(ct));
        var fixtures = FootballDataCsv.ParseFixtures(fixturesReader, "E0");

        var store = new MatchStore(Path.Combine(options.DataDir, "football.duckdb"));
        store.ReplaceMatches(matches);
        store.ReplaceFixtures(fixtures);

        Console.WriteLine($"Stored {matches.Count} matches and {fixtures.Count} upcoming fixtures.");
        return 0;
    }
}
