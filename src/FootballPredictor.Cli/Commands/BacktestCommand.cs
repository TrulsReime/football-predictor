using System.Globalization;
using System.Text.Json;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Data;

namespace FootballPredictor.Cli.Commands;

/// <summary>Tunes and compares the models, then writes backtest.json and model-config.json.</summary>
public static class BacktestCommand
{
    public static async Task<int> RunAsync(CliArgs options, CancellationToken ct)
    {
        var matches = new MatchStore(Path.Combine(options.DataDir, "football.duckdb")).LoadMatches();
        if (matches.Count == 0)
        {
            throw new InvalidOperationException("No matches stored. Run ingest first.");
        }

        var (report, config) = Backtest.Run(matches, BacktestSettings.PremierLeague, DateTimeOffset.UtcNow);

        Directory.CreateDirectory(options.OutDir);
        await File.WriteAllTextAsync(
            Path.Combine(options.OutDir, "backtest.json"), JsonSerializer.Serialize(report, Json.Options), ct);
        await File.WriteAllTextAsync(
            Path.Combine(options.OutDir, "model-config.json"), JsonSerializer.Serialize(config, Json.Options), ct);

        Console.WriteLine(
            $"Test seasons {string.Join(", ", report.TestSeasons)}: {report.Matches} matches " +
            $"({report.ExcludedWithoutOdds} without odds left out)");
        Console.WriteLine($"{"Model",-18} {"RPS",8} {"Log loss",9} {"Brier",8}  Kept");
        foreach (var score in report.Models.Append(report.Benchmark))
        {
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{score.Name,-18} {score.Rps,8:F4} {score.LogLoss,9:F4} {score.Brier,8:F4}  {(score.Kept ? "yes" : "no")}"));
        }

        Console.WriteLine($"Selected model: {report.SelectedModel}");
        return 0;
    }
}
