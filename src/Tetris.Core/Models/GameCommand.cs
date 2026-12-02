namespace Tetris.Core.Models;

/// <summary>
/// Discrete player/AI/replay input commands consumed by the game engine.
/// </summary>
public enum GameCommand
{
    Start,
    MoveLeft,
    MoveRight,
    SoftDrop,
    HardDrop,
    RotateClockwise,
    TogglePause,
    EndGame,
    Restart
}

/// <summary>
/// Lifecycle status of a Tetris game session.
/// </summary>
public enum GameStatus
{
    Ready,
    Playing,
    Paused,
    GameOver
}
