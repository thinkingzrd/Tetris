using Tetris.Core.Models;

namespace Tetris.Core.AI;

/// <summary>
/// Planned move sequence from the current piece state to a target placement.
/// </summary>
public sealed record AiMovePlan(
    double HeuristicScore,
    IReadOnlyList<GameCommand> Commands);

/// <summary>
/// Traditional heuristic AI player supporting 2-Ply lookahead (Current + Next piece).
/// </summary>
public sealed class TetrisAiPlayer
{
    private static readonly int[] WallKickOffsets = [0, -1, 1];

    /// <summary>
    /// Searches all physically reachable placements and returns the best command sequence.
    /// </summary>
    public AiMovePlan? FindBestMove(GameState state, bool useTwoPly = true)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Status != GameStatus.Playing)
        {
            return null;
        }

        var candidates = EnumerateReachablePlacements(state.Board, state.CurrentPiece);
        if (candidates.Count == 0)
        {
            return null;
        }

        AiMovePlan? bestPlan = null;

        foreach (var first in candidates)
        {
            var boardAfterFirst = state.Board.Clone();
            var landedFirst = DropToBottom(boardAfterFirst, first.Piece);
            boardAfterFirst.LockPiece(landedFirst);
            int clearedFirst = boardAfterFirst.ClearFullLines();

            double score;
            if (useTwoPly)
            {
                score = EvaluateSecondPly(boardAfterFirst, state.NextPiece, clearedFirst);
            }
            else
            {
                score = BoardEvaluator.Evaluate(boardAfterFirst, clearedFirst);
            }

            if (bestPlan is null || score > bestPlan.HeuristicScore)
            {
                var commands = BuildCommands(first.Rotations, first.HorizontalSteps);
                bestPlan = new AiMovePlan(score, commands);
            }
        }

        return bestPlan;
    }

    private static double EvaluateSecondPly(Board boardAfterFirst, Tetromino nextPiece, int clearedFirst)
    {
        var spawnedNext = new Tetromino(nextPiece.Type, (boardAfterFirst.Width - 4) / 2, 0);
        if (!boardAfterFirst.CanPlace(spawnedNext))
        {
            return -1_000_000.0;
        }

        var nextCandidates = EnumerateReachablePlacements(boardAfterFirst, spawnedNext);
        if (nextCandidates.Count == 0)
        {
            return -1_000_000.0;
        }

        double bestSecondScore = double.NegativeInfinity;
        foreach (var second in nextCandidates)
        {
            var boardAfterSecond = boardAfterFirst.Clone();
            var landedSecond = DropToBottom(boardAfterSecond, second.Piece);
            boardAfterSecond.LockPiece(landedSecond);
            int clearedSecond = boardAfterSecond.ClearFullLines();

            double score = BoardEvaluator.Evaluate(boardAfterSecond, clearedFirst + clearedSecond);
            if (score > bestSecondScore)
            {
                bestSecondScore = score;
            }
        }

        return bestSecondScore;
    }

    private static List<(Tetromino Piece, int Rotations, int HorizontalSteps)> EnumerateReachablePlacements(
        Board board,
        Tetromino startPiece)
    {
        var results = new List<(Tetromino, int, int)>();
        var rotatedPiece = startPiece.Clone();

        for (int rot = 0; rot < 4; rot++)
        {
            if (rot > 0)
            {
                var kicked = TryRotateWithWallKick(board, rotatedPiece);
                if (kicked is null)
                {
                    break;
                }
                rotatedPiece = kicked;
            }

            // Center (0 horizontal steps)
            if (board.CanPlace(rotatedPiece))
            {
                results.Add((rotatedPiece, rot, 0));
            }

            // Slide left
            var leftPiece = rotatedPiece;
            int leftSteps = 0;
            while (true)
            {
                var candidate = leftPiece.Move(-1, 0);
                if (!board.CanPlace(candidate)) break;
                leftPiece = candidate;
                leftSteps--;
                results.Add((leftPiece, rot, leftSteps));
            }

            // Slide right
            var rightPiece = rotatedPiece;
            int rightSteps = 0;
            while (true)
            {
                var candidate = rightPiece.Move(1, 0);
                if (!board.CanPlace(candidate)) break;
                rightPiece = candidate;
                rightSteps++;
                results.Add((rightPiece, rot, rightSteps));
            }
        }

        return results;
    }

    private static Tetromino? TryRotateWithWallKick(Board board, Tetromino piece)
    {
        var rotated = piece.RotateClockwise();
        foreach (int offsetX in WallKickOffsets)
        {
            var candidate = offsetX == 0 ? rotated : rotated.Move(offsetX, 0);
            if (board.CanPlace(candidate))
            {
                return candidate;
            }
        }
        return null;
    }

    private static Tetromino DropToBottom(Board board, Tetromino piece)
    {
        var current = piece;
        while (true)
        {
            var next = current.Move(0, 1);
            if (!board.CanPlace(next))
            {
                return current;
            }
            current = next;
        }
    }

    private static List<GameCommand> BuildCommands(int rotations, int horizontalSteps)
    {
        var commands = new List<GameCommand>(rotations + Math.Abs(horizontalSteps) + 1);
        for (int i = 0; i < rotations; i++)
        {
            commands.Add(GameCommand.RotateClockwise);
        }

        var moveCmd = horizontalSteps < 0 ? GameCommand.MoveLeft : GameCommand.MoveRight;
        for (int i = 0; i < Math.Abs(horizontalSteps); i++)
        {
            commands.Add(moveCmd);
        }

        commands.Add(GameCommand.HardDrop);
        return commands;
    }
}
