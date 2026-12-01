using System.Globalization;
using System.Text.Json;
using FootballPredictor.Core.Evaluation;
using FootballPredictor.Core.Prediction;
using FootballPredictor.Data;

namespace FootballPredictor.Cli.Commands;

/// <summary>Predicts the upcoming fixtures with the model chosen by the last backtest.</summary>
public static class PredictCommand
{
    public static async Task<int> RunAsync(CliArgs options, CancellationToken ct)
    {
        var configPath = Path.Combine(options.OutDir, "model-config.json");
        if (!File.Exists(configPath))
        {
            throw new InvalidOperationException("Run backtest first.");
        }

        var config = JsonSerializer.Deserialize<ModelConfig>(await File.ReadAllTextAsync(configPath, ct), Json.Options)
            ?? throw new InvalidOperationException($"{configPath} is empty.");

        var store = new MatchStore(Path.Combine(options.DataDir, "football.duckdb"));
        var today = options.Today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var file = Predictor.Predict(store.LoadMatches(), store.LoadFixtures(), config, today, DateTimeOffset.UtcNow);

        var directory = Path.Combine(options.OutDir, "predictions");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".json");
        await File.WriteAllTextAsync(path, JsonSerializer.Serialize(file, Json.Options), ct);

        foreach (var warning in file.Warnings)
        {
            Console.WriteLine($"Warning: {warning}");
        }

        Console.WriteLine($"{file.Model} predictions for {file.Fixtures.Count} fixtures:");
        foreach (var f in file.Fixtures)
        {
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{f.Date:yyyy-MM-dd}  {f.Home,-16} - {f.Away,-16}  H {f.PHome:P0}  D {f.PDraw:P0}  A {f.PAway:P0}"));
        }

        Console.WriteLine($"Written to {path}");
        return 0;
    }
}
