using System.Text.Json;
using FootballPredictor.Cli;
using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;

namespace FootballPredictor.Cli.Tests;

public class JsonTests
{
    private static readonly BacktestReport Report = new(
        DateTimeOffset.UnixEpoch,
        "Premier League",
        ["2016/17"],
        ["2021/22"],
        "Elo",
        1,
        0,
        [new ModelScore("Elo", 1, 0.9, 0.5, 0.2, 0.21, true, [new CalibrationBin(Outcome.Home, 0.4, 0.5, 0.45, 1.0, 1)])],
        new ModelScore("ClosingOdds", 1, 0.9, 0.5, 0.2, null, true, []));

    [Fact]
    public void Json_UsesCamelCaseAndStringEnums()
    {
        var json = JsonSerializer.Serialize(Report, Json.Options);

        Assert.Contains("\"selectedModel\"", json, StringComparison.Ordinal);
        Assert.Contains("\"outcome\": \"Home\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Json_RoundTripsReport()
    {
        var json = JsonSerializer.Serialize(Report, Json.Options);

        var back = JsonSerializer.Deserialize<BacktestReport>(json, Json.Options);

        Assert.NotNull(back);
        Assert.Equal("Elo", back.SelectedModel);
        Assert.Equal(Outcome.Home, back.Models[0].Calibration[0].Outcome);
    }
}
