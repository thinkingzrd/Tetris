namespace Tetris.Core.Interfaces;

/// <summary>
/// Result of loading the local high score, carrying non-fatal warning info for degraded recovery.
/// </summary>
public readonly record struct HighScoreLoadResult(int HighScore, bool IsRecovered, string? WarningMessage = null);

/// <summary>
/// Result of persisting score data without throwing on I/O or permission failures.
/// </summary>
public readonly record struct PersistenceResult(bool Success, string? WarningMessage = null);

/// <summary>
/// Abstraction for local XML high-score persistence.
/// </summary>
public interface IHighScoreStore
{
    HighScoreLoadResult LoadHighScore();
    PersistenceResult SaveHighScore(int score);
}
