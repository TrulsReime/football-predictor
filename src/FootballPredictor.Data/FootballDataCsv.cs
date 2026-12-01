using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using FootballPredictor.Core.Domain;

namespace FootballPredictor.Data;

/// <summary>Reads the CSV files published by football-data.co.uk.</summary>
public static class FootballDataCsv
{
    // Older seasons use two-digit years, newer ones four.
    private static readonly string[] DateFormats = ["dd/MM/yyyy", "dd/MM/yy"];

    public static IReadOnlyList<Match> ParseResults(TextReader reader)
    {
        var matches = new List<Match>();
        using var csv = Open(reader);
        if (!StartReading(csv))
        {
            return matches;
        }

        while (csv.Read())
        {
            var date = ParseDate(Field(csv, "Date"));
            var home = Field(csv, "HomeTeam");
            var away = Field(csv, "AwayTeam");
            var homeGoals = ParseInt(Field(csv, "FTHG"));
            var awayGoals = ParseInt(Field(csv, "FTAG"));

            // Blank rows and fixtures that have not been played yet have no goals.
            if (date is not DateOnly day || home is null || away is null
                || homeGoals is not int hg || awayGoals is not int ag)
            {
                continue;
            }

            matches.Add(new Match(
                day,
                Season.Of(day),
                home,
                away,
                hg,
                ag,
                ParseInt(Field(csv, "HST")),
                ParseInt(Field(csv, "AST")),
                ClosingOddsFrom(csv)));
        }

        return matches;
    }

    public static IReadOnlyList<Fixture> ParseFixtures(TextReader reader, string division)
    {
        var fixtures = new List<Fixture>();
        using var csv = Open(reader);
        if (!StartReading(csv))
        {
            return fixtures;
        }

        while (csv.Read())
        {
            if (!string.Equals(Field(csv, "Div"), division, StringComparison.Ordinal))
            {
                continue;
            }

            var date = ParseDate(Field(csv, "Date"));
            var home = Field(csv, "HomeTeam");
            var away = Field(csv, "AwayTeam");
            if (date is DateOnly day && home is not null && away is not null)
            {
                fixtures.Add(new Fixture(day, home, away));
            }
        }

        return fixtures;
    }

    private static CsvReader Open(TextReader reader)
    {
        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null,
            DetectColumnCountChanges = false,
            IgnoreBlankLines = true,
            // Downloaded text can start with a byte order mark.
            PrepareHeaderForMatch = args => args.Header.Trim().TrimStart('﻿'),
        };
        return new CsvReader(reader, config);
    }

    private static bool StartReading(CsvReader csv)
    {
        if (!csv.Read())
        {
            return false;
        }

        csv.ReadHeader();
        return true;
    }

    private static string? Field(CsvReader csv, string name) =>
        csv.TryGetField<string>(name, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value.Trim()
            : null;

    private static ClosingOdds? ClosingOddsFrom(CsvReader csv) =>
        OddsFrom(csv, "PSCH", "PSCD", "PSCA") ?? OddsFrom(csv, "AvgCH", "AvgCD", "AvgCA");

    private static ClosingOdds? OddsFrom(CsvReader csv, string homeColumn, string drawColumn, string awayColumn)
    {
        var home = ParseDouble(Field(csv, homeColumn));
        var draw = ParseDouble(Field(csv, drawColumn));
        var away = ParseDouble(Field(csv, awayColumn));

        // Decimal odds of 1.0 or less are not real prices.
        return home is double h && h > 1.0 && draw is double d && d > 1.0 && away is double a && a > 1.0
            ? new ClosingOdds(h, d, a)
            : null;
    }

    private static DateOnly? ParseDate(string? value) =>
        value is not null
        && DateOnly.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    private static int? ParseInt(string? value) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) ? number : null;

    private static double? ParseDouble(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) ? number : null;
}
