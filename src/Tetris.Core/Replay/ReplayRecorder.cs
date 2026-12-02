using Tetris.Core.Models;

namespace Tetris.Core.Replay;

/// <summary>
/// Captures deterministic game events (seed, gravity ticks, and player commands) for later replay.
/// </summary>
public sealed class ReplayRecorder
{
    private ReplayData _data;

    public bool IsRecording { get; private set; }

    public ReplayRecorder(int seed)
    {
        _data = new ReplayData { Seed = seed };
        IsRecording = true;
    }

    public void Reset(int seed)
    {
        _data = new ReplayData { Seed = seed };
        IsRecording = true;
    }

    public void RecordTick(long elapsedMs)
    {
        if (!IsRecording) return;
        _data.Events.Add(new ReplayEvent(Math.Max(0, elapsedMs), IsGravityTick: true));
    }

    public void RecordCommand(long elapsedMs, GameCommand command)
    {
        if (!IsRecording) return;
        if (command is GameCommand.TogglePause or GameCommand.Restart) return;

        _data.Events.Add(new ReplayEvent(Math.Max(0, elapsedMs), IsGravityTick: false, command));
    }

    public ReplayData BuildSnapshot(int finalScore, int finalLines, string playerMode = "玩家")
    {
        return new ReplayData
        {
            Seed = _data.Seed,
            RecordedAtUtc = _data.RecordedAtUtc,
            PlayerMode = string.IsNullOrWhiteSpace(playerMode) ? "玩家" : playerMode,
            FinalScore = finalScore,
            FinalLines = finalLines,
            Events = [.. _data.Events]
        };
    }

    public void Stop() => IsRecording = false;
}
