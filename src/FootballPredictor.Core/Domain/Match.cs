namespace FootballPredictor.Core.Domain;

/// <summary>A played league match. Shots on target and odds are missing for some seasons.</summary>
public sealed record Match(
    DateOnly Date,
    int Season,
    string Home,
    string Away,
    int HomeGoals,
    int AwayGoals,
    int? HomeShotsOnTarget,
    int? AwayShotsOnTarget,
    ClosingOdds? Odds)
{
    public Outcome Outcome =>
        HomeGoals > AwayGoals ? Outcome.Home
        : HomeGoals == AwayGoals ? Outcome.Draw
        : Outcome.Away;
}
