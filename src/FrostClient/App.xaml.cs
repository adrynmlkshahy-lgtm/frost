using System.Windows;
using System.Windows.Threading;
using FrostClient.Core;
using FrostClient.UI;

namespace FrostClient;

public partial class App : Application
{
    private Mutex? _instance;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // One launcher at a time, so two installers never write the same files.
        _instance = new Mutex(true, "FrostClient.SingleInstance", out var first);
        if (!first)
        {
            MessageBox.Show("FROST CLIENT is already running.", "FROST CLIENT");
            Shutdown();
            return;
        }
        DispatcherUnhandledException += OnError;
        new MainWindow().Show();
    }

    private void OnError(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Write(e.Exception.ToString());
        MessageBox.Show(ErrorText.For(e.Exception), "FROST CLIENT", MessageBoxButton.OK, MessageBoxImage.Warning);
        e.Handled = true;
    }
}
