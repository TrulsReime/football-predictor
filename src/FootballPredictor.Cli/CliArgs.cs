using System.Globalization;

namespace FootballPredictor.Cli;

public sealed record CliArgs(string Command, string DataDir, string OutDir, DateOnly? Today, int FromSeason);

public static class CliArgsParser
{
    public const string Usage =
        "Usage: football-predictor <ingest|backtest|predict> [--data <dir>] [--out <dir>] [--today yyyy-MM-dd] [--from <year>]";

    private static readonly HashSet<string> Commands = ["ingest", "backtest", "predict"];

    public static CliArgs Parse(string[] args)
    {
        if (args.Length == 0 || !Commands.Contains(args[0]))
        {
            throw new ArgumentException(Usage);
        }

        var dataDir = "data";
        var outDir = "out";
        DateOnly? today = null;
        var fromSeason = 2000;

        for (var i = 1; i < args.Length; i += 2)
        {
            var option = args[i];
            if (i + 1 >= args.Length)
            {
                throw new ArgumentException($"Option {option} needs a value. {Usage}");
            }

            var value = args[i + 1];
            switch (option)
            {
                case "--data":
                    dataDir = value;
                    break;
                case "--out":
                    outDir = value;
                    break;
                case "--today":
                    today = DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
                        ? date
                        : throw new ArgumentException($"--today must be a date like 2026-12-03, got '{value}'.");
                    break;
                case "--from":
                    fromSeason = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year)
                        ? year
                        : throw new ArgumentException($"--from must be a year, got '{value}'.");
                    break;
                default:
                    throw new ArgumentException($"Unknown option {option}. {Usage}");
            }
        }

        return new CliArgs(args[0], dataDir, outDir, today, fromSeason);
    }
}
