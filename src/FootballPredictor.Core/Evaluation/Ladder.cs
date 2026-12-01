namespace FootballPredictor.Core.Evaluation;

/// <summary>Each model has to beat the last model kept before it to stay in.</summary>
public static class Ladder
{
    public static (IReadOnlyList<bool> Kept, string Selected) Select(IReadOnlyList<(string Name, double Rps)> ordered)
    {
        if (ordered.Count == 0)
        {
            throw new ArgumentException("The ladder needs at least one model.", nameof(ordered));
        }

        var kept = new List<bool>(ordered.Count);
        var (selected, bestRps) = ordered[0];
        kept.Add(true);

        foreach (var (name, rps) in ordered.Skip(1))
        {
            var improves = rps < bestRps;
            kept.Add(improves);
            if (improves)
            {
                (selected, bestRps) = (name, rps);
            }
        }

        return (kept, selected);
    }
}
