using System.Globalization;
using Microsoft.Data.Sqlite;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;

namespace Tetris.Core.Persistence;

/// <summary>
/// SQLite-backed leaderboard repository with graceful degradation on corrupted or read-only databases.
/// </summary>
public sealed class SqliteScoreRepository : IScoreRepository
{
    private readonly string _dbPath;
    private readonly string _connectionString;

    public SqliteScoreRepository(string? dbPath = null)
    {
        _dbPath = string.IsNullOrWhiteSpace(dbPath)
            ? Path.Combine(AppContext.BaseDirectory, "tetris_scores.db")
            : dbPath;

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _dbPath,
            Pooling = false
        }.ToString();
    }

    public PersistenceResult AddScore(int score, int lines, int level, DateTime? playedAtUtc = null)
    {
        try
        {
            EnsureDatabaseDirectory();
            using var connection = OpenAndEnsureSchema();

            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                INSERT INTO Scores (Score, Lines, Level, PlayedAtUtc)
                VALUES ($score, $lines, $level, $playedAtUtc);
                """;
            cmd.Parameters.AddWithValue("$score", Math.Max(0, score));
            cmd.Parameters.AddWithValue("$lines", Math.Max(0, lines));
            cmd.Parameters.AddWithValue("$level", Math.Max(1, level));
            cmd.Parameters.AddWithValue("$playedAtUtc", (playedAtUtc ?? DateTime.UtcNow).ToString("O", CultureInfo.InvariantCulture));
            cmd.ExecuteNonQuery();

            return new PersistenceResult(true);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return new PersistenceResult(false, $"SQLite write failed ({ex.GetType().Name}).");
        }
    }

    public LeaderboardQueryResult GetTopScores(int limit = 20)
    {
        int safeLimit = Math.Clamp(limit, 1, 200);
        try
        {
            if (!File.Exists(_dbPath))
            {
                return new LeaderboardQueryResult([]);
            }

            using var connection = OpenAndEnsureSchema();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                SELECT Id, Score, Lines, Level, PlayedAtUtc
                FROM Scores
                ORDER BY Score DESC, Lines DESC, Id DESC
                LIMIT $limit;
                """;
            cmd.Parameters.AddWithValue("$limit", safeLimit);

            var records = new List<ScoreRecord>();
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                long id = reader.GetInt64(0);
                int score = reader.GetInt32(1);
                int lines = reader.GetInt32(2);
                int level = reader.GetInt32(3);
                string rawDate = reader.GetString(4);
                var playedAt = DateTime.TryParse(
                    rawDate,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind,
                    out var parsed)
                    ? parsed
                    : DateTime.UtcNow;

                records.Add(new ScoreRecord(id, score, lines, level, playedAt));
            }

            return new LeaderboardQueryResult(records);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return new LeaderboardQueryResult([], IsDegraded: true, $"SQLite query failed ({ex.GetType().Name}).");
        }
    }

    public HighScoreLoadResult GetBestScore()
    {
        try
        {
            if (!File.Exists(_dbPath))
            {
                return new HighScoreLoadResult(0, IsRecovered: false);
            }

            using var connection = OpenAndEnsureSchema();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(MAX(Score), 0) FROM Scores;";
            int best = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            return new HighScoreLoadResult(Math.Max(0, best), IsRecovered: false);
        }
        catch (Exception ex) when (ex is SqliteException or IOException or UnauthorizedAccessException)
        {
            return new HighScoreLoadResult(0, IsRecovered: true, $"SQLite best-score query failed ({ex.GetType().Name}).");
        }
    }

    private void EnsureDatabaseDirectory()
    {
        string? directory = Path.GetDirectoryName(_dbPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    private SqliteConnection OpenAndEnsureSchema()
    {
        var connection = new SqliteConnection(_connectionString);
        try
        {
            connection.Open();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS Scores (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Score INTEGER NOT NULL,
                    Lines INTEGER NOT NULL,
                    Level INTEGER NOT NULL,
                    PlayedAtUtc TEXT NOT NULL
                );
                """;
            cmd.ExecuteNonQuery();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
