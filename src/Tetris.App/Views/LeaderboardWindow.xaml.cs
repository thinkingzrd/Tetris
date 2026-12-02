using System.Windows;
using Tetris.Core.Interfaces;

namespace Tetris.App.Views;

/// <summary>
/// Displays top historical scores queried from SQLite, including Player/AI source.
/// </summary>
public partial class LeaderboardWindow : Window
{
    public sealed record LeaderboardRow(int Rank, string PlayerMode, string ScoreHex, int Lines, int Level, string PlayedAtLocal);

    public LeaderboardWindow(LeaderboardQueryResult queryResult)
    {
        InitializeComponent();

        if (queryResult.IsDegraded && !string.IsNullOrWhiteSpace(queryResult.WarningMessage))
        {
            WarningText.Text = queryResult.WarningMessage;
            WarningText.Visibility = Visibility.Visible;
        }

        var rows = queryResult.Records
            .Select((r, idx) => new LeaderboardRow(
                idx + 1,
                r.PlayerMode,
                $"{r.FormattedScoreHex} ({r.Score})",
                r.Lines,
                r.Level,
                r.PlayedAtUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss")))
            .ToList();

        ScoresGrid.ItemsSource = rows;
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
