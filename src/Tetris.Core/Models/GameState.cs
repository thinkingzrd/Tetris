namespace Tetris.Core.Models;

/// <summary>
/// Self-contained, UI-independent snapshot of a Tetris game session.
/// </summary>
public sealed class GameState
{
    public Board Board { get; init; }
    public Tetromino CurrentPiece { get; set; }
    public Tetromino NextPiece { get; set; }
    public int Score { get; set; }
    public int LinesCleared { get; set; }
    public int Level { get; set; } = 1;
    public GameStatus Status { get; set; } = GameStatus.Playing;
    public int Seed { get; init; }
    public long TickCount { get; set; }

    /// <summary>
    /// Gravity drop interval in milliseconds: 800ms at Level 1, -70ms per level, min 100ms.
    /// </summary>
    public int DropIntervalMs => Math.Max(100, 800 - (Level - 1) * 70);

    /// <summary>
    /// Formats the current score in uppercase hexadecimal as required by the specification.
    /// </summary>
    public string FormattedScoreHex => $"0x{Score:X}";

    public GameState(Board board, Tetromino currentPiece, Tetromino nextPiece, int seed)
    {
        Board = board ?? throw new ArgumentNullException(nameof(board));
        CurrentPiece = currentPiece ?? throw new ArgumentNullException(nameof(currentPiece));
        NextPiece = nextPiece ?? throw new ArgumentNullException(nameof(nextPiece));
        Seed = seed;
    }

    /// <summary>
    /// Creates a deep, independent copy of the entire game state (safe for AI simulation or snapshots).
    /// </summary>
    public GameState Clone() => new(Board.Clone(), CurrentPiece.Clone(), NextPiece.Clone(), Seed)
    {
        Score = Score,
        LinesCleared = LinesCleared,
        Level = Level,
        Status = Status,
        TickCount = TickCount
    };
}
