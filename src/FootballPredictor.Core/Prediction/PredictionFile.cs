namespace FootballPredictor.Core.Prediction;

public sealed record FixturePrediction(
    DateOnly Date,
    string Home,
    string Away,
    double PHome,
    double PDraw,
    double PAway,
    double? ExpHomeGoals,
    double? ExpAwayGoals);

public sealed record PredictionFile(
    DateTimeOffset GeneratedAt,
    string Model,
    IReadOnlyList<FixturePrediction> Fixtures,
    IReadOnlyList<string> Warnings);
