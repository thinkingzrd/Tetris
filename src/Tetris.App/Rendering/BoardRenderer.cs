using System.Windows.Controls;
using System.Windows.Shapes;
using Tetris.Core.Models;

namespace Tetris.App.Rendering;

/// <summary>
/// Renders GameState onto pre-allocated WPF Canvas rectangle pools for zero-allocation frame updates.
/// </summary>
internal sealed class BoardRenderer
{
    private const double MainCellSize = 30.0;
    private const double PreviewCellSize = 24.0;

    private readonly Rectangle[,] _boardCells;
    private readonly Rectangle[,] _previewCells;

    public BoardRenderer(Canvas boardCanvas, Canvas previewCanvas)
    {
        ArgumentNullException.ThrowIfNull(boardCanvas);
        ArgumentNullException.ThrowIfNull(previewCanvas);

        _boardCells = InitializeGrid(boardCanvas, Board.DefaultWidth, Board.DefaultHeight, MainCellSize);
        _previewCells = InitializeGrid(previewCanvas, 4, 4, PreviewCellSize);
    }

    public void Render(GameState state, Tetromino ghostPiece)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(ghostPiece);

        // 1. Render locked cells on the 12x16 board
        for (int y = 0; y < state.Board.Height; y++)
        {
            for (int x = 0; x < state.Board.Width; x++)
            {
                int cellValue = state.Board.GetCell(x, y);
                var rect = _boardCells[y, x];
                if (cellValue == 0)
                {
                    rect.Fill = TetrisPalette.EmptyCellBrush;
                    rect.Stroke = TetrisPalette.EmptyBorderBrush;
                }
                else
                {
                    rect.Fill = TetrisPalette.GetPieceBrush(cellValue);
                    rect.Stroke = TetrisPalette.PieceBorderBrush;
                }
            }
        }

        // 2. Render ghost piece (only while playing/paused)
        if (state.Status is GameStatus.Playing or GameStatus.Paused)
        {
            foreach (var cell in ghostPiece.GetCells())
            {
                if (state.Board.IsInside(cell.X, cell.Y) && state.Board.GetCell(cell.X, cell.Y) == 0)
                {
                    var rect = _boardCells[cell.Y, cell.X];
                    rect.Fill = TetrisPalette.GhostFillBrush;
                    rect.Stroke = TetrisPalette.GhostBorderBrush;
                }
            }
        }

        // 3. Render active falling piece on top
        if (state.Status is GameStatus.Playing or GameStatus.Paused)
        {
            var activeBrush = TetrisPalette.GetPieceBrush((int)state.CurrentPiece.Type);
            foreach (var cell in state.CurrentPiece.GetCells())
            {
                if (state.Board.IsInside(cell.X, cell.Y))
                {
                    var rect = _boardCells[cell.Y, cell.X];
                    rect.Fill = activeBrush;
                    rect.Stroke = TetrisPalette.PieceBorderBrush;
                }
            }
        }

        // 4. Render 4x4 next piece preview
        RenderPreview(state.NextPiece);
    }

    private void RenderPreview(Tetromino nextPiece)
    {
        for (int y = 0; y < 4; y++)
        {
            for (int x = 0; x < 4; x++)
            {
                _previewCells[y, x].Fill = TetrisPalette.EmptyCellBrush;
                _previewCells[y, x].Stroke = TetrisPalette.EmptyBorderBrush;
            }
        }

        var brush = TetrisPalette.GetPieceBrush((int)nextPiece.Type);
        foreach (var cell in nextPiece.GetLocalCells())
        {
            if (cell.X is >= 0 and < 4 && cell.Y is >= 0 and < 4)
            {
                _previewCells[cell.Y, cell.X].Fill = brush;
                _previewCells[cell.Y, cell.X].Stroke = TetrisPalette.PieceBorderBrush;
            }
        }
    }

    private static Rectangle[,] InitializeGrid(Canvas canvas, int width, int height, double cellSize)
    {
        canvas.Children.Clear();
        canvas.Width = width * cellSize;
        canvas.Height = height * cellSize;

        var rects = new Rectangle[height, width];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                var rect = new Rectangle
                {
                    Width = cellSize,
                    Height = cellSize,
                    StrokeThickness = 1,
                    Fill = TetrisPalette.EmptyCellBrush,
                    Stroke = TetrisPalette.EmptyBorderBrush
                };
                Canvas.SetLeft(rect, x * cellSize);
                Canvas.SetTop(rect, y * cellSize);
                canvas.Children.Add(rect);
                rects[y, x] = rect;
            }
        }
        return rects;
    }
}
