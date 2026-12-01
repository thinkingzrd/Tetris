namespace Tetris.Core.Models;

/// <summary>
/// Represents the 12x16 Tetris playfield grid and collision/line-clear operations.
/// </summary>
public sealed class Board
{
    public const int DefaultWidth = 12;
    public const int DefaultHeight = 16;

    private readonly int[,] _cells;

    public int Width { get; }
    public int Height { get; }

    public Board(int width = DefaultWidth, int height = DefaultHeight)
    {
        if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;
        _cells = new int[height, width];
    }

    private Board(int[,] cells)
    {
        Height = cells.GetLength(0);
        Width = cells.GetLength(1);
        _cells = (int[,])cells.Clone();
    }

    /// <summary>
    /// Gets the cell value (0 = empty, 1..7 = TetrominoType) at (x, y).
    /// </summary>
    public int GetCell(int x, int y)
    {
        if (!IsInside(x, y))
        {
            throw new ArgumentOutOfRangeException($"({x}, {y}) is outside the {Width}x{Height} board.");
        }
        return _cells[y, x];
    }

    /// <summary>
    /// Sets a cell value directly (primarily for unit tests and scenario setup).
    /// </summary>
    public void SetCell(int x, int y, int value)
    {
        if (!IsInside(x, y))
        {
            throw new ArgumentOutOfRangeException($"({x}, {y}) is outside the {Width}x{Height} board.");
        }
        _cells[y, x] = value;
    }

    public bool IsInside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    public bool CanPlace(Tetromino piece)
    {
        ArgumentNullException.ThrowIfNull(piece);

        foreach (var cell in piece.GetCells())
        {
            if (!IsInside(cell.X, cell.Y) || _cells[cell.Y, cell.X] != 0)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Locks the given tetromino into the board grid.
    /// </summary>
    public void LockPiece(Tetromino piece)
    {
        ArgumentNullException.ThrowIfNull(piece);

        int colorId = (int)piece.Type;
        foreach (var cell in piece.GetCells())
        {
            if (IsInside(cell.X, cell.Y))
            {
                _cells[cell.Y, cell.X] = colorId;
            }
        }
    }

    /// <summary>
    /// Clears all full rows, shifts upper rows down, and returns the number of cleared lines.
    /// </summary>
    public int ClearFullLines()
    {
        int writeRow = Height - 1;
        int cleared = 0;

        for (int readRow = Height - 1; readRow >= 0; readRow--)
        {
            if (IsRowFull(readRow))
            {
                cleared++;
                continue;
            }

            if (writeRow != readRow)
            {
                for (int col = 0; col < Width; col++)
                {
                    _cells[writeRow, col] = _cells[readRow, col];
                }
            }
            writeRow--;
        }

        for (int row = writeRow; row >= 0; row--)
        {
            for (int col = 0; col < Width; col++)
            {
                _cells[row, col] = 0;
            }
        }

        return cleared;
    }

    public void Clear() => Array.Clear(_cells);

    public Board Clone() => new(_cells);

    private bool IsRowFull(int row)
    {
        for (int col = 0; col < Width; col++)
        {
            if (_cells[row, col] == 0)
            {
                return false;
            }
        }
        return true;
    }
}
