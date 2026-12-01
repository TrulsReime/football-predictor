using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Evaluation;

public static class Backtest
{
    public static (BacktestReport Report, ModelConfig Config) Run(
        IReadOnlyList<Match> matches, BacktestSettings settings, DateTimeOffset now) =>
        throw new NotImplementedException();
}
