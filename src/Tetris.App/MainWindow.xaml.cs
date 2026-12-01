using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using Tetris.App.Rendering;
using Tetris.App.Views;
using Tetris.Core.Engine;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;
using Tetris.Core.Persistence;

namespace Tetris.App;

/// <summary>
/// Main WPF game window responsible for rendering state and dispatching user input to IGameEngine.
/// </summary>
public partial class MainWindow : Window
{
    private readonly IGameEngine _engine;
    private readonly IHighScoreStore _highScoreStore;
    private readonly IScoreRepository _scoreRepository;
    private readonly BoardRenderer _renderer;
    private readonly DispatcherTimer _gravityTimer;
    private int _highScore;

    public MainWindow()
    {
        InitializeComponent();

        _engine = new GameEngine();
        _highScoreStore = new XmlHighScoreStore();
        _scoreRepository = new SqliteScoreRepository();
        _renderer = new BoardRenderer(BoardCanvas, PreviewCanvas);

        LoadInitialHighScore();

        _gravityTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_engine.State.DropIntervalMs)
        };
        _gravityTimer.Tick += GravityTimer_Tick;

        _engine.StateChanged += Engine_StateChanged;
        _engine.GameOver += Engine_GameOver;

        RefreshView(_engine.State);
        _gravityTimer.Start();
    }

    private void LoadInitialHighScore()
    {
        var xmlResult = _highScoreStore.LoadHighScore();
        var dbResult = _scoreRepository.GetBestScore();
        _highScore = Math.Max(xmlResult.HighScore, dbResult.HighScore);

        var warnings = new[] { xmlResult.WarningMessage, dbResult.WarningMessage }
            .Where(w => !string.IsNullOrWhiteSpace(w))
            .ToArray();

        ShowStatusWarning(warnings.Length > 0 ? string.Join(" ", warnings) : null);
    }

    private void GravityTimer_Tick(object? sender, EventArgs e)
    {
        _engine.StepTick();
    }

    private void Engine_StateChanged(object? sender, GameState state)
    {
        RefreshView(state);
    }

    private void Engine_GameOver(object? sender, EventArgs e)
    {
        var state = _engine.State;
        var warnings = new List<string>();

        var dbSave = _scoreRepository.AddScore(state.Score, state.LinesCleared, state.Level);
        if (!dbSave.Success && !string.IsNullOrWhiteSpace(dbSave.WarningMessage))
        {
            warnings.Add(dbSave.WarningMessage);
        }

        if (state.Score >= _highScore)
        {
            _highScore = state.Score;
            var xmlSave = _highScoreStore.SaveHighScore(_highScore);
            if (!xmlSave.Success && !string.IsNullOrWhiteSpace(xmlSave.WarningMessage))
            {
                warnings.Add(xmlSave.WarningMessage);
            }
        }

        ShowStatusWarning(warnings.Count > 0 ? string.Join(" ", warnings) : null);
        RefreshView(state);
    }

    private void RefreshView(GameState state)
    {
        _renderer.Render(state, _engine.GetGhostPiece());

        ScoreText.Text = state.FormattedScoreHex;
        if (state.Score > _highScore)
        {
            _highScore = state.Score;
        }
        HighScoreText.Text = $"0x{_highScore:X}";
        LinesText.Text = state.LinesCleared.ToString();
        LevelText.Text = state.Level.ToString();

        var targetInterval = TimeSpan.FromMilliseconds(state.DropIntervalMs);
        if (_gravityTimer.Interval != targetInterval)
        {
            _gravityTimer.Interval = targetInterval;
        }

        UpdateOverlay(state);
    }

    private void UpdateOverlay(GameState state)
    {
        switch (state.Status)
        {
            case GameStatus.Paused:
                OverlayTitleText.Text = "PAUSED";
                OverlaySubtitleText.Text = "Press P to resume";
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "Resume (P)";
                break;

            case GameStatus.GameOver:
                OverlayTitleText.Text = "GAME OVER";
                OverlaySubtitleText.Text = $"Final Score: {state.FormattedScoreHex}\nPress R to restart";
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "Pause (P)";
                break;

            default:
                OverlayBorder.Visibility = Visibility.Collapsed;
                PauseButton.Content = "Pause (P)";
                break;
        }
    }

    private void ShowStatusWarning(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            StatusBannerText.Text = string.Empty;
            StatusBannerText.Visibility = Visibility.Collapsed;
        }
        else
        {
            StatusBannerText.Text = message;
            StatusBannerText.Visibility = Visibility.Visible;
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        var command = MapKeyToCommand(e.Key, e.IsRepeat);
        if (command is null)
        {
            return;
        }

        e.Handled = true;
        _engine.ApplyCommand(command.Value);
    }

    private static GameCommand? MapKeyToCommand(Key key, bool isRepeat)
    {
        // Prevent accidental double-triggers from OS key auto-repeat on discrete actions
        if (isRepeat && key is Key.Space or Key.Up or Key.W or Key.P or Key.R)
        {
            return null;
        }

        return key switch
        {
            Key.Left or Key.A => GameCommand.MoveLeft,
            Key.Right or Key.D => GameCommand.MoveRight,
            Key.Down or Key.S => GameCommand.SoftDrop,
            Key.Up or Key.W => GameCommand.RotateClockwise,
            Key.Space => GameCommand.HardDrop,
            Key.P => GameCommand.TogglePause,
            Key.R => GameCommand.Restart,
            _ => null
        };
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        _engine.ApplyCommand(GameCommand.TogglePause);
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        _engine.ApplyCommand(GameCommand.Restart);
    }

    private void LeaderboardButton_Click(object sender, RoutedEventArgs e)
    {
        bool wasPlaying = _engine.State.Status == GameStatus.Playing;
        if (wasPlaying)
        {
            _engine.ApplyCommand(GameCommand.TogglePause);
        }

        var result = _scoreRepository.GetTopScores();
        var window = new LeaderboardWindow(result) { Owner = this };
        window.ShowDialog();
    }
}
