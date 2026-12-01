namespace FootballPredictor.Core.Domain;

/// <summary>Probabilities for home win, draw and away win. They always sum to 1.</summary>
public readonly record struct Probabilities
{
    private const double SumTolerance = 1e-6;

    public Probabilities(double home, double draw, double away)
    {
        if (!IsProbability(home) || !IsProbability(draw) || !IsProbability(away))
        {
            throw new ArgumentException($"Each probability must be between 0 and 1, got ({home}, {draw}, {away}).");
        }

        if (Math.Abs(home + draw + away - 1.0) > SumTolerance)
        {
            throw new ArgumentException($"Probabilities must sum to 1, got {home + draw + away}.");
        }

        Home = home;
        Draw = draw;
        Away = away;
    }

    public double Home { get; }

    public double Draw { get; }

    public double Away { get; }

    public double For(Outcome outcome) => outcome switch
    {
        Outcome.Home => Home,
        Outcome.Draw => Draw,
        Outcome.Away => Away,
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown outcome."),
    };

    private static bool IsProbability(double value) => value >= 0.0 && value <= 1.0;
}
