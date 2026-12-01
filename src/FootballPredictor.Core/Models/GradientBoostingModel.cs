using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Features;

namespace FootballPredictor.Core.Models;

public sealed class GradientBoostingModel : IMatchModel
{
    public GradientBoostingModel(FeatureBuilder builder, IReadOnlyDictionary<Match, MatchFeatures> trainingFeatures) =>
        throw new NotImplementedException();

    public string Name => "GradientBoosting";

    public int TrainCount => throw new NotImplementedException();

    public void Fit(IReadOnlyList<Match> history, DateOnly asOf) => throw new NotImplementedException();

    public Probabilities Predict(Fixture fixture) => throw new NotImplementedException();
}
