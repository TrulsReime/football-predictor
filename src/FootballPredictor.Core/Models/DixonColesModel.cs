using FootballPredictor.Core.Domain;

namespace FootballPredictor.Core.Models;

/// <param name="Xi">Time decay per day. Zero weights every match in the window equally.</param>
public sealed record DixonColesParameters(double Xi, int WindowDays = 1095, int MaxGoals = 10);

/// <summary>
/// Dixon and Coles (1997): Poisson goals from attack and defence strengths, with a correction
/// for the low-scoring results 0-0, 1-0, 0-1 and 1-1, and more weight on recent matches.
/// </summary>
/// <remarks>
/// Fitted in two steps. Attack, defensive weakness and home factor come from the weighted Poisson
/// maximum likelihood (a fixed-point iteration). Rho is then chosen with those held fixed.
/// </remarks>
public sealed class DixonColesModel(DixonColesParameters parameters) : IMatchModel
{
    private const int MaxIterations = 200;
    private const double ConvergenceTolerance = 1e-6;
    private const double RhoLimit = 0.2;
    private const double RhoTolerance = 1e-5;
    private const double MinStrength = 1e-3;

    private Dictionary<string, double> _attack = new(StringComparer.Ordinal);
    private Dictionary<string, double> _weakness = new(StringComparer.Ordinal);
    private double _priorAttack = 1;
    private double _priorWeakness = 1;

    public string Name => "DixonColes";

    public double Rho { get; private set; }

    public double HomeFactor { get; private set; } = 1;

    public (double Home, double Away) ExpectedGoals(Fixture fixture)
    {
        var (homeAttack, homeWeakness) = Strength(fixture.Home);
        var (awayAttack, awayWeakness) = Strength(fixture.Away);
        return (homeAttack * awayWeakness * HomeFactor, awayAttack * homeWeakness);
    }

    public void Fit(IReadOnlyList<Match> history, DateOnly asOf)
    {
        var games = history
            .Select(m => (Match: m, Age: asOf.DayNumber - m.Date.DayNumber))
            .Where(x => x.Age <= parameters.WindowDays)
            .Select(x => new Game(x.Match.Home, x.Match.Away, x.Match.HomeGoals, x.Match.AwayGoals, Math.Exp(-parameters.Xi * x.Age)))
            .ToList();

        var teams = games.SelectMany(g => new[] { g.Home, g.Away }).Distinct().ToList();
        _attack = teams.ToDictionary(t => t, _ => 1.0, StringComparer.Ordinal);
        _weakness = teams.ToDictionary(t => t, _ => 1.0, StringComparer.Ordinal);
        HomeFactor = 1;
        Rho = 0;

        if (games.Count > 0)
        {
            FitStrengths(games, teams);
            Rho = FitRho(games);
        }

        SetWeakTeamPrior();
    }

    public Probabilities Predict(Fixture fixture)
    {
        var (lambda, mu) = ExpectedGoals(fixture);
        var homeGoals = PoissonProbabilities(lambda, parameters.MaxGoals);
        var awayGoals = PoissonProbabilities(mu, parameters.MaxGoals);

        double home = 0, draw = 0, away = 0;
        for (var x = 0; x <= parameters.MaxGoals; x++)
        {
            for (var y = 0; y <= parameters.MaxGoals; y++)
            {
                var p = Math.Max(Tau(x, y, lambda, mu, Rho), 0) * homeGoals[x] * awayGoals[y];
                if (x > y)
                {
                    home += p;
                }
                else if (x == y)
                {
                    draw += p;
                }
                else
                {
                    away += p;
                }
            }
        }

        var total = home + draw + away;
        return new Probabilities(home / total, draw / total, away / total);
    }

