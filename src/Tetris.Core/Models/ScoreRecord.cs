namespace Tetris.Core.Models;

/// <summary>
/// Represents a persisted historical game score entry in the SQLite leaderboard.
/// </summary>
public sealed record ScoreRecord(
    long Id,
    int Score,
    int Lines,
    int Level,
    DateTime PlayedAtUtc,
    string PlayerMode = "玩家")
{
    public string FormattedScoreHex => $"0x{Score:X}";
}
