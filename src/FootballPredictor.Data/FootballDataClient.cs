using System.Net;
using FootballPredictor.Core.Domain;

namespace FootballPredictor.Data;

/// <summary>Downloads results and fixtures from football-data.co.uk and caches finished seasons on disk.</summary>
public sealed class FootballDataClient(HttpClient http, string rawDirectory)
{
    private const string BaseUrl = "https://www.football-data.co.uk/";

    public static Uri FixturesUri { get; } = new(BaseUrl + "fixtures.csv");

    public static Uri ResultsUri(int seasonStartYear) => new($"{BaseUrl}mmz4281/{Season.Code(seasonStartYear)}/E0.csv");

    /// <summary>
    /// Finished seasons are read from the cache when present. The current season is always downloaded,
    /// and returns null if its file does not exist yet (early in the summer).
    /// </summary>
    public async Task<string?> GetResultsCsvAsync(int seasonStartYear, int currentSeason, CancellationToken ct)
    {
        var cachePath = Path.Combine(rawDirectory, $"E0_{Season.Code(seasonStartYear)}.csv");
        var isCurrent = seasonStartYear >= currentSeason;
        if (!isCurrent && File.Exists(cachePath))
        {
            return await File.ReadAllTextAsync(cachePath, ct);
        }

        var uri = ResultsUri(seasonStartYear);
        using var response = await http.GetAsync(uri, ct);
        if (isCurrent && response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        return await SaveAsync(response, uri, cachePath, ct);
    }

    public async Task<string> GetFixturesCsvAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync(FixturesUri, ct);
        return await SaveAsync(response, FixturesUri, Path.Combine(rawDirectory, "fixtures.csv"), ct);
    }

    private async Task<string> SaveAsync(HttpResponseMessage response, Uri uri, string path, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Download of {uri} failed with status {(int)response.StatusCode} ({response.StatusCode}).",
                inner: null,
                response.StatusCode);
        }

        var text = await response.Content.ReadAsStringAsync(ct);
        Directory.CreateDirectory(rawDirectory);
        await File.WriteAllTextAsync(path, text, ct);
        return text;
    }
}
