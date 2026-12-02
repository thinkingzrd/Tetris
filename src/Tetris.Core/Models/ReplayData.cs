using Tetris.Core.Models;

namespace Tetris.Core.Models;

/// <summary>
/// A single deterministic event (gravity tick or player command) recorded with its active-play timestamp.
/// </summary>
public sealed record ReplayEvent(
    long ElapsedMs,
    bool IsGravityTick,
    GameCommand? Command = null);

/// <summary>
/// Complete serializable replay payload containing the RNG seed and ordered event sequence.
/// </summary>
public sealed class ReplayData
{
    public int Seed { get; set; }
    public DateTime RecordedAtUtc { get; set; } = DateTime.UtcNow;
    public string PlayerMode { get; set; } = "玩家";
    public int FinalScore { get; set; }
    public int FinalLines { get; set; }
    public List<ReplayEvent> Events { get; set; } = [];
}
