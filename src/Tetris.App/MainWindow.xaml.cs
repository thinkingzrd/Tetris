using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using Microsoft.Win32;
using Tetris.App.Rendering;
using Tetris.App.Views;
using Tetris.Core.AI;
using Tetris.Core.Engine;
using Tetris.Core.Interfaces;
using Tetris.Core.Models;
using Tetris.Core.Persistence;
using Tetris.Core.Replay;

namespace Tetris.App;

/// <summary>
/// Main WPF game window responsible for rendering state, recording/replay control, and input dispatch.
/// </summary>
public partial class MainWindow : Window
{
    private readonly IGameEngine _engine;
    private readonly IHighScoreStore _highScoreStore;
    private readonly IScoreRepository _scoreRepository;
    private readonly JsonReplayStore _replayStore;
    private readonly BoardRenderer _renderer;
    private readonly DispatcherTimer _gravityTimer;
    private readonly DispatcherTimer _replayTimer;
    private readonly DispatcherTimer _aiTimer;
    private readonly Stopwatch _playStopwatch = new();
    private readonly Stopwatch _replayFrameStopwatch = new();
    private readonly TetrisAiPlayer _aiPlayer = new();
    private readonly Queue<GameCommand> _aiCommandQueue = new();

    private ReplayRecorder _recorder;
    private ReplayPlayer? _replayPlayer;
    private bool _isAiEnabled;
    private bool _aiParticipatedInCurrentGame;
    private int _highScore;

    public MainWindow()
    {
        InitializeComponent();

        _engine = new GameEngine(startImmediately: false);
        _highScoreStore = new XmlHighScoreStore();
        _scoreRepository = new SqliteScoreRepository();
        _replayStore = new JsonReplayStore();
        _renderer = new BoardRenderer(BoardCanvas, PreviewCanvas);
        _recorder = new ReplayRecorder(_engine.State.Seed);

        LoadInitialHighScore();

        _gravityTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(_engine.State.DropIntervalMs)
        };
        _gravityTimer.Tick += GravityTimer_Tick;

