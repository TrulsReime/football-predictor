using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Models;

public interface IMatchModel
{
    string Name { get; }

    /// <summary>Fits the model. Every match in <paramref name="history"/> is dated before <paramref name="asOf"/>.</summary>
    void Fit(IReadOnlyList<Match> history, DateOnly asOf);

    Probabilities Predict(Fixture fixture);
}
