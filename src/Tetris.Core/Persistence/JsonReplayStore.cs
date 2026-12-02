using System.Text.Json;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;

namespace Tetris.Core.Persistence;

/// <summary>
/// Result of loading a JSON replay file without throwing on I/O or format errors.
/// </summary>
public sealed record ReplayLoadResult(ReplayData? Data, bool Success, string? WarningMessage = null);

/// <summary>
/// Lightweight metadata for listing saved replay files in history view.
/// </summary>
public sealed record ReplaySummary(
    string FilePath,
    string FileName,
    DateTime RecordedAtUtc,
    string PlayerMode,
    int FinalScore,
    int FinalLines,
    int EventCount)
{
    public string FormattedScoreHex => $"0x{FinalScore:X}";
}

/// <summary>
/// Result of scanning a replay directory, tolerating corrupted JSON files.
/// </summary>
public sealed record ReplayListResult(
    IReadOnlyList<ReplaySummary> Items,
    int CorruptedCount = 0,
    string? WarningMessage = null);

/// <summary>
/// Fault-tolerant JSON serializer and directory manager for Tetris replay files.
/// </summary>
public sealed class JsonReplayStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public PersistenceResult Save(string filePath, ReplayData replay)
    {
        ArgumentNullException.ThrowIfNull(replay);
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new PersistenceResult(false, "录像文件路径为空。");
        }

        try
        {
            string? directory = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            string json = JsonSerializer.Serialize(replay, JsonOptions);
            File.WriteAllText(filePath, json);
            return new PersistenceResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new PersistenceResult(false, $"保存录像失败（{ex.GetType().Name}）。");
        }
    }

    public ReplayLoadResult Load(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new ReplayLoadResult(null, false, "录像文件路径为空。");
        }

        try
        {
            if (!File.Exists(filePath))
            {
                return new ReplayLoadResult(null, false, "未找到录像文件。");
            }

            string json = File.ReadAllText(filePath);
            var data = JsonSerializer.Deserialize<ReplayData>(json, JsonOptions);
            if (data is null || data.Events is null)
            {
                return new ReplayLoadResult(null, false, "录像文件为空或格式无效。");
            }

            return new ReplayLoadResult(data, true);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new ReplayLoadResult(null, false, $"加载录像失败（{ex.GetType().Name}）。");
        }
    }

    public ReplayListResult ListReplays(string directoryPath)
    {
        if (string.IsNullOrWhiteSpace(directoryPath) || !Directory.Exists(directoryPath))
        {
            return new ReplayListResult([]);
        }

        var items = new List<ReplaySummary>();
        int corruptedCount = 0;

        try
        {
            foreach (string file in Directory.EnumerateFiles(directoryPath, "*.json"))
            {
                var load = Load(file);
                if (load.Success && load.Data is not null)
                {
                    items.Add(new ReplaySummary(
                        file,
                        Path.GetFileName(file),
                        load.Data.RecordedAtUtc,
                        string.IsNullOrWhiteSpace(load.Data.PlayerMode) ? "玩家" : load.Data.PlayerMode,
                        load.Data.FinalScore,
                        load.Data.FinalLines,
                        load.Data.Events.Count));
                }
                else
                {
                    corruptedCount++;
                }
            }

            items.Sort((a, b) => b.RecordedAtUtc.CompareTo(a.RecordedAtUtc));
            string? warning = corruptedCount > 0 ? $"已跳过 {corruptedCount} 个损坏的录像文件。" : null;
            return new ReplayListResult(items, corruptedCount, warning);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new ReplayListResult([], corruptedCount, $"读取录像目录失败（{ex.GetType().Name}）。");
        }
    }

    public PersistenceResult Delete(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new PersistenceResult(false, "录像文件路径为空。");
        }

        try
        {
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            return new PersistenceResult(true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new PersistenceResult(false, $"删除录像失败（{ex.GetType().Name}）。");
        }
    }
}