        _replayTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(16)
        };
        _replayTimer.Tick += ReplayTimer_Tick;

        _aiTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(55)
        };
        _aiTimer.Tick += AiTimer_Tick;

        _engine.StateChanged += Engine_StateChanged;
        _engine.GameOver += Engine_GameOver;

        RefreshView(_engine.State);
    }

    private bool IsReplayMode => _replayPlayer is not null;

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
        if (IsReplayMode) return;

        if (_engine.StepTick())
        {
            _recorder.RecordTick(_playStopwatch.ElapsedMilliseconds);
        }
    }

    private void ReplayTimer_Tick(object? sender, EventArgs e)
    {
        if (_replayPlayer is null) return;

        double deltaMs = _replayFrameStopwatch.Elapsed.TotalMilliseconds;
        _replayFrameStopwatch.Restart();

        if (_replayPlayer.AdvanceBy(deltaMs))
        {
            RefreshView(_replayPlayer.Engine.State);
        }

        UpdateReplayStatusLabel();
        if (_replayPlayer.IsCompleted)
        {
            _replayTimer.Stop();
        }
    }

    private void Engine_StateChanged(object? sender, GameState state)
    {
        if (!IsReplayMode)
        {
            RefreshView(state);
        }
    }

    private void Engine_GameOver(object? sender, EventArgs e)
    {
        if (IsReplayMode) return;

        _playStopwatch.Stop();
        _gravityTimer.Stop();
        _aiTimer.Stop();
        _aiCommandQueue.Clear();
        _recorder.Stop();

        var state = _engine.State;
        string playerMode = _aiParticipatedInCurrentGame ? "AI" : "玩家";
        var warnings = new List<string>();

        var dbSave = _scoreRepository.AddScore(state.Score, state.LinesCleared, state.Level, playerMode);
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

        // Auto-save replay file on game end
        string autoReplayPath = Path.Combine(GetReplayDirectory(), $"replay_{DateTime.Now:yyyyMMdd_HHmmss}.json");
        var snapshot = _recorder.BuildSnapshot(state.Score, state.LinesCleared, playerMode);
        var replaySave = _replayStore.Save(autoReplayPath, snapshot);
        if (!replaySave.Success && !string.IsNullOrWhiteSpace(replaySave.WarningMessage))
        {
            warnings.Add(replaySave.WarningMessage);
        }

        ShowStatusWarning(warnings.Count > 0 ? string.Join(" ", warnings) : "本局已结算，成绩与录像已自动保存。");
        RefreshView(state);
    }

    private void RefreshView(GameState state)
    {
        var activeEngine = _replayPlayer?.Engine ?? _engine;
        _renderer.Render(state, activeEngine.GetGhostPiece());

        ScoreText.Text = $"{state.FormattedScoreHex} ({state.Score})";
        if (!IsReplayMode && state.Score > _highScore)
        {
            _highScore = state.Score;
        }
        HighScoreText.Text = $"0x{_highScore:X} ({_highScore})";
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
        if (IsReplayMode && _replayPlayer is not null)
        {
            StartOverlayButton.Visibility = Visibility.Collapsed;
            SetReplayModeButtonStates(isReplay: true);
            if (_replayPlayer.IsPaused)
            {
                OverlayTitleText.Text = "回放已暂停";
                OverlaySubtitleText.Text = "按 P 键或点击“继续”恢复回放";
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "继续 (P)";
                ReplayPauseButton.Content = "继续 (P)";
            }
            else if (_replayPlayer.IsCompleted)
            {
                OverlayTitleText.Text = "回放结束";
                OverlaySubtitleText.Text = $"最终分数：{state.FormattedScoreHex} ({state.Score})\n按 R 键重播，或点击“退出回放”";
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "暂停 (P)";
                ReplayPauseButton.Content = "暂停 (P)";
            }
            else
            {
                OverlayBorder.Visibility = Visibility.Collapsed;
                PauseButton.Content = "暂停 (P)";
                ReplayPauseButton.Content = "暂停 (P)";
            }
            return;
        }

        SetReplayModeButtonStates(isReplay: false);
        switch (state.Status)
        {
            case GameStatus.Ready:
                OverlayTitleText.Text = "俄罗斯方块";
                OverlaySubtitleText.Text = "点击“开始游戏”或按 Enter 键开始";
                StartOverlayButton.Visibility = Visibility.Visible;
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "暂停 (P)";
                PauseButton.IsEnabled = false;
                EndGameButton.IsEnabled = false;
                break;

            case GameStatus.Paused:
                OverlayTitleText.Text = "已暂停";
                OverlaySubtitleText.Text = "按 P 键继续游戏";
                StartOverlayButton.Visibility = Visibility.Collapsed;
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "继续 (P)";
                PauseButton.IsEnabled = true;
                EndGameButton.IsEnabled = true;
                break;

            case GameStatus.GameOver:
                OverlayTitleText.Text = "游戏结束";
                OverlaySubtitleText.Text = $"最终分数：{state.FormattedScoreHex} ({state.Score})\n按 R 键重新开始";
                StartOverlayButton.Visibility = Visibility.Collapsed;
                OverlayBorder.Visibility = Visibility.Visible;
                PauseButton.Content = "暂停 (P)";
                PauseButton.IsEnabled = false;
                EndGameButton.IsEnabled = false;
                break;

            default:
                StartOverlayButton.Visibility = Visibility.Collapsed;
                OverlayBorder.Visibility = Visibility.Collapsed;
                PauseButton.Content = "暂停 (P)";
                PauseButton.IsEnabled = true;
                EndGameButton.IsEnabled = true;
                break;
        }
    }

    private void SetReplayModeButtonStates(bool isReplay)
    {
        if (isReplay)
        {
            PauseButton.IsEnabled = false;
            RestartButton.IsEnabled = false;
            AiToggleButton.IsEnabled = false;
            EndGameButton.IsEnabled = false;
            SaveReplayButton.IsEnabled = false;
            LoadReplayButton.IsEnabled = false;
        }
        else
        {
            RestartButton.IsEnabled = true;
            AiToggleButton.IsEnabled = true;
            SaveReplayButton.IsEnabled = true;
            LoadReplayButton.IsEnabled = true;
        }
    }

    private void UpdateReplayStatusLabel()
    {
        if (_replayPlayer is null) return;

        string stateText = _replayPlayer.IsCompleted
            ? "已完成"
            : _replayPlayer.IsPaused
                ? "已暂停"
                : $"{_replayPlayer.PlaybackSpeed:0.##}x";

        ReplayStatusText.Text = $"回放中：{stateText} ({_replayPlayer.ProcessedEvents}/{_replayPlayer.TotalEvents})";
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

        if (_isAiEnabled && command.Value is not (GameCommand.TogglePause or GameCommand.Restart))
        {
            return;
        }

        e.Handled = true;
        DispatchCommand(command.Value);
    }

    private void DispatchCommand(GameCommand command)
    {
        if (IsReplayMode && _replayPlayer is not null)
        {
            if (command == GameCommand.TogglePause)
            {
                _replayPlayer.IsPaused = !_replayPlayer.IsPaused;
                _replayFrameStopwatch.Restart();
                UpdateReplayStatusLabel();
                RefreshView(_replayPlayer.Engine.State);
            }
            else if (command == GameCommand.Restart)
            {
                _replayPlayer.Restart();
                _replayFrameStopwatch.Restart();
                _replayTimer.Start();
                UpdateReplayStatusLabel();
                RefreshView(_replayPlayer.Engine.State);
            }
            return;
        }

        if (command == GameCommand.Start)
        {
            if (_engine.ApplyCommand(GameCommand.Start))
            {
                _aiParticipatedInCurrentGame = _isAiEnabled;
                _playStopwatch.Restart();
                _gravityTimer.Start();
            }
            return;
        }

        if (command == GameCommand.EndGame)
        {
            _engine.ApplyCommand(GameCommand.EndGame);
            return;
        }

        if (command == GameCommand.Restart)
        {
            _aiCommandQueue.Clear();
            _aiParticipatedInCurrentGame = _isAiEnabled;
            _engine.Reset();
            _recorder.Reset(_engine.State.Seed);
            _playStopwatch.Restart();
            _gravityTimer.Start();
            if (_isAiEnabled)
            {
                _aiTimer.Start();
            }
            ShowStatusWarning(null);
            return;
        }

        if (command == GameCommand.TogglePause)
        {
            if (_engine.ApplyCommand(GameCommand.TogglePause))
            {
                if (_engine.State.Status == GameStatus.Paused)
                {
                    _playStopwatch.Stop();
                }
                else if (_engine.State.Status == GameStatus.Playing)
                {
                    _playStopwatch.Start();
                }
            }
            return;
        }

        if (_engine.ApplyCommand(command))
        {
            _recorder.RecordCommand(_playStopwatch.ElapsedMilliseconds, command);
        }
    }

    private static GameCommand? MapKeyToCommand(Key key, bool isRepeat)
    {
        if (isRepeat && key is Key.Space or Key.Up or Key.W or Key.P or Key.R)
        {
            return null;
        }

        return key switch
        {
            Key.Enter => GameCommand.Start,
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

    private void StartOverlayButton_Click(object sender, RoutedEventArgs e)
    {
        DispatchCommand(GameCommand.Start);
    }

    private void PauseButton_Click(object sender, RoutedEventArgs e)
    {
        DispatchCommand(GameCommand.TogglePause);
    }

    private void RestartButton_Click(object sender, RoutedEventArgs e)
    {
        DispatchCommand(GameCommand.Restart);
    }

    private void LeaderboardButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsReplayMode && _engine.State.Status == GameStatus.Playing)
        {
            DispatchCommand(GameCommand.TogglePause);
        }

        var result = _scoreRepository.GetTopScores();
        var window = new LeaderboardWindow(result) { Owner = this };
        window.ShowDialog();
    }

    private void RulesButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsReplayMode && _engine.State.Status == GameStatus.Playing)
        {
            DispatchCommand(GameCommand.TogglePause);
        }

        var window = new RulesWindow { Owner = this };
        window.ShowDialog();
    }

    private void SaveReplayButton_Click(object sender, RoutedEventArgs e)
    {
        bool pausedForDialog = false;
        if (!IsReplayMode && _engine.State.Status == GameStatus.Playing)
        {
            DispatchCommand(GameCommand.TogglePause);
            pausedForDialog = true;
        }

        string replayDir = Path.Combine(AppContext.BaseDirectory, "replays");
        try { Directory.CreateDirectory(replayDir); } catch { replayDir = AppContext.BaseDirectory; }

        var dialog = new SaveFileDialog
        {
            Title = "保存游戏录像",
            InitialDirectory = replayDir,
            Filter = "俄罗斯方块录像 (*.json)|*.json",
            FileName = $"tetris_replay_{DateTime.Now:yyyyMMdd_HHmmss}.json"
        };

        if (dialog.ShowDialog(this) == true)
        {
            string mode = _aiParticipatedInCurrentGame ? "AI" : "玩家";
            var snapshot = _recorder.BuildSnapshot(_engine.State.Score, _engine.State.LinesCleared, mode);
            var saveResult = _replayStore.Save(dialog.FileName, snapshot);
            ShowStatusWarning(saveResult.Success ? "录像已保存。" : saveResult.WarningMessage);
        }

        if (pausedForDialog && _engine.State.Status == GameStatus.Paused)
        {
            DispatchCommand(GameCommand.TogglePause);
        }
    }

    private void LoadReplayButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsReplayMode && _engine.State.Status == GameStatus.Playing)
        {
            DispatchCommand(GameCommand.TogglePause);
        }

        string replayDir = GetReplayDirectory();
        var historyWindow = new ReplayHistoryWindow(_replayStore, replayDir) { Owner = this };
        if (historyWindow.ShowDialog() != true || string.IsNullOrWhiteSpace(historyWindow.SelectedReplayPath))
        {
            return;
        }

        var loadResult = _replayStore.Load(historyWindow.SelectedReplayPath);
        if (!loadResult.Success || loadResult.Data is null)
        {
            ShowStatusWarning(loadResult.WarningMessage ?? "无法加载录像文件。");
            return;
        }

        EnterReplayMode(loadResult.Data);
    }

    private void AiTimer_Tick(object? sender, EventArgs e)
    {
        if (!_isAiEnabled || IsReplayMode || _engine.State.Status != GameStatus.Playing)
        {
            return;
        }

        if (_aiCommandQueue.Count == 0)
        {
            var plan = _aiPlayer.FindBestMove(_engine.State, useTwoPly: true);
            if (plan is null)
            {
                return;
            }

            foreach (var cmd in plan.Commands)
            {
                _aiCommandQueue.Enqueue(cmd);
            }
        }

        if (_aiCommandQueue.Count > 0)
        {
            var nextCmd = _aiCommandQueue.Dequeue();
            DispatchCommand(nextCmd);
        }
    }

    private void AiToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (IsReplayMode)
        {
            ShowStatusWarning("请先退出回放模式，再开启 AI 观战。");
            return;
        }

        _isAiEnabled = !_isAiEnabled;
        _aiCommandQueue.Clear();

        if (_isAiEnabled)
        {
            _aiParticipatedInCurrentGame = true;
            AiToggleButton.Content = "AI 自动：开";
            AiToggleButton.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#047857"));

            if (_engine.State.Status == GameStatus.Ready)
            {
                DispatchCommand(GameCommand.Start);
            }
            else if (_engine.State.Status == GameStatus.Paused)
            {
                DispatchCommand(GameCommand.TogglePause);
            }
            _aiTimer.Start();
        }
        else
        {
            AiToggleButton.Content = "AI 自动：关";
            AiToggleButton.Background = new System.Windows.Media.SolidColorBrush(
                (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#253047"));
            _aiTimer.Stop();
        }
    }

    private void EndGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (!IsReplayMode)
        {
            DispatchCommand(GameCommand.EndGame);
        }
    }

    private static string GetReplayDirectory()
    {
        string replayDir = Path.Combine(AppContext.BaseDirectory, "replays");
        try { Directory.CreateDirectory(replayDir); } catch { replayDir = AppContext.BaseDirectory; }
        return replayDir;
    }

    private void EnterReplayMode(ReplayData data)
    {
        _isAiEnabled = false;
        _aiTimer.Stop();
        _aiCommandQueue.Clear();
        AiToggleButton.Content = "AI 自动：关";
        AiToggleButton.Background = new System.Windows.Media.SolidColorBrush(
            (System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString("#253047"));

        _gravityTimer.Stop();
        _playStopwatch.Stop();

        _replayPlayer = new ReplayPlayer(data);
        ReplayControlsPanel.Visibility = Visibility.Visible;
        ShowStatusWarning(null);

        _replayFrameStopwatch.Restart();
        _replayTimer.Start();
        UpdateReplayStatusLabel();
        RefreshView(_replayPlayer.Engine.State);
    }

    private void ReplaySpeedButton_Click(object sender, RoutedEventArgs e)
    {
        if (_replayPlayer is null || sender is not Button button) return;

        if (double.TryParse(button.Tag?.ToString(), CultureInfo.InvariantCulture, out double speed))
        {
            _replayPlayer.PlaybackSpeed = speed;
            UpdateReplayStatusLabel();
        }
    }

    private void ReplayPauseButton_Click(object sender, RoutedEventArgs e)
    {
        DispatchCommand(GameCommand.TogglePause);
    }

    private void ReplayRestartButton_Click(object sender, RoutedEventArgs e)
    {
        DispatchCommand(GameCommand.Restart);
    }

    private void ExitReplayButton_Click(object sender, RoutedEventArgs e)
    {
        _replayTimer.Stop();
        _gravityTimer.Stop();
        _playStopwatch.Reset();
        _replayPlayer = null;
        _aiParticipatedInCurrentGame = false;
        ReplayControlsPanel.Visibility = Visibility.Collapsed;

        _engine.Reset(startImmediately: false);
        _recorder.Reset(_engine.State.Seed);
        ShowStatusWarning(null);
        RefreshView(_engine.State);
    }
}
