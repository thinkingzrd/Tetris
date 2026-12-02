using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Tetris.Core.Interfaces;
using Tetris.Core.Persistence;

namespace Tetris.App.Views;

/// <summary>
/// Unified match history window backed by SQLite, with optional replay playback, export (Save As), and replay deletion.
/// </summary>
public partial class ReplayHistoryWindow : Window
{
    public sealed record HistoryRow(
        string PlayerMode,
        string ScoreHex,
        int Lines,
        int Level,
        string PlayedAtLocal,
        string ReplayStatus,
        bool HasReplay,
        string? ReplayPath);

    private readonly IScoreRepository _scoreRepository;
    private readonly JsonReplayStore _replayStore;
    private readonly string _replayDirectory;

    public string? SelectedReplayPath { get; private set; }

    public ReplayHistoryWindow(IScoreRepository scoreRepository, JsonReplayStore replayStore, string replayDirectory)
    {
        InitializeComponent();
        _scoreRepository = scoreRepository ?? throw new ArgumentNullException(nameof(scoreRepository));
        _replayStore = replayStore ?? throw new ArgumentNullException(nameof(replayStore));
        _replayDirectory = replayDirectory;
        LoadHistory();
    }

    private void LoadHistory()
    {
        var query = _scoreRepository.GetRecentHistory(100);

        if (query.IsDegraded && !string.IsNullOrWhiteSpace(query.WarningMessage))
        {
            WarningText.Text = query.WarningMessage;
            WarningText.Visibility = Visibility.Visible;
        }
        else if (query.Records.Count == 0)
        {
            WarningText.Text = "暂无历史对局记录，完成一局或点击“结束本局”后将自动记录在此。";
            WarningText.Visibility = Visibility.Visible;
        }
        else
        {
            WarningText.Visibility = Visibility.Collapsed;
        }

        var diskReplays = _replayStore.ListReplays(_replayDirectory).Items;

        var rows = query.Records.Select(r =>
        {
            string? fullPath = null;
            bool hadLink = !string.IsNullOrWhiteSpace(r.ReplayFileName);

            if (hadLink)
            {
                fullPath = Path.Combine(_replayDirectory, r.ReplayFileName!);
            }
            else
            {
                // Fallback for legacy SQLite rows created before ReplayFileName column existed:
                // match by expected filename timestamp or same score within 5 seconds
                string expectedName = $"replay_{r.PlayedAtUtc.ToLocalTime():yyyyMMdd_HHmmss}.json";
                string expectedPath = Path.Combine(_replayDirectory, expectedName);
                if (File.Exists(expectedPath))
                {
                    fullPath = expectedPath;
                    hadLink = true;
                }
                else
                {
                    var matched = diskReplays.FirstOrDefault(d =>
                        d.FinalScore == r.Score &&
                        d.FinalLines == r.Lines &&
                        Math.Abs((d.RecordedAtUtc - r.PlayedAtUtc).TotalSeconds) <= 5);
                    if (matched is not null)
                    {
                        fullPath = matched.FilePath;
                        hadLink = true;
                    }
                }
            }

            bool exists = fullPath is not null && File.Exists(fullPath);
            string status = !hadLink
                ? "无录像"
                : exists
                    ? "可播放"
                    : "已删除";

            return new HistoryRow(
                r.PlayerMode,
                $"{r.FormattedScoreHex} ({r.Score})",
                r.Lines,
                r.Level,
                r.PlayedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                status,
                exists,
                fullPath);
        }).ToList();

        ReplaysGrid.ItemsSource = rows;
    }

    private void PlayRowButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string path && File.Exists(path))
        {
            SelectedReplayPath = path;
            DialogResult = true;
            Close();
        }
    }

    private void SaveAsRowButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not string sourcePath) return;

        var loadResult = _replayStore.Load(sourcePath);
        if (!loadResult.Success || loadResult.Data is null)
        {
            WarningText.Text = loadResult.WarningMessage ?? "无法读取该录像文件。";
            WarningText.Visibility = Visibility.Visible;
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = "录像另存为",
            Filter = "俄罗斯方块录像 (*.json)|*.json",
            FileName = Path.GetFileName(sourcePath)
        };

        if (dialog.ShowDialog(this) == true)
        {
            var saveResult = _replayStore.Save(dialog.FileName, loadResult.Data);
            WarningText.Text = saveResult.Success ? "录像已另存为指定文件。" : saveResult.WarningMessage;
            WarningText.Visibility = Visibility.Visible;
        }
    }

    private void DeleteRowButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string path)
        {
            var deleteResult = _replayStore.Delete(path);
            if (!deleteResult.Success && !string.IsNullOrWhiteSpace(deleteResult.WarningMessage))
            {
                WarningText.Text = deleteResult.WarningMessage;
                WarningText.Visibility = Visibility.Visible;
            }
            LoadHistory();
        }
    }

    private void BrowseExternalButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "选择录像 JSON 文件",
            InitialDirectory = _replayDirectory,
            Filter = "俄罗斯方块录像 (*.json)|*.json|所有文件 (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) == true)
        {
            SelectedReplayPath = dialog.FileName;
            DialogResult = true;
            Close();
        }
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
