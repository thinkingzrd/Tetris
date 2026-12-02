using Tetris.Core.Engine;
using Tetris.Core.Models;
using Tetris.Core.Persistence;
using Tetris.Core.Replay;

namespace Tetris.Tests;

public sealed class ReplayTests : IDisposable
{
    private readonly string _tempDir;

    public ReplayTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tetris_replay_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    [Fact]
    public void ReplayPlayer_WithRecordedSeedAndEvents_ReproducesExactFinalState()
    {
        const int seed = 1337;
        var liveEngine = new GameEngine(seed);
        var recorder = new ReplayRecorder(seed);

        (long ms, GameCommand? cmd, bool tick)[] script =
        [
            (100, GameCommand.MoveLeft, false),
            (200, GameCommand.RotateClockwise, false),
            (400, null, true),
            (500, GameCommand.HardDrop, false),
            (700, GameCommand.MoveRight, false),
            (900, GameCommand.HardDrop, false)
        ];

        foreach (var step in script)
        {
            if (step.tick)
            {
                liveEngine.StepTick();
                recorder.RecordTick(step.ms);
            }
            else if (step.cmd.HasValue && liveEngine.ApplyCommand(step.cmd.Value))
            {
                recorder.RecordCommand(step.ms, step.cmd.Value);
            }
        }

        var snapshot = recorder.BuildSnapshot(liveEngine.State.Score, liveEngine.State.LinesCleared);
        string path = Path.Combine(_tempDir, "match.json");
        var store = new JsonReplayStore();
        Assert.True(store.Save(path, snapshot).Success);

        var loaded = store.Load(path);
        Assert.True(loaded.Success);
        Assert.NotNull(loaded.Data);

        var player = new ReplayPlayer(loaded.Data!);
        player.AdvanceBy(1000);

        Assert.True(player.IsCompleted);
        Assert.Equal(liveEngine.State.Score, player.Engine.State.Score);
        Assert.Equal(liveEngine.State.LinesCleared, player.Engine.State.LinesCleared);
        Assert.Equal(liveEngine.State.CurrentPiece.Type, player.Engine.State.CurrentPiece.Type);

        for (int y = 0; y < Board.DefaultHeight; y++)
        {
            for (int x = 0; x < Board.DefaultWidth; x++)
            {
                Assert.Equal(liveEngine.State.Board.GetCell(x, y), player.Engine.State.Board.GetCell(x, y));
            }
        }
    }

    [Fact]
    public void ReplayPlayer_SupportsPauseAndSpeedMultiplier()
    {
        var data = new ReplayData
        {
            Seed = 99,
            Events =
            [
                new ReplayEvent(100, IsGravityTick: false, GameCommand.HardDrop),
                new ReplayEvent(400, IsGravityTick: false, GameCommand.HardDrop)
            ]
        };

        var player = new ReplayPlayer(data) { PlaybackSpeed = 2.0 };

        // At 2x speed, 100ms real time = 200ms replay time -> executes first event (100ms), not second (400ms)
        player.AdvanceBy(100);
        Assert.Equal(1, player.ProcessedEvents);
        Assert.False(player.IsCompleted);

        // While paused, advancing time does nothing
        player.IsPaused = true;
        player.AdvanceBy(500);
        Assert.Equal(1, player.ProcessedEvents);

        // Resume at 2x: 100ms real time = +200ms -> reaches 400ms total and completes
        player.IsPaused = false;
        player.AdvanceBy(100);
        Assert.Equal(2, player.ProcessedEvents);
        Assert.True(player.IsCompleted);
    }

    [Fact]
    public void JsonReplayStore_WhenFileCorrupted_ReturnsFailureWithoutThrowing()
    {
        string path = Path.Combine(_tempDir, "broken.json");
        File.WriteAllText(path, "{ invalid json");
        var store = new JsonReplayStore();

        var result = store.Load(path);

        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.NotNull(result.WarningMessage);
    }

    [Fact]
    public void JsonReplayStore_ListAndDelete_SkipsCorruptedFiles()
    {
        var store = new JsonReplayStore();
        string validPath = Path.Combine(_tempDir, "valid.json");
        string brokenPath = Path.Combine(_tempDir, "broken.json");

        store.Save(validPath, new ReplayData { Seed = 10, PlayerMode = "AI", FinalScore = 300, FinalLines = 3 });
        File.WriteAllText(brokenPath, "{ broken");

        var list = store.ListReplays(_tempDir);
        Assert.Single(list.Items);
        Assert.Equal("AI", list.Items[0].PlayerMode);
        Assert.Equal(1, list.CorruptedCount);

        Assert.True(store.Delete(validPath).Success);
        Assert.False(File.Exists(validPath));
    }
}
