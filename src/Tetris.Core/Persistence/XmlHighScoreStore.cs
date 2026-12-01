using System.Xml;
using System.Xml.Serialization;
using Tetris.Core.Interfaces;

namespace Tetris.Core.Persistence;

/// <summary>
/// Serializable XML payload for the local high-score file.
/// </summary>
[XmlRoot("TetrisHighScore")]
public sealed class HighScoreData
{
    public int HighScore { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>
/// Fault-tolerant XML high-score store that gracefully handles missing, corrupted, locked, or read-only files.
/// </summary>
public sealed class XmlHighScoreStore : IHighScoreStore
{
    private static readonly XmlSerializer Serializer = new(typeof(HighScoreData));
    private readonly string _filePath;

    public XmlHighScoreStore(string? filePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(filePath)
            ? Path.Combine(AppContext.BaseDirectory, "highscore.xml")
            : filePath;
    }

    public HighScoreLoadResult LoadHighScore()
    {
        try
        {
            if (!File.Exists(_filePath))
            {
                return new HighScoreLoadResult(0, IsRecovered: false);
            }

            using var stream = new FileStream(_filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length == 0)
            {
                return new HighScoreLoadResult(0, IsRecovered: true, "High score XML was empty; reset to 0x0.");
            }

            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            if (Serializer.Deserialize(reader) is HighScoreData data)
            {
                int safeScore = Math.Max(0, data.HighScore);
                return new HighScoreLoadResult(safeScore, IsRecovered: false);
            }

            return new HighScoreLoadResult(0, IsRecovered: true, "High score XML was invalid; using 0x0.");
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException or IOException or UnauthorizedAccessException)
        {
            return new HighScoreLoadResult(0, IsRecovered: true, $"Could not read high score XML ({ex.GetType().Name}); using 0x0.");
        }
    }

    public PersistenceResult SaveHighScore(int score)
    {
        int safeScore = Math.Max(0, score);
        try
        {
            string? directory = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var payload = new HighScoreData
            {
                HighScore = safeScore,
                UpdatedAtUtc = DateTime.UtcNow
            };

            using var stream = new FileStream(_filePath, FileMode.Create, FileAccess.Write, FileShare.None);
            Serializer.Serialize(stream, payload);
            return new PersistenceResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            return new PersistenceResult(false, $"Could not save high score XML ({ex.GetType().Name}).");
        }
    }
}
