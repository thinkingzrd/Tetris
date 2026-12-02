using Tetris.Core.Models;

namespace Tetris.Core.Interfaces;

/// <summary>
/// Core contract for the Tetris game engine, decoupled from any UI or input device.
/// </summary>
public interface IGameEngine
{
    GameState State { get; }

    event EventHandler<GameState>? StateChanged;
    event EventHandler<int>? LinesCleared;
    event EventHandler? GameOver;

    /// <summary>
    /// Computes the projected landing position of the current tetromino for ghost-piece rendering.
    /// </summary>
    Tetromino GetGhostPiece();

    /// <summary>
    /// Applies a discrete game command and returns true if the state changed.
    /// </summary>
    bool ApplyCommand(GameCommand command);

    /// <summary>
    /// Advances the game by one gravity tick and returns true if the state changed.
    /// </summary>
    bool StepTick();

    /// <summary>
    /// Resets the game to a fresh state with an optional deterministic random seed.
    /// </summary>
    void Reset(int? seed = null, bool startImmediately = true);
}
