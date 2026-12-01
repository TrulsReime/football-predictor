namespace FootballPredictor.Core.Domain;

/// <summary>Decimal closing odds for home win, draw and away win.</summary>
public sealed record ClosingOdds(double Home, double Draw, double Away);
