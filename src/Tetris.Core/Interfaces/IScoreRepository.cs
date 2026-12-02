using Tetris.Core.Models;

namespace Tetris.Core.Interfaces;

/// <summary>
/// Result of querying leaderboard records, carrying non-fatal warning info if the database is degraded.
/// </summary>
public sealed record LeaderboardQueryResult(
    IReadOnlyList<ScoreRecord> Records,
    bool IsDegraded = false,
    string? WarningMessage = null);

/// <summary>
/// Abstraction for multi-record historical score storage and leaderboard queries.
/// </summary>
public interface IScoreRepository
{
    PersistenceResult AddScore(int score, int lines, int level, string playerMode = "玩家", DateTime? playedAtUtc = null);
    LeaderboardQueryResult GetTopScores(int limit = 20);
    HighScoreLoadResult GetBestScore();
}