    private void FitStrengths(List<Game> games, List<string> teams)
    {
        var scored = teams.ToDictionary(t => t, _ => 0.0, StringComparer.Ordinal);
        var conceded = teams.ToDictionary(t => t, _ => 0.0, StringComparer.Ordinal);
        foreach (var g in games)
        {
            scored[g.Home] += g.Weight * g.HomeGoals;
            scored[g.Away] += g.Weight * g.AwayGoals;
            conceded[g.Home] += g.Weight * g.AwayGoals;
            conceded[g.Away] += g.Weight * g.HomeGoals;
        }

        var homeGoalsTotal = games.Sum(g => g.Weight * g.HomeGoals);

        for (var iteration = 0; iteration < MaxIterations; iteration++)
        {
            var largestChange = 0.0;

            // Attack: goals scored divided by the goals an average attack would score against these opponents.
            var attackExposure = teams.ToDictionary(t => t, _ => 0.0, StringComparer.Ordinal);
            foreach (var g in games)
            {
                attackExposure[g.Home] += g.Weight * _weakness[g.Away] * HomeFactor;
                attackExposure[g.Away] += g.Weight * _weakness[g.Home];
            }

            foreach (var team in teams)
            {
                largestChange = Math.Max(largestChange, Update(_attack, team, scored[team], attackExposure[team]));
            }

            // Defensive weakness: goals conceded divided by what these opponents' attacks would score on average.
            var defenceExposure = teams.ToDictionary(t => t, _ => 0.0, StringComparer.Ordinal);
            foreach (var g in games)
            {
                defenceExposure[g.Home] += g.Weight * _attack[g.Away];
                defenceExposure[g.Away] += g.Weight * _attack[g.Home] * HomeFactor;
            }

            foreach (var team in teams)
            {
                largestChange = Math.Max(largestChange, Update(_weakness, team, conceded[team], defenceExposure[team]));
            }

            var homeExposure = games.Sum(g => g.Weight * _attack[g.Home] * _weakness[g.Away]);
            if (homeExposure > 0)
            {
                var newHomeFactor = Math.Max(homeGoalsTotal / homeExposure, MinStrength);
                largestChange = Math.Max(largestChange, Math.Abs(newHomeFactor - HomeFactor) / HomeFactor);
                HomeFactor = newHomeFactor;
            }

            // Only the products matter, so scale attack to mean 1 and move the scale into weakness.
            var meanAttack = _attack.Values.Average();
            foreach (var team in teams)
            {
                _attack[team] /= meanAttack;
                _weakness[team] *= meanAttack;
            }

            if (largestChange < ConvergenceTolerance)
            {
                break;
            }
        }
    }

    private static double Update(Dictionary<string, double> values, string team, double goals, double exposure)
    {
        if (exposure <= 0)
        {
            return 0;
        }

        var old = values[team];
        var updated = Math.Max(goals / exposure, MinStrength);
        values[team] = updated;
        return Math.Abs(updated - old) / old;
    }

    private double FitRho(List<Game> games)
    {
        var lowScoring = games
            .Where(g => g.HomeGoals <= 1 && g.AwayGoals <= 1)
            .Select(g =>
            {
                var (lambda, mu) = ExpectedGoals(new Fixture(default, g.Home, g.Away));
                return (g.HomeGoals, g.AwayGoals, lambda, mu, g.Weight);
            })
            .ToList();

        double LogLikelihood(double rho)
        {
            var sum = 0.0;
            foreach (var (x, y, lambda, mu, weight) in lowScoring)
            {
                var tau = Tau(x, y, lambda, mu, rho);
                if (tau <= 0)
                {
                    return double.NegativeInfinity;
                }

                sum += weight * Math.Log(tau);
            }

            return sum;
        }

        return GoldenSectionMaximum(LogLikelihood, -RhoLimit, RhoLimit, RhoTolerance);
    }

    private static double GoldenSectionMaximum(Func<double, double> f, double low, double high, double tolerance)
    {
        var ratio = (Math.Sqrt(5) - 1) / 2;
        var a = low;
        var b = high;
        var c = b - ratio * (b - a);
        var d = a + ratio * (b - a);
        while (b - a > tolerance)
        {
            if (f(c) >= f(d))
            {
                b = d;
            }
            else
            {
                a = c;
            }

            c = b - ratio * (b - a);
            d = a + ratio * (b - a);
        }

        return (a + b) / 2;
    }

    private static double Tau(int x, int y, double lambda, double mu, double rho) => (x, y) switch
    {
        (0, 0) => 1 - lambda * mu * rho,
        (0, 1) => 1 + lambda * rho,
        (1, 0) => 1 + mu * rho,
        (1, 1) => 1 - rho,
        _ => 1,
    };

    private static double[] PoissonProbabilities(double rate, int maxGoals)
    {
        var probabilities = new double[maxGoals + 1];
        probabilities[0] = Math.Exp(-rate);
        for (var k = 1; k <= maxGoals; k++)
        {
            probabilities[k] = probabilities[k - 1] * rate / k;
        }

        return probabilities;
    }

    // A team with no matches in the window is most likely promoted: give it the average
    // strength of the three weakest teams (lowest attack relative to defensive weakness).
    private void SetWeakTeamPrior()
    {
        if (_attack.Count < 3)
        {
            _priorAttack = 1;
            _priorWeakness = 1;
            return;
        }

        var weakest = _attack.Keys.OrderBy(t => _attack[t] / _weakness[t]).Take(3).ToList();
        _priorAttack = weakest.Average(t => _attack[t]);
        _priorWeakness = weakest.Average(t => _weakness[t]);
    }

    private (double Attack, double Weakness) Strength(string team) =>
        _attack.TryGetValue(team, out var attack) ? (attack, _weakness[team]) : (_priorAttack, _priorWeakness);

    private sealed record Game(string Home, string Away, int HomeGoals, int AwayGoals, double Weight);
}
