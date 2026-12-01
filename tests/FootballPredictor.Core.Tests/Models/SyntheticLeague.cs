using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Tests.Models;

/// <summary>Builds made-up leagues for model tests.</summary>
internal static class SyntheticLeague
{
    public static Match Result(DateOnly date, string home, string away, int homeGoals, int awayGoals) =>
        new(date, Season.Of(date), home, away, homeGoals, awayGoals, null, null, null);

    /// <summary>Knuth's method; fine for the small rates used in football.</summary>
    public static int Poisson(Random random, double rate)
    {
        var limit = Math.Exp(-rate);
        var k = 0;
        var product = 1.0;
        do
        {
            k++;
            product *= random.NextDouble();
        }
        while (product > limit);

        return k - 1;
    }

    /// <summary>
    /// Plays every ordered pair of teams in turn, ten matches a day from <paramref name="start"/>,
    /// with Poisson goals: home rate attack_h * weakness_a * homeFactor, away rate attack_a * weakness_h.
    /// </summary>
    public static List<Match> Generate(
        IReadOnlyDictionary<string, (double Attack, double Weakness)> teams,
        double homeFactor,
        int count,
        DateOnly start,
        int seed)
    {
        var random = new Random(seed);
        var names = teams.Keys.ToList();
        var pairs = names.SelectMany(h => names.Where(a => a != h).Select(a => (Home: h, Away: a))).ToList();

        var matches = new List<Match>(count);
        for (var i = 0; i < count; i++)
        {
            var (home, away) = pairs[i % pairs.Count];
            var date = start.AddDays(i / 10);
            var homeGoals = Poisson(random, teams[home].Attack * teams[away].Weakness * homeFactor);
            var awayGoals = Poisson(random, teams[away].Attack * teams[home].Weakness);
            matches.Add(Result(date, home, away, homeGoals, awayGoals));
        }

        return matches;
    }

    /// <summary>
    /// Several seasons of a ten-team double round robin, one match a day from 10 August,
    /// with Poisson goals, shots on target and the same closing odds on every match.
    /// </summary>
    public static List<Match> Seasons(int firstSeason, int count, int seed)
    {
        var teams = Enumerable.Range(0, 10)
            .ToDictionary(i => $"Team{i}", i => (Attack: 1.5 - 0.1 * i, Weakness: 0.75 + 0.06 * i));
        var names = teams.Keys.ToList();
        var random = new Random(seed);
        var matches = new List<Match>();
        for (var season = firstSeason; season < firstSeason + count; season++)
        {
            var date = new DateOnly(season, 8, 10);
            foreach (var home in names)
            {
                foreach (var away in names.Where(a => a != home))
                {
                    var hg = Poisson(random, teams[home].Attack * teams[away].Weakness * 1.3);
                    var ag = Poisson(random, teams[away].Attack * teams[home].Weakness);
                    matches.Add(new Match(date, season, home, away, hg, ag, hg + 3, ag + 3, new ClosingOdds(2.2, 3.4, 3.3)));
                    date = date.AddDays(1);
                }
            }
        }

        return matches;
    }

    /// <summary>
    /// Two seasons of a six-team double round robin where "Strong" wins every match 2-0,
    /// "Weak" loses every match 0-2 and the other matches end 1-1.
    /// </summary>
    public static List<Match> StrongAndWeak(int firstSeason)
    {
        string[] names = ["Strong", "Weak", "C", "D", "E", "F"];
        var matches = new List<Match>();
        foreach (var season in new[] { firstSeason, firstSeason + 1 })
        {
            var date = new DateOnly(season, 8, 10);
            foreach (var home in names)
            {
                foreach (var away in names.Where(a => a != home))
                {
                    var (hg, ag) = (home, away) switch
                    {
                        ("Strong", _) => (2, 0),
                        (_, "Strong") => (0, 2),
                        ("Weak", _) => (0, 2),
                        (_, "Weak") => (2, 0),
                        _ => (1, 1),
                    };
                    matches.Add(Result(date, home, away, hg, ag));
                    date = date.AddDays(3);
                }
            }
        }

        return matches;
    }
}
