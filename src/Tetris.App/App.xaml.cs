using System.Windows;
using System.Windows.Threading;

namespace Tetris.App;

/// <summary>
/// Application entry point with global unhandled-exception guards to prevent silent crashes.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        MessageBox.Show(
            $"发生未预期的异常，程序已自动拦截：\n{e.Exception.Message}",
            "俄罗斯方块 - 异常提示",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            MessageBox.Show(
                $"发生严重异常：\n{ex.Message}",
                "俄罗斯方块 - 严重错误",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
