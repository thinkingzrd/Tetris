using Tetris.Core.AI;
using Tetris.Core.Engine;
using Tetris.Core.Models;

namespace Tetris.Tests;

public class AiPlayerTests
{
    [Fact]
    public void BoardEvaluator_ComputesHeightHolesAndBumpinessAccurately()
    {
        var board = new Board();
        // Column 0: block at y=14 (height=2), empty at y=15 -> 1 hole
        board.SetCell(0, 14, 1);
        // Column 1: block at y=15 (height=1) -> 0 holes
        board.SetCell(1, 15, 1);

        var metrics = BoardEvaluator.ComputeMetrics(board);

        Assert.Equal(3, metrics.AggregateHeight);
        Assert.Equal(1, metrics.Holes);
        // Bumpiness: |2 - 1| + |1 - 0| = 2
        Assert.Equal(2, metrics.Bumpiness);
    }

    [Fact]
    public void FindBestMove_ClearsLineWhenSingleSlotAvailable()
    {
        var board = new Board();
        // Fill bottom row (y=15) except columns 0 and 1
        for (int x = 2; x < board.Width; x++)
        {
            board.SetCell(x, 15, (int)TetrominoType.T);
        }

        // O-piece (occupies local X=1,2) can clear the bottom row if moved all the way left (X=-1)
        var current = new Tetromino(TetrominoType.O, 4, 0);
        var next = new Tetromino(TetrominoType.I, 4, 0);
        var state = new GameState(board, current, next, seed: 42);
        var engine = new GameEngine(state);
        var ai = new TetrisAiPlayer();

        var plan = ai.FindBestMove(engine.State, useTwoPly: true);
        Assert.NotNull(plan);

        foreach (var cmd in plan!.Commands)
        {
            engine.ApplyCommand(cmd);
        }

        Assert.Equal(1, engine.State.LinesCleared);
        Assert.Equal(100, engine.State.Score);
    }

    [Fact]
    public void AiPlayer_TwoPlySimulatedGame_ClearsLinesAndScoresWell()
    {
        var engine = new GameEngine(seed: 2026);
        var ai = new TetrisAiPlayer();

        for (int pieces = 0; pieces < 60 && engine.State.Status == GameStatus.Playing; pieces++)
        {
            var plan = ai.FindBestMove(engine.State, useTwoPly: true);
            Assert.NotNull(plan);

            foreach (var cmd in plan!.Commands)
            {
                engine.ApplyCommand(cmd);
            }
        }

        Assert.True(engine.State.LinesCleared > 0, "2-Ply AI should clear multiple lines over 60 pieces.");
        Assert.True(engine.State.Score >= 100);
    }
}
