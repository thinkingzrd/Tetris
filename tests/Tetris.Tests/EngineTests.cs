using Tetris.Core.Engine;
using Tetris.Core.Models;

namespace Tetris.Tests;

public class EngineTests
{
    [Fact]
    public void Board_DefaultDimensions_Are12By16()
    {
        var board = new Board();
        Assert.Equal(12, board.Width);
        Assert.Equal(16, board.Height);
    }

    [Fact]
    public void MoveLeft_AtLeftBoundary_ReturnsFalseAndDoesNotMove()
    {
        var board = new Board();
        var piece = new Tetromino(TetrominoType.O, -1, 0); // O occupies local X=1,2 -> board X=0,1
        var state = new GameState(board, piece, new Tetromino(TetrominoType.I, 4, 0), seed: 42);
        var engine = new GameEngine(state);

        bool moved = engine.ApplyCommand(GameCommand.MoveLeft);

        Assert.False(moved);
        Assert.Equal(-1, engine.State.CurrentPiece.X);
    }

    [Fact]
    public void MoveRight_IntoOccupiedCell_ReturnsFalse()
    {
        var board = new Board();
        board.SetCell(5, 1, (int)TetrominoType.T);
        var piece = new Tetromino(TetrominoType.O, 2, 0); // occupies X=3,4 at Y=0,1
        var state = new GameState(board, piece, new Tetromino(TetrominoType.I, 4, 0), seed: 42);
        var engine = new GameEngine(state);

        bool moved = engine.ApplyCommand(GameCommand.MoveRight);

        Assert.False(moved);
        Assert.Equal(2, engine.State.CurrentPiece.X);
    }

    [Fact]
    public void RotateClockwise_NearLeftWall_AppliesWallKick()
    {
        var board = new Board();
        // Vertical I-piece at X=-1 (occupies board X=0 in rotation 3); rotating to horizontal needs X+1 kick
        var piece = new Tetromino(TetrominoType.I, -1, 2, rotation: 3);
        var state = new GameState(board, piece, new Tetromino(TetrominoType.O, 4, 0), seed: 42);
        var engine = new GameEngine(state);

        bool rotated = engine.ApplyCommand(GameCommand.RotateClockwise);

        Assert.True(rotated);
        Assert.Equal(0, engine.State.CurrentPiece.Rotation);
        Assert.Equal(0, engine.State.CurrentPiece.X);
        Assert.True(board.CanPlace(engine.State.CurrentPiece));
    }

    [Fact]
    public void RotateClockwise_WhenCompletelyBlocked_ReturnsFalse()
    {
        var board = new Board();
        var piece = new Tetromino(TetrominoType.T, 4, 5, rotation: 0);
        // Block bottom cell (5,7) and adjacent cells so kick cannot succeed
        board.SetCell(5, 7, 1);
        board.SetCell(4, 7, 1);
        board.SetCell(6, 7, 1);
        var state = new GameState(board, piece, new Tetromino(TetrominoType.O, 4, 0), seed: 42);
        var engine = new GameEngine(state);

        bool rotated = engine.ApplyCommand(GameCommand.RotateClockwise);

        Assert.False(rotated);
        Assert.Equal(0, engine.State.CurrentPiece.Rotation);
    }

    [Fact]
    public void HardDrop_ClearsTwoLines_Awards200PointsAndFormatsHex()
    {
        var board = new Board();
        // Fill rows 14 and 15 except columns 5 and 6
        for (int row = 14; row <= 15; row++)
        {
            for (int col = 0; col < board.Width; col++)
            {
                if (col is not (5 or 6))
                {
                    board.SetCell(col, row, (int)TetrominoType.L);
                }
            }
        }

        // O-piece at X=4 occupies columns 5 and 6
        var piece = new Tetromino(TetrominoType.O, 4, 0);
        var state = new GameState(board, piece, new Tetromino(TetrominoType.I, 4, 0), seed: 42);
        var engine = new GameEngine(state);

        engine.ApplyCommand(GameCommand.HardDrop);

        Assert.Equal(2, engine.State.LinesCleared);
        Assert.Equal(200, engine.State.Score);
        Assert.Equal("0xC8", engine.State.FormattedScoreHex);
    }

    [Fact]
    public void LevelUp_EveryTenLines_ReducesDropIntervalWithMinimum100Ms()
    {
        var board = new Board();
        var state = new GameState(board, new Tetromino(TetrominoType.O, 4, 0), new Tetromino(TetrominoType.I, 4, 0), seed: 1);

        Assert.Equal(1, state.Level);
        Assert.Equal(800, state.DropIntervalMs);

        state.Level = 2;
        Assert.Equal(730, state.DropIntervalMs);

        state.Level = 15;
        Assert.Equal(100, state.DropIntervalMs);
    }

