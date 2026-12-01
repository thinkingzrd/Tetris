using Tetris.Core.Persistence;

namespace Tetris.Tests;

public sealed class XmlHighScoreStoreTests : IDisposable
{
    private readonly string _tempDir;

    public XmlHighScoreStoreTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"tetris_xml_test_{Guid.NewGuid():N}");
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
    public void LoadHighScore_WhenFileMissing_ReturnsZeroWithoutWarning()
    {
        var store = new XmlHighScoreStore(Path.Combine(_tempDir, "missing.xml"));

        var result = store.LoadHighScore();

        Assert.Equal(0, result.HighScore);
        Assert.False(result.IsRecovered);
        Assert.Null(result.WarningMessage);
    }

    [Fact]
    public void SaveAndLoadHighScore_RoundTripsScore()
    {
        string path = Path.Combine(_tempDir, "highscore.xml");
        var store = new XmlHighScoreStore(path);

        var saveResult = store.SaveHighScore(1200);
        var loadResult = store.LoadHighScore();

        Assert.True(saveResult.Success);
        Assert.Equal(1200, loadResult.HighScore);
        Assert.False(loadResult.IsRecovered);
    }

    [Fact]
    public void LoadHighScore_WhenXmlCorrupted_RecoversGracefullyToZero()
    {
        string path = Path.Combine(_tempDir, "corrupted.xml");
        File.WriteAllText(path, "<TetrisHighScore><BrokenXml");
        var store = new XmlHighScoreStore(path);

        var result = store.LoadHighScore();

        Assert.Equal(0, result.HighScore);
        Assert.True(result.IsRecovered);
        Assert.NotNull(result.WarningMessage);
    }

    [Fact]
    public void SaveHighScore_WhenFileIsReadOnly_ReturnsFailureWithoutThrowing()
    {
        string path = Path.Combine(_tempDir, "readonly.xml");
        File.WriteAllText(path, "<TetrisHighScore><HighScore>500</HighScore></TetrisHighScore>");
        File.SetAttributes(path, FileAttributes.ReadOnly);
        var store = new XmlHighScoreStore(path);

        var result = store.SaveHighScore(900);

        Assert.False(result.Success);
        Assert.NotNull(result.WarningMessage);
    }

    [Fact]
    public void SaveHighScore_WhenFileIsLocked_ReturnsFailureWithoutThrowing()
    {
        string path = Path.Combine(_tempDir, "locked.xml");
        using var lockStream = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var store = new XmlHighScoreStore(path);

        var result = store.SaveHighScore(300);

        Assert.False(result.Success);
        Assert.NotNull(result.WarningMessage);
    }
}
