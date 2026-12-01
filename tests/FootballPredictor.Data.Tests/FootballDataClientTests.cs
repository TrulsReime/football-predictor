using System.Net;
using FootballPredictor.Data;

namespace FootballPredictor.Data.Tests;

public sealed class FootballDataClientTests : IDisposable
{
    private readonly string _rawDirectory = Path.Combine(Path.GetTempPath(), $"football-predictor-raw-{Guid.NewGuid():N}");

    public void Dispose()
    {
        if (Directory.Exists(_rawDirectory))
        {
            Directory.Delete(_rawDirectory, recursive: true);
        }
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public int Requests { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body) });
        }
    }

    private FootballDataClient Client(FakeHandler handler) => new(new HttpClient(handler), _rawDirectory);

    [Fact]
    public void ResultsUri_UsesSeasonCode()
    {
        Assert.Equal(
            "https://www.football-data.co.uk/mmz4281/2526/E0.csv",
            FootballDataClient.ResultsUri(2025).ToString());
    }

    [Fact]
    public async Task CompletedSeason_IsReadFromCacheOnSecondCall()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, "csv-2024");
        var client = Client(handler);

        var first = await client.GetResultsCsvAsync(2024, currentSeason: 2026, CancellationToken.None);
        var second = await client.GetResultsCsvAsync(2024, currentSeason: 2026, CancellationToken.None);

        Assert.Equal("csv-2024", first);
        Assert.Equal("csv-2024", second);
        Assert.Equal(1, handler.Requests);
    }

    [Fact]
    public async Task CurrentSeason_IsAlwaysDownloaded()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, "csv-2026");
        var client = Client(handler);

        await client.GetResultsCsvAsync(2026, currentSeason: 2026, CancellationToken.None);
        await client.GetResultsCsvAsync(2026, currentSeason: 2026, CancellationToken.None);

        Assert.Equal(2, handler.Requests);
    }

    [Fact]
    public async Task CurrentSeason404_ReturnsNull()
    {
        var client = Client(new FakeHandler(HttpStatusCode.NotFound, ""));

        Assert.Null(await client.GetResultsCsvAsync(2026, currentSeason: 2026, CancellationToken.None));
    }

    [Fact]
    public async Task CompletedSeason404_Throws()
    {
        var client = Client(new FakeHandler(HttpStatusCode.NotFound, ""));

        await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetResultsCsvAsync(2024, currentSeason: 2026, CancellationToken.None));
    }

    [Fact]
    public async Task ServerError_ThrowsWithUrl()
    {
        var client = Client(new FakeHandler(HttpStatusCode.InternalServerError, ""));

        var error = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.GetResultsCsvAsync(2024, currentSeason: 2026, CancellationToken.None));

        Assert.Contains("mmz4281/2425/E0.csv", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Fixtures_AreAlwaysDownloadedAndSaved()
    {
        var handler = new FakeHandler(HttpStatusCode.OK, "fixtures");
        var client = Client(handler);

        await client.GetFixturesCsvAsync(CancellationToken.None);
        var text = await client.GetFixturesCsvAsync(CancellationToken.None);

        Assert.Equal("fixtures", text);
        Assert.Equal(2, handler.Requests);
        Assert.True(File.Exists(Path.Combine(_rawDirectory, "fixtures.csv")));
    }
}
