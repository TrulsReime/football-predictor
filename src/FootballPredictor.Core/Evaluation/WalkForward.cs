using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Evaluation;

public sealed record PredictionRecord(Match Match, string Model, Probabilities Probabilities);

/// <summary>
/// Simulates using a model in real time: before each week it is fitted only on matches played
/// before that Monday, then it predicts the week's matches.
/// </summary>
public static class WalkForward
{
    public static IReadOnlyList<PredictionRecord> Run(
        IReadOnlyList<Match> allMatches, IMatchModel model, IReadOnlySet<int> seasons)
    {
        var ordered = allMatches.OrderBy(m => m.Date).ToList();
        var weeks = ordered
            .Where(m => seasons.Contains(m.Season))
            .GroupBy(m => Weeks.StartOf(m.Date))
            .OrderBy(week => week.Key);

        var records = new List<PredictionRecord>();
        var known = 0;
        foreach (var week in weeks)
        {
            while (known < ordered.Count && ordered[known].Date < week.Key)
            {
                known++;
            }

            model.Fit(ordered.GetRange(0, known), week.Key);
            foreach (var match in week.OrderBy(m => m.Date).ThenBy(m => m.Home, StringComparer.Ordinal))
            {
                var fixture = new Fixture(match.Date, match.Home, match.Away);
                records.Add(new PredictionRecord(match, model.Name, model.Predict(fixture)));
            }
        }

        return records;
    }
}
