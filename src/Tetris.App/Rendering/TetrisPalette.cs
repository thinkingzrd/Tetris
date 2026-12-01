using System.Windows.Media;
using Tetris.Core.Models;

namespace Tetris.App.Rendering;

/// <summary>
/// Frozen WPF brushes for tetrominoes, ghost preview, and empty board cells.
/// </summary>
internal static class TetrisPalette
{
    public static readonly Brush EmptyCellBrush = CreateFrozenBrush("#181C26");
    public static readonly Brush EmptyBorderBrush = CreateFrozenBrush("#232938");
    public static readonly Brush PieceBorderBrush = CreateFrozenBrush("#0D1017");
    public static readonly Brush GhostFillBrush = CreateFrozenBrush("#28FFFFFF");
    public static readonly Brush GhostBorderBrush = CreateFrozenBrush("#70FFFFFF");

    private static readonly IReadOnlyDictionary<int, Brush> PieceBrushes = new Dictionary<int, Brush>
    {
        [(int)TetrominoType.I] = CreateFrozenBrush("#00D8F6"), // Cyan
        [(int)TetrominoType.O] = CreateFrozenBrush("#F6D000"), // Yellow
        [(int)TetrominoType.T] = CreateFrozenBrush("#B548F6"), // Purple
        [(int)TetrominoType.S] = CreateFrozenBrush("#2EE56B"), // Green
        [(int)TetrominoType.Z] = CreateFrozenBrush("#F64758"), // Red
        [(int)TetrominoType.J] = CreateFrozenBrush("#3A7BFF"), // Blue
        [(int)TetrominoType.L] = CreateFrozenBrush("#FF922B")  // Orange
    };

    public static Brush GetPieceBrush(int cellValue) =>
        PieceBrushes.TryGetValue(cellValue, out var brush) ? brush : EmptyCellBrush;

    private static SolidColorBrush CreateFrozenBrush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }
}
