using System.Globalization;

namespace FootballPredictor.Core.Domain;

/// <summary>A season is identified by the calendar year it starts in. Seasons start on 1 July.</summary>
public static class Season
{
    private const int FirstMonth = 7;

    public static int Of(DateOnly date) => date.Month >= FirstMonth ? date.Year : date.Year - 1;

    /// <summary>The four-digit code football-data.co.uk uses in its URLs, for example "2526".</summary>
    public static string Code(int startYear) =>
        string.Create(CultureInfo.InvariantCulture, $"{startYear % 100:00}{(startYear + 1) % 100:00}");

    /// <summary>Display label, for example "2025/26".</summary>
    public static string Label(int startYear) =>
        string.Create(CultureInfo.InvariantCulture, $"{startYear}/{(startYear + 1) % 100:00}");
}
