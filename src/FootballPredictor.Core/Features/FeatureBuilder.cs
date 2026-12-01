using FootballPredictor.Core.Domain;
using FootballPredictor.Core.Models;

namespace FootballPredictor.Core.Features;

/// <summary>Builds the pre-match features for the gradient boosting model from Elo, Dixon-Coles and recent form.</summary>
public sealed class FeatureBuilder(EloParameters elo, DixonColesParameters dixonColes)
{
    private const int FormMatches = 5;

    private readonly EloModel _elo = new(elo);
    private readonly DixonColesModel _dixonColes = new(dixonColes);
    private Dictionary<string, List<Match>> _matchesByTeam = new(StringComparer.Ordinal);

    /// <summary>Fits Elo and Dixon-Coles once on <paramref name="history"/> as of <paramref name="asOf"/>.</summary>
    public void FitAt(IReadOnlyList<Match> history, DateOnly asOf)
    {
        _elo.Fit(history, asOf);
        _dixonColes.Fit(history, asOf);
        _matchesByTeam = history
            .OrderBy(m => m.Date)
            .SelectMany(m => new[] { (Team: m.Home, Match: m), (Team: m.Away, Match: m) })
            .GroupBy(x => x.Team, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Match).ToList(), StringComparer.Ordinal);
    }

    public MatchFeatures For(Fixture fixture)
    {
        var dc = _dixonColes.Predict(fixture);
        var (expectedHome, expectedAway) = _dixonColes.ExpectedGoals(fixture);
        var home = RecentForm(fixture.Home, fixture.Date);
        var away = RecentForm(fixture.Away, fixture.Date);

        return new MatchFeatures(
            (float)_elo.RatingDifference(fixture),
            (float)dc.Home,
            (float)dc.Draw,
            (float)dc.Away,
            (float)expectedHome,
            (float)expectedAway,
            home.GoalsFor,
            home.GoalsAgainst,
            home.ShotsFor,
            home.ShotsAgainst,
            away.GoalsFor,
            away.GoalsAgainst,
            away.ShotsFor,
            away.ShotsAgainst);
    }

    /// <summary>Features for every match from <paramref name="fromSeason"/> on, each computed as of the Monday of its week.</summary>
    public IReadOnlyDictionary<Match, MatchFeatures> BuildWalkForward(IReadOnlyList<Match> matches, int fromSeason)
    {
        var ordered = matches.OrderBy(m => m.Date).ToList();
        var weeks = ordered
            .Where(m => m.Season >= fromSeason)
            .GroupBy(m => Weeks.StartOf(m.Date))
            .OrderBy(week => week.Key);

        var features = new Dictionary<Match, MatchFeatures>();
        var known = 0;
        foreach (var week in weeks)
        {
            while (known < ordered.Count && ordered[known].Date < week.Key)
            {
                known++;
            }

            FitAt(ordered.GetRange(0, known), week.Key);
            foreach (var match in week)
            {
                features[match] = For(new Fixture(match.Date, match.Home, match.Away));
            }
        }

        return features;
    }

    private Form RecentForm(string team, DateOnly before)
    {
        if (!_matchesByTeam.TryGetValue(team, out var matches))
        {
            return Form.Unknown;
        }

        var recent = matches.Where(m => m.Date < before).TakeLast(FormMatches).ToList();
        if (recent.Count == 0)
        {
            return Form.Unknown;
        }

        bool AtHome(Match m) => m.Home == team;
        return new Form(
            (float)recent.Average(m => AtHome(m) ? m.HomeGoals : m.AwayGoals),
            (float)recent.Average(m => AtHome(m) ? m.AwayGoals : m.HomeGoals),
            MeanOrNaN(recent.Select(m => AtHome(m) ? m.HomeShotsOnTarget : m.AwayShotsOnTarget)),
            MeanOrNaN(recent.Select(m => AtHome(m) ? m.AwayShotsOnTarget : m.HomeShotsOnTarget)));
    }

    private static float MeanOrNaN(IEnumerable<int?> values)
    {
        var known = values.OfType<int>().ToList();
        return known.Count == 0 ? float.NaN : (float)known.Average();
    }
}

/// <summary>Mean goals and shots on target for and against over a team's last five matches.</summary>
internal readonly record struct Form(float GoalsFor, float GoalsAgainst, float ShotsFor, float ShotsAgainst)
{
    public static Form Unknown { get; } = new(float.NaN, float.NaN, float.NaN, float.NaN);
}
