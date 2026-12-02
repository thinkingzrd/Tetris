using Tetris.Core.Persistence;

namespace Tetris.Tests;

public sealed class SqliteScoreRepositoryTests : IDisposable
{
    private readonly string _tempDir;

    public SqliteScoreRepositoryTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tetris_sqlite_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                foreach (var file in Directory.GetFiles(_tempDir))
                {
                    File.SetAttributes(file, FileAttributes.Normal);
                }
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Best-effort cleanup
        }
    }

    [Fact]
    public void GetTopScores_WhenDatabaseMissing_ReturnsEmptyWithoutDegradation()
    {
        var repo = new SqliteScoreRepository(Path.Combine(_tempDir, "missing.db"));

        var result = repo.GetTopScores();

        Assert.Empty(result.Records);
        Assert.False(result.IsDegraded);
    }

    [Fact]
    public void AddScoreAndGetTopScores_ReturnsDescendingLeaderboard()
    {
        var repo = new SqliteScoreRepository(Path.Combine(_tempDir, "scores.db"));

        Assert.True(repo.AddScore(200, 2, 1, "玩家", "r1.json").Success);
        Assert.True(repo.AddScore(800, 8, 1, "AI", "r2.json").Success);
        Assert.True(repo.AddScore(500, 5, 1, "玩家", null).Success);

        var leaderboard = repo.GetTopScores(limit: 2);
        var history = repo.GetRecentHistory(limit: 10);
        var best = repo.GetBestScore();

        Assert.False(leaderboard.IsDegraded);
        Assert.Equal(2, leaderboard.Records.Count);
        Assert.Equal(800, leaderboard.Records[0].Score);
        Assert.Equal("AI", leaderboard.Records[0].PlayerMode);
        Assert.Equal("r2.json", leaderboard.Records[0].ReplayFileName);
        Assert.Equal("0x320", leaderboard.Records[0].FormattedScoreHex);
        Assert.Equal(500, leaderboard.Records[1].Score);
        Assert.Equal("玩家", leaderboard.Records[1].PlayerMode);
        Assert.Equal(800, best.HighScore);
        Assert.Equal(3, history.Records.Count);
        Assert.Equal(500, history.Records[0].Score);
    }

    [Fact]
    public void GetTopScores_WhenDatabaseCorrupted_DegradesGracefullyWithoutThrowing()
    {
        string dbPath = Path.Combine(_tempDir, "corrupted.db");
        File.WriteAllText(dbPath, "NOT A VALID SQLITE DATABASE FILE");
        var repo = new SqliteScoreRepository(dbPath);

        var leaderboard = repo.GetTopScores();
        var addResult = repo.AddScore(100, 1, 1);

        Assert.True(leaderboard.IsDegraded);
        Assert.Empty(leaderboard.Records);
        Assert.False(addResult.Success);
        Assert.NotNull(addResult.WarningMessage);
    }
}
