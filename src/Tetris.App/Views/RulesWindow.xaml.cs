using System.Windows;

namespace Tetris.App.Views;

/// <summary>
/// Displays game rules, scoring formula, and keyboard controls in Chinese.
/// </summary>
public partial class RulesWindow : Window
{
    public RulesWindow()
    {
        InitializeComponent();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
