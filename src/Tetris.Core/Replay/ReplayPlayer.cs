using Tetris.Core.Engine;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;

namespace Tetris.Core.Replay;

/// <summary>
/// Deterministic replay driver that feeds recorded events into a seeded GameEngine with pause and speed support.
/// </summary>
public sealed class ReplayPlayer
{
    private readonly ReplayData _replay;
    private readonly GameEngine _engine;
    private int _nextIndex;
    private double _elapsedMs;

    public IGameEngine Engine => _engine;
    public double PlaybackSpeed { get; set; } = 1.0;
    public bool IsPaused { get; set; }
    public bool IsCompleted => _nextIndex >= _replay.Events.Count;
    public int ProcessedEvents => _nextIndex;
    public int TotalEvents => _replay.Events.Count;

    public ReplayPlayer(ReplayData replay)
    {
        _replay = replay ?? throw new ArgumentNullException(nameof(replay));
        _engine = new GameEngine(_replay.Seed);
    }

    /// <summary>
    /// Advances replay time by deltaMs scaled by PlaybackSpeed and executes all due events.
    /// </summary>
    public bool AdvanceBy(double deltaMs)
    {
        if (IsPaused || IsCompleted || deltaMs <= 0)
        {
            return false;
        }

        double speed = Math.Clamp(PlaybackSpeed, 0.25, 8.0);
        _elapsedMs += deltaMs * speed;

        bool anyExecuted = false;
        while (_nextIndex < _replay.Events.Count && _replay.Events[_nextIndex].ElapsedMs <= _elapsedMs)
        {
            var ev = _replay.Events[_nextIndex++];
            if (ev.IsGravityTick)
            {
                _engine.StepTick();
            }
            else if (ev.Command.HasValue)
            {
                _engine.ApplyCommand(ev.Command.Value);
            }
            anyExecuted = true;
        }

        return anyExecuted;
    }

    public void Restart()
    {
        _nextIndex = 0;
        _elapsedMs = 0;
        IsPaused = false;
        _engine.Reset(_replay.Seed);
    }
}
