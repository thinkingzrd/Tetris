using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// Evaluates a Tetris board state using classic heuristic features:
/// aggregate height, cleared lines, holes, and surface bumpiness.
/// </summary>
public static class BoardEvaluator
{
    private const double HeightWeight = -0.510066;
    private const double LinesWeight = 0.760666;
    private const double HolesWeight = -0.756630;
    private const double BumpinessWeight = -0.184483;

    public readonly record struct BoardMetrics(
        int AggregateHeight,
        int Holes,
        int Bumpiness);

    public static BoardMetrics ComputeMetrics(Board board)
    {
        ArgumentNullException.ThrowIfNull(board);

        int width = board.Width;
        int height = board.Height;
        Span<int> colHeights = stackalloc int[width];

        int aggregateHeight = 0;
        int holes = 0;

        for (int x = 0; x < width; x++)
        {
            int colHeight = 0;
            bool seenBlock = false;

            for (int y = 0; y < height; y++)
            {
                if (board.GetCell(x, y) != 0)
                {
                    if (!seenBlock)
                    {
                        colHeight = height - y;
                        seenBlock = true;
                    }
                }
                else if (seenBlock)
                {
                    holes++;
                }
            }

            colHeights[x] = colHeight;
            aggregateHeight += colHeight;
        }

        int bumpiness = 0;
        for (int x = 0; x < width - 1; x++)
        {
            bumpiness += Math.Abs(colHeights[x] - colHeights[x + 1]);
        }

        return new BoardMetrics(aggregateHeight, holes, bumpiness);
    }

    public static double Evaluate(Board board, int linesCleared)
    {
        var metrics = ComputeMetrics(board);
        return (HeightWeight * metrics.AggregateHeight)
             + (LinesWeight * linesCleared)
             + (HolesWeight * metrics.Holes)
             + (BumpinessWeight * metrics.Bumpiness);
    }
}
