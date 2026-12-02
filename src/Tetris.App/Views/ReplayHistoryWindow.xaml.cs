using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using Tetris.Core.Persistence;

namespace Tetris.App.Views;

/// <summary>
/// Displays auto-saved replay files with one-click playback, deletion, and external JSON import.
/// </summary>
public partial class ReplayHistoryWindow : Window
{
    public sealed record ReplayRow(
        string FilePath,
        string PlayerMode,
        string ScoreHex,
        int Lines,
        int EventCount,
        string RecordedAtLocal);

    private readonly JsonReplayStore _replayStore;
    private readonly string _replayDirectory;

    public string? SelectedReplayPath { get; private set; }

    public ReplayHistoryWindow(JsonReplayStore replayStore, string replayDirectory)
    {
        InitializeComponent();
        _replayStore = replayStore ?? throw new ArgumentNullException(nameof(replayStore));
        _replayDirectory = replayDirectory;
        LoadReplays();
    }

    private void LoadReplays()
    {
        var result = _replayStore.ListReplays(_replayDirectory);

        if (!string.IsNullOrWhiteSpace(result.WarningMessage))
        {
            WarningText.Text = result.WarningMessage;
            WarningText.Visibility = Visibility.Visible;
        }
        else if (result.Items.Count == 0)
        {
            WarningText.Text = "暂无录像记录。每局结束时会自动保存录像，也可在游玩中点击“保存录像”。";
            WarningText.Visibility = Visibility.Visible;
        }
        else
        {
            WarningText.Visibility = Visibility.Collapsed;
        }

        ReplaysGrid.ItemsSource = result.Items
            .Select(r => new ReplayRow(
                r.FilePath,
                r.PlayerMode,
                $"{r.FormattedScoreHex} ({r.FinalScore})",
                r.FinalLines,
                r.EventCount,
                r.RecordedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")))
            .ToList();
    }

    private void PlayRowButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string path)
        {
            SelectedReplayPath = path;
            DialogResult = true;
            Close();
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
            LoadReplays();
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
