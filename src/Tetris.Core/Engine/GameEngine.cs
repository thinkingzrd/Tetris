using Tetris.Core.Interfaces;
using Tetris.Core.Models;

namespace Tetris.Core.Engine;

/// <summary>
/// Deterministic, UI-independent Tetris game engine using 7-bag randomization.
/// </summary>
public sealed class GameEngine : IGameEngine
{
    private static readonly int[] WallKickOffsets = [0, -1, 1];
    private static readonly TetrominoType[] AllTypes = Enum.GetValues<TetrominoType>();

    private Random _random;
    private readonly Queue<TetrominoType> _bag = new();

    public GameState State { get; private set; }

    public event EventHandler<GameState>? StateChanged;
    public event EventHandler<int>? LinesCleared;
    public event EventHandler? GameOver;

    public GameEngine(int? seed = null, bool startImmediately = true)
    {
        int resolvedSeed = seed ?? Random.Shared.Next();
        _random = new Random(resolvedSeed);
        State = CreateInitialState(resolvedSeed, startImmediately);
    }

    /// <summary>
    /// Initializes an engine from an existing independent GameState snapshot.
    /// </summary>
    public GameEngine(GameState initialState)
    {
        ArgumentNullException.ThrowIfNull(initialState);
        State = initialState.Clone();
        _random = new Random(State.Seed);
    }

    public Tetromino GetGhostPiece()
    {
        var ghost = State.CurrentPiece.Clone();
        while (true)
        {
            var next = ghost.Move(0, 1);
            if (!State.Board.CanPlace(next))
            {
                return ghost;
            }
            ghost = next;
        }
    }

    public bool ApplyCommand(GameCommand command)
    {
        if (command == GameCommand.Start)
        {
            if (State.Status == GameStatus.Ready)
            {
                State.Status = GameStatus.Playing;
                StateChanged?.Invoke(this, State);
                return true;
            }
            return false;
        }

        if (command == GameCommand.Restart)
        {
            Reset();
            return true;
        }

        if (command == GameCommand.EndGame)
        {
            if (State.Status is GameStatus.Playing or GameStatus.Paused)
            {
                State.Status = GameStatus.GameOver;
                GameOver?.Invoke(this, EventArgs.Empty);
                StateChanged?.Invoke(this, State);
                return true;
            }
            return false;
        }

        if (command == GameCommand.TogglePause)
        {
            if (State.Status == GameStatus.Playing)
            {
                State.Status = GameStatus.Paused;
                StateChanged?.Invoke(this, State);
                return true;
            }

            if (State.Status == GameStatus.Paused)
            {
                State.Status = GameStatus.Playing;
                StateChanged?.Invoke(this, State);
                return true;
            }

            return false;
        }

        if (State.Status != GameStatus.Playing)
        {
            return false;
        }

        bool changed = command switch
        {
            GameCommand.MoveLeft => TryMove(-1, 0),
            GameCommand.MoveRight => TryMove(1, 0),
            GameCommand.SoftDrop => DropOneStepOrLock(),
            GameCommand.HardDrop => PerformHardDrop(),
            GameCommand.RotateClockwise => TryRotateWithWallKick(),
            _ => false
        };

        if (changed)
        {
            StateChanged?.Invoke(this, State);
        }

        return changed;
    }

    public bool StepTick()
    {
        if (State.Status != GameStatus.Playing)
        {
            return false;
        }

        State.TickCount++;
        bool changed = DropOneStepOrLock();
        if (changed)
        {
            StateChanged?.Invoke(this, State);
        }
        return changed;
    }

    public void Reset(int? seed = null, bool startImmediately = true)
    {
        int resolvedSeed = seed ?? Random.Shared.Next();
        _random = new Random(resolvedSeed);
        _bag.Clear();
        State = CreateInitialState(resolvedSeed, startImmediately);
        StateChanged?.Invoke(this, State);
    }

    private GameState CreateInitialState(int seed, bool startImmediately = true)
    {
        var board = new Board();
        var current = SpawnPiece(NextTypeFromBag(), board.Width);
        var next = SpawnPiece(NextTypeFromBag(), board.Width);
        var state = new GameState(board, current, next, seed)
        {
            Status = startImmediately ? GameStatus.Playing : GameStatus.Ready
        };

        if (!board.CanPlace(current))
        {
            state.Status = GameStatus.GameOver;
        }

        return state;
    }

    private bool TryMove(int dx, int dy)
    {
        var moved = State.CurrentPiece.Move(dx, dy);
        if (!State.Board.CanPlace(moved))
        {
            return false;
        }

        State.CurrentPiece = moved;
        return true;
    }

    private bool TryRotateWithWallKick()
    {
        var rotated = State.CurrentPiece.RotateClockwise();
        foreach (int offsetX in WallKickOffsets)
        {
            var candidate = offsetX == 0 ? rotated : rotated.Move(offsetX, 0);
            if (State.Board.CanPlace(candidate))
            {
                State.CurrentPiece = candidate;
                return true;
            }
        }

        return false;
    }

    private bool DropOneStepOrLock()
    {
        if (TryMove(0, 1))
        {
            return true;
        }

        LockAndSpawnNext();
        return true;
    }

    private bool PerformHardDrop()
    {
        State.CurrentPiece = GetGhostPiece();
        LockAndSpawnNext();
        return true;
    }

    private void LockAndSpawnNext()
    {
        State.Board.LockPiece(State.CurrentPiece);
        int cleared = State.Board.ClearFullLines();

        if (cleared > 0)
        {
            State.LinesCleared += cleared;
            State.Score += 100 * cleared;
            State.Level = 1 + State.LinesCleared / 10;
            LinesCleared?.Invoke(this, cleared);
        }

        State.CurrentPiece = State.NextPiece;
        State.NextPiece = SpawnPiece(NextTypeFromBag(), State.Board.Width);

        if (!State.Board.CanPlace(State.CurrentPiece))
        {
            State.Status = GameStatus.GameOver;
            GameOver?.Invoke(this, EventArgs.Empty);
        }
    }

    private TetrominoType NextTypeFromBag()
    {
        if (_bag.Count == 0)
        {
            var shuffled = (TetrominoType[])AllTypes.Clone();
            for (int i = shuffled.Length - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
            }

            foreach (var type in shuffled)
            {
                _bag.Enqueue(type);
            }
        }

        return _bag.Dequeue();
    }

    private static Tetromino SpawnPiece(TetrominoType type, int boardWidth)
    {
        int spawnX = (boardWidth - 4) / 2;
        return new Tetromino(type, spawnX, 0);
    }
}
