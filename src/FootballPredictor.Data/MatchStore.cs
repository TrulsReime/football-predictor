using System.Data.Common;
using DuckDB.NET.Data;
using FootballPredictor.Core.Domain;

namespace FootballPredictor.Data;

/// <summary>Keeps matches and fixtures in a DuckDB file that the analysis notebooks can read too.</summary>
public sealed class MatchStore
{
    private const string MatchColumns =
        "date, season, home, away, home_goals, away_goals, home_sot, away_sot, odds_home, odds_draw, odds_away";

    private readonly string _connectionString;

    public MatchStore(string databasePath)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(databasePath));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        _connectionString = $"Data Source={databasePath}";

        using var connection = Open();
        Execute(connection, """
            CREATE TABLE IF NOT EXISTS matches (
                date DATE NOT NULL,
                season INTEGER NOT NULL,
                home VARCHAR NOT NULL,
                away VARCHAR NOT NULL,
                home_goals INTEGER NOT NULL,
                away_goals INTEGER NOT NULL,
                home_sot INTEGER,
                away_sot INTEGER,
                odds_home DOUBLE,
                odds_draw DOUBLE,
                odds_away DOUBLE
            )
            """);
        Execute(connection, """
            CREATE TABLE IF NOT EXISTS fixtures (
                date DATE NOT NULL,
                home VARCHAR NOT NULL,
                away VARCHAR NOT NULL
            )
            """);
    }

    public void ReplaceMatches(IEnumerable<Match> matches)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, "DELETE FROM matches");

        using var insert = connection.CreateCommand();
        insert.CommandText = $"INSERT INTO matches ({MatchColumns}) VALUES (CAST(? AS DATE), ?, ?, ?, ?, ?, ?, ?, ?, ?, ?)";
        foreach (var m in matches)
        {
            insert.Parameters.Clear();
            Add(insert, m.Date.ToDateTime(TimeOnly.MinValue));
            Add(insert, m.Season);
            Add(insert, m.Home);
            Add(insert, m.Away);
            Add(insert, m.HomeGoals);
            Add(insert, m.AwayGoals);
            Add(insert, m.HomeShotsOnTarget);
            Add(insert, m.AwayShotsOnTarget);
            Add(insert, m.Odds?.Home);
            Add(insert, m.Odds?.Draw);
            Add(insert, m.Odds?.Away);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<Match> LoadMatches()
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = $"SELECT {MatchColumns} FROM matches ORDER BY date, home";

        var matches = new List<Match>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            ClosingOdds? odds = reader.IsDBNull(8) || reader.IsDBNull(9) || reader.IsDBNull(10)
                ? null
                : new ClosingOdds(reader.GetDouble(8), reader.GetDouble(9), reader.GetDouble(10));

            matches.Add(new Match(
                DateOnly.FromDateTime(reader.GetDateTime(0)),
                reader.GetInt32(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetInt32(4),
                reader.GetInt32(5),
                reader.IsDBNull(6) ? null : reader.GetInt32(6),
                reader.IsDBNull(7) ? null : reader.GetInt32(7),
                odds));
        }

        return matches;
    }

    public void ReplaceFixtures(IEnumerable<Fixture> fixtures)
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        Execute(connection, "DELETE FROM fixtures");

        using var insert = connection.CreateCommand();
        insert.CommandText = "INSERT INTO fixtures (date, home, away) VALUES (CAST(? AS DATE), ?, ?)";
        foreach (var f in fixtures)
        {
            insert.Parameters.Clear();
            Add(insert, f.Date.ToDateTime(TimeOnly.MinValue));
            Add(insert, f.Home);
            Add(insert, f.Away);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    public IReadOnlyList<Fixture> LoadFixtures()
    {
        using var connection = Open();
        using var query = connection.CreateCommand();
        query.CommandText = "SELECT date, home, away FROM fixtures ORDER BY date, home";

        var fixtures = new List<Fixture>();
        using var reader = query.ExecuteReader();
        while (reader.Read())
        {
            fixtures.Add(new Fixture(DateOnly.FromDateTime(reader.GetDateTime(0)), reader.GetString(1), reader.GetString(2)));
        }

        return fixtures;
    }

    private DuckDBConnection Open()
    {
        var connection = new DuckDBConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private static void Execute(DuckDBConnection connection, string sql)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.ExecuteNonQuery();
    }

    private static void Add(DbCommand command, object? value) =>
        command.Parameters.Add(new DuckDBParameter(value ?? DBNull.Value));
}
