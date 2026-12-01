using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Features;

public sealed class FeatureBuilder
{
    public FeatureBuilder(EloParameters elo, DixonColesParameters dixonColes) => throw new NotImplementedException();

    /// <summary>Fits Elo and Dixon-Coles once on <paramref name="history"/> as of <paramref name="asOf"/>.</summary>
    public void FitAt(IReadOnlyList<Match> history, DateOnly asOf) => throw new NotImplementedException();

    public MatchFeatures For(Fixture fixture) => throw new NotImplementedException();

    /// <summary>Features for every match from <paramref name="fromSeason"/> on, each computed as of the Monday of its week.</summary>
    public IReadOnlyDictionary<Match, MatchFeatures> BuildWalkForward(IReadOnlyList<Match> matches, int fromSeason) =>
        throw new NotImplementedException();
}
