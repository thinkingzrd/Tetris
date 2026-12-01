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
            $"An unexpected error occurred:\n{e.Exception.Message}",
            "Tetris - Error Handled",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            MessageBox.Show(
                $"A critical error occurred:\n{ex.Message}",
                "Tetris - Critical Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}