    [Fact]
    public void GameState_Clone_IsCompletelyIndependent()
    {
        var engine = new GameEngine(seed: 123);
        var snapshot = engine.State.Clone();

        engine.ApplyCommand(GameCommand.HardDrop);
        snapshot.Board.SetCell(0, 15, (int)TetrominoType.Z);
        snapshot.Score = 9999;

        Assert.NotEqual(snapshot.Score, engine.State.Score);
        Assert.Equal(0, engine.State.Board.GetCell(0, 15));
    }

    [Fact]
    public void TogglePause_BlocksGameplayCommandsUntilResumed()
    {
        var engine = new GameEngine(seed: 77);
        int startX = engine.State.CurrentPiece.X;

        Assert.True(engine.ApplyCommand(GameCommand.TogglePause));
        Assert.Equal(GameStatus.Paused, engine.State.Status);
        Assert.False(engine.ApplyCommand(GameCommand.MoveLeft));
        Assert.False(engine.StepTick());
        Assert.Equal(startX, engine.State.CurrentPiece.X);

        Assert.True(engine.ApplyCommand(GameCommand.TogglePause));
        Assert.Equal(GameStatus.Playing, engine.State.Status);
        Assert.True(engine.ApplyCommand(GameCommand.MoveLeft));
        Assert.Equal(startX - 1, engine.State.CurrentPiece.X);
    }

    [Fact]
    public void GameOver_WhenSpawnAreaIsBlocked_SetsGameOverStatus()
    {
        var board = new Board();
        // Fill top rows at spawn columns so next piece cannot be placed
        for (int col = 4; col <= 7; col++)
        {
            board.SetCell(col, 0, (int)TetrominoType.J);
            board.SetCell(col, 1, (int)TetrominoType.J);
        }

        var piece = new Tetromino(TetrominoType.O, 0, 14);
        var state = new GameState(board, piece, new Tetromino(TetrominoType.T, 4, 0), seed: 9);
        var engine = new GameEngine(state);

        bool gameOverFired = false;
        engine.GameOver += (_, _) => gameOverFired = true;

        engine.ApplyCommand(GameCommand.HardDrop);

        Assert.Equal(GameStatus.GameOver, engine.State.Status);
        Assert.True(gameOverFired);
    }

    [Fact]
    public void StartCommand_TransitionsFromReadyToPlaying()
    {
        var engine = new GameEngine(seed: 55, startImmediately: false);

        Assert.Equal(GameStatus.Ready, engine.State.Status);
        Assert.False(engine.ApplyCommand(GameCommand.MoveLeft));

        Assert.True(engine.ApplyCommand(GameCommand.Start));
        Assert.Equal(GameStatus.Playing, engine.State.Status);
        Assert.True(engine.ApplyCommand(GameCommand.MoveLeft));
    }

    [Fact]
    public void EndGameCommand_ForcesGameOverAndFiresEvent()
    {
        var engine = new GameEngine(seed: 88);
        bool fired = false;
        engine.GameOver += (_, _) => fired = true;

        Assert.True(engine.ApplyCommand(GameCommand.EndGame));
        Assert.Equal(GameStatus.GameOver, engine.State.Status);
        Assert.True(fired);
        Assert.False(engine.ApplyCommand(GameCommand.EndGame));
    }

    [Fact]
    public void DeterministicSeed_SameSeedAndCommands_ProduceIdenticalStates()
    {
        var engine1 = new GameEngine(seed: 2026);
        var engine2 = new GameEngine(seed: 2026);

        GameCommand[] sequence =
        [
            GameCommand.MoveLeft,
            GameCommand.RotateClockwise,
            GameCommand.SoftDrop,
            GameCommand.HardDrop,
            GameCommand.MoveRight,
            GameCommand.HardDrop
        ];

        foreach (var cmd in sequence)
        {
            engine1.ApplyCommand(cmd);
            engine2.ApplyCommand(cmd);
        }

        Assert.Equal(engine1.State.Score, engine2.State.Score);
        Assert.Equal(engine1.State.LinesCleared, engine2.State.LinesCleared);
        Assert.Equal(engine1.State.CurrentPiece.Type, engine2.State.CurrentPiece.Type);
        Assert.Equal(engine1.State.NextPiece.Type, engine2.State.NextPiece.Type);

        for (int y = 0; y < Board.DefaultHeight; y++)
        {
            for (int x = 0; x < Board.DefaultWidth; x++)
            {
                Assert.Equal(engine1.State.Board.GetCell(x, y), engine2.State.Board.GetCell(x, y));
            }
        }
    }
}
