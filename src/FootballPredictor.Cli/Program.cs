using FootballPredictor.Cli;
using FootballPredictor.Cli.Commands;

try
{
    var options = CliArgsParser.Parse(args);

    using var http = new HttpClient();
    http.DefaultRequestHeaders.UserAgent.ParseAdd("football-predictor/1.0");

    return options.Command switch
    {
        "ingest" => await IngestCommand.RunAsync(options, http, CancellationToken.None),
        "backtest" => await BacktestCommand.RunAsync(options, CancellationToken.None),
        "predict" => await PredictCommand.RunAsync(options, CancellationToken.None),
        _ => throw new ArgumentException(CliArgsParser.Usage),
    };
}
catch (Exception ex)
{
    await Console.Error.WriteLineAsync($"Error: {ex.Message}");
    return 1;
}
