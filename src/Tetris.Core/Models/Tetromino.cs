namespace Tetris.Core.Models;

/// <summary>
/// Immutable representation of an active or preview tetromino with position and rotation state.
/// </summary>
public sealed class Tetromino
{
    private static readonly IReadOnlyDictionary<TetrominoType, GridPoint[][]> Shapes =
        new Dictionary<TetrominoType, GridPoint[][]>
        {
            [TetrominoType.I] =
            [
                [new(0, 1), new(1, 1), new(2, 1), new(3, 1)],
                [new(2, 0), new(2, 1), new(2, 2), new(2, 3)],
                [new(0, 2), new(1, 2), new(2, 2), new(3, 2)],
                [new(1, 0), new(1, 1), new(1, 2), new(1, 3)]
            ],
            [TetrominoType.O] =
            [
                [new(1, 0), new(2, 0), new(1, 1), new(2, 1)],
                [new(1, 0), new(2, 0), new(1, 1), new(2, 1)],
                [new(1, 0), new(2, 0), new(1, 1), new(2, 1)],
                [new(1, 0), new(2, 0), new(1, 1), new(2, 1)]
            ],
            [TetrominoType.T] =
            [
                [new(1, 0), new(0, 1), new(1, 1), new(2, 1)],
                [new(1, 0), new(1, 1), new(2, 1), new(1, 2)],
                [new(0, 1), new(1, 1), new(2, 1), new(1, 2)],
                [new(1, 0), new(0, 1), new(1, 1), new(1, 2)]
            ],
            [TetrominoType.S] =
            [
                [new(1, 0), new(2, 0), new(0, 1), new(1, 1)],
                [new(1, 0), new(1, 1), new(2, 1), new(2, 2)],
                [new(1, 1), new(2, 1), new(0, 2), new(1, 2)],
                [new(0, 0), new(0, 1), new(1, 1), new(1, 2)]
            ],
            [TetrominoType.Z] =
            [
                [new(0, 0), new(1, 0), new(1, 1), new(2, 1)],
                [new(2, 0), new(1, 1), new(2, 1), new(1, 2)],
                [new(0, 1), new(1, 1), new(1, 2), new(2, 2)],
                [new(1, 0), new(0, 1), new(1, 1), new(0, 2)]
            ],
            [TetrominoType.J] =
            [
                [new(0, 0), new(0, 1), new(1, 1), new(2, 1)],
                [new(1, 0), new(2, 0), new(1, 1), new(1, 2)],
                [new(0, 1), new(1, 1), new(2, 1), new(2, 2)],
                [new(1, 0), new(1, 1), new(0, 2), new(1, 2)]
            ],
            [TetrominoType.L] =
            [
                [new(2, 0), new(0, 1), new(1, 1), new(2, 1)],
                [new(1, 0), new(1, 1), new(1, 2), new(2, 2)],
                [new(0, 1), new(1, 1), new(2, 1), new(0, 2)],
                [new(0, 0), new(1, 0), new(1, 1), new(1, 2)]
            ]
        };

    public TetrominoType Type { get; }
    public int X { get; }
    public int Y { get; }
    public int Rotation { get; }

    public Tetromino(TetrominoType type, int x, int y, int rotation = 0)
    {
        Type = type;
        X = x;
        Y = y;
        Rotation = ((rotation % 4) + 4) % 4;
    }

    /// <summary>
    /// Returns the local 4x4-box relative cells for the current rotation.
    /// </summary>
    public IReadOnlyList<GridPoint> GetLocalCells() => Shapes[Type][Rotation];

    /// <summary>
    /// Returns absolute board coordinates occupied by this tetromino.
    /// </summary>
    public IEnumerable<GridPoint> GetCells()
    {
        foreach (var cell in Shapes[Type][Rotation])
        {
            yield return new GridPoint(X + cell.X, Y + cell.Y);
        }
    }

    public Tetromino Move(int dx, int dy) => new(Type, X + dx, Y + dy, Rotation);

    public Tetromino RotateClockwise() => new(Type, X, Y, (Rotation + 1) % 4);

    public Tetromino Clone() => new(Type, X, Y, Rotation);
}
