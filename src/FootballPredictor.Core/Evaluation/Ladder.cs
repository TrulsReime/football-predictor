namespace FootballPredictor.Core.Evaluation;

/// <summary>Each model has to beat the last model kept before it to stay in.</summary>
public static class Ladder
{
    public static (IReadOnlyList<bool> Kept, string Selected) Select(IReadOnlyList<(string Name, double Rps)> ordered) =>
        throw new NotImplementedException();
}
