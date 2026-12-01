using System.Text.Json;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;

namespace Tetris.Core.Persistence;

/// <summary>
/// Result of loading a JSON replay file without throwing on I/O or format errors.
/// </summary>
public sealed record ReplayLoadResult(ReplayData? Data, bool Success, string? WarningMessage = null);

/// <summary>
/// Fault-tolerant JSON serializer for Tetris replay files.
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
            return new PersistenceResult(false, "Replay file path is empty.");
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
            return new PersistenceResult(false, $"Could not save replay ({ex.GetType().Name}).");
        }
    }

    public ReplayLoadResult Load(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return new ReplayLoadResult(null, false, "Replay file path is empty.");
        }

        try
        {
            if (!File.Exists(filePath))
            {
                return new ReplayLoadResult(null, false, "Replay file was not found.");
            }

            string json = File.ReadAllText(filePath);
            var data = JsonSerializer.Deserialize<ReplayData>(json, JsonOptions);
            if (data is null || data.Events is null)
            {
                return new ReplayLoadResult(null, false, "Replay file was empty or invalid.");
            }

            return new ReplayLoadResult(data, true);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return new ReplayLoadResult(null, false, $"Could not load replay ({ex.GetType().Name}).");
        }
    }
}
