using Tetris.Core.Models;

namespace Tetris.Core.Interfaces;

/// <summary>
/// Result of querying leaderboard or match history records, carrying non-fatal warning info if degraded.
/// </summary>
public sealed record LeaderboardQueryResult(
    IReadOnlyList<ScoreRecord> Records,
    bool IsDegraded = false,
    string? WarningMessage = null);

/// <summary>
/// Abstraction for multi-record historical score storage, leaderboard, and match history queries.
/// </summary>
public interface IScoreRepository
{
    PersistenceResult AddScore(
        int score,
        int lines,
        int level,
        string playerMode = "玩家",
        string? replayFileName = null,
        DateTime? playedAtUtc = null);

    LeaderboardQueryResult GetTopScores(int limit = 20);
    LeaderboardQueryResult GetRecentHistory(int limit = 100);
    HighScoreLoadResult GetBestScore();
}
