namespace FootballPredictor.Core.Features;

/// <summary>
/// Everything the gradient boosting model knows about a match before kickoff.
/// Form values are means over each team's last five matches; NaN when there are none.
/// </summary>
public sealed record MatchFeatures(
    float EloDiff,
    float DcHome,
    float DcDraw,
    float DcAway,
    float DcExpHome,
    float DcExpAway,
    float HomeGoalsFor5,
    float HomeGoalsAgainst5,
    float HomeSotFor5,
    float HomeSotAgainst5,
    float AwayGoalsFor5,
    float AwayGoalsAgainst5,
    float AwaySotFor5,
    float AwaySotAgainst5);
