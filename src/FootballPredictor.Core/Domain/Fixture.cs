namespace FootballPredictor.Core.Domain;

/// <summary>A match that has not been played yet.</summary>
public sealed record Fixture(DateOnly Date, string Home, string Away);
