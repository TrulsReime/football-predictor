using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Evaluation;

namespace FootballPredictor.Core.Prediction;

public static class Predictor
{
    public static PredictionFile Predict(
        IReadOnlyList<Match> matches,
        IReadOnlyList<Fixture> fixtures,
        ModelConfig config,
        DateOnly today,
        DateTimeOffset now) => throw new NotImplementedException();
}
