namespace Tetris.Core.Models;

/// <summary>
/// Represents the seven standard tetromino shapes; values 1-7 also serve as board cell color IDs.
/// </summary>
public enum TetrominoType
{
    I = 1,
    O = 2,
    T = 3,
    S = 4,
    Z = 5,
    J = 6,
    L = 7
}

/// <summary>
/// Immutable 2D integer coordinate on the 12x16 board (origin at top-left).
/// </summary>
public readonly record struct GridPoint(int X, int Y);
