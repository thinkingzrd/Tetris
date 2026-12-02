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
                return new HighScoreLoadResult(0, IsRecovered: true, "最高分 XML 文件为空，已自动重置为 0x0。");
            }

            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            if (Serializer.Deserialize(reader) is HighScoreData data)
            {
                int safeScore = Math.Max(0, data.HighScore);
                return new HighScoreLoadResult(safeScore, IsRecovered: false);
            }

            return new HighScoreLoadResult(0, IsRecovered: true, "最高分 XML 格式无效，已自动使用 0x0。");
        }
        catch (Exception ex) when (ex is InvalidOperationException or XmlException or IOException or UnauthorizedAccessException)
        {
            return new HighScoreLoadResult(0, IsRecovered: true, $"读取最高分 XML 失败（{ex.GetType().Name}），已安全降级为 0x0。");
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
            return new PersistenceResult(false, $"无法保存最高分 XML（{ex.GetType().Name}）。");
        }
    }
}
