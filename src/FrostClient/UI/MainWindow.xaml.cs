using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using FrostClient.Auth;
using FrostClient.Branding;
using FrostClient.Core;
using FrostClient.Minecraft;
using Microsoft.Win32;

namespace FrostClient.UI;

public partial class MainWindow : Window, IBackdropHost
{
    private readonly SettingsStore _store = new();
    private readonly AuthService _auth = new();
    private readonly GameService _game = new();
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly DispatcherTimer _timer = new();
    private readonly ConcurrentQueue<string> _output = new();
    private readonly Queue<string> _logLines = new();

    private AppSettings _settings;
    private Account? _account;
    private DownloadProgress? _progress;
    private CancellationTokenSource? _work;   // sign-in, install or launch in progress
    private CancellationTokenSource? _listing;
    private bool _gameRunning, _closing;
    private string _status = "Ready";

    public BackdropView Backdrop => BackdropImage;

    public MainWindow()
    {
        _settings = _store.Load();
        Loc.Instance.Language = _settings.Language;
        InitializeComponent();
        ApplyBackground();

        _timer.Tick += (_, _) => Poll();
        SourceInitialized += (_, _) => Motion.RoundCorners(this);
        Loaded += OnLoaded;
        Closing += OnClosing;
        MouseMove += Parallax;
        // A maximized chromeless window hangs over the screen edge by a few pixels.
        StateChanged += (_, _) => Shell.Margin = new Thickness(WindowState == WindowState.Maximized ? 7 : 0);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Motion.Enter(Root, 420);
        Refresh();
        await LoadVersionsAsync();
        await RestoreSessionAsync();
    }

    // ---------- appearance ----------

    private void ApplyBackground()
    {
        BackdropImage.Load(_settings.BackgroundPath);
        Shade.Opacity = _settings.Overlay;
        if (!_settings.Parallax) BackdropImage.RenderTransform = Transform.Identity;
    }

    private void Parallax(object sender, MouseEventArgs e)
    {
        if (!_settings.Parallax || ActualWidth <= 0) return;
        var p = e.GetPosition(this);
        if (BackdropImage.RenderTransform is not TranslateTransform move || move.IsFrozen)
            BackdropImage.RenderTransform = move = new TranslateTransform();
        move.BeginAnimation(TranslateTransform.XProperty, Motion.To((0.5 - p.X / ActualWidth) * 20, 500));
        move.BeginAnimation(TranslateTransform.YProperty, Motion.To((0.5 - p.Y / ActualHeight) * 12, 500));
    }

    private void Navigate(object sender, RoutedEventArgs e) => ShowPage((string)((RadioButton)sender).Tag);

    private void ShowPage(string name)
    {
        var pages = new (string, FrameworkElement)[] { ("Home", PageHome), ("Play", PagePlay), ("Versions", PageVersions), ("Mods", PageMods) };
        foreach (var (key, page) in pages)
        {
            var show = key == name;
            if (show && page.Visibility != Visibility.Visible)
            {
                page.Visibility = Visibility.Visible;
                Motion.Enter(page);
            }
            else if (!show) page.Visibility = Visibility.Collapsed;
        }
        if (name == "Mods") LoadMods();
    }

    // Puts current state on screen.
    private void Refresh()
    {
        var version = _settings.Version ?? Loc.T("NoVersion");
        HomeVersion.Text = PlayVersion.Text = $"{Loc.T("Selected")}:  {version}";
        VersionText.Text = $"Minecraft {version}";
        RamText.Text = $"RAM {_settings.RamMb} MB";
        LauncherVersion.Text = $"{AppInfo.Name} {AppInfo.Version}";
        StatusText.Text = Loc.T(_status);
        AccountName.Text = _account?.Session.Username ?? Loc.T("SignedOut");
        AccountState.Text = _account == null ? "" : Loc.T("SignedIn");
        AccountLine.Text = _account?.Session.Username ?? Loc.T("SignedOut");
        AvatarInitial.Text = _account?.Session.Username?[..1].ToUpperInvariant() ?? "?";
        SignButton.Content = Loc.T(_account == null ? "SignIn" : "SignOut");

        var free = _work == null && !_gameRunning;
        PlayHome.IsEnabled = PlayButton2.IsEnabled = free && _settings.Version != null;
        SignButton.IsEnabled = free;
        SignButton.Visibility = UsesOfficialLauncher ? Visibility.Collapsed : Visibility.Visible;
        if (UsesOfficialLauncher)
        {
            AccountName.Text = Loc.T("OfficialName");
            AccountLine.Text = Loc.T("OfficialAccount");
            AvatarInitial.Text = "M";
        }
    }

    private void SetStatus(string key)
    {
        _status = key;
        ActivityText.Text = Loc.T(key);
        Refresh();
    }

    private void ShowActivity(bool busy, string? message = null)
    {
        if (ActivityPanel.Visibility != Visibility.Visible)
        {
            ActivityPanel.Visibility = Visibility.Visible;
            Motion.Enter(ActivityPanel);
        }
        if (message != null) ActivityText.Text = message;
        Spinner.Visibility = CancelButton.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        ProgressTrack.Visibility = ProgressDetail.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        SpinnerAngle.BeginAnimation(RotateTransform.AngleProperty,
            busy ? new DoubleAnimation(0, 360, TimeSpan.FromSeconds(1)) { RepeatBehavior = RepeatBehavior.Forever } : null);
    }

    private void HideActivity()
    {
        ShowActivity(false);
        ActivityPanel.Visibility = Visibility.Collapsed;
    }

    private void Fail(Exception error)
    {
        Log.Write(error.ToString());
        _status = "Ready";
        ShowActivity(false, ErrorText.For(error));
    }

    // ---------- versions ----------

    private async Task LoadVersionsAsync()
    {
        _listing?.Cancel();
        var listing = _listing = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        SetStatus("LoadingVersions");
        try
        {
            var directory = _settings.GameDirectory;
            var (versions, latest) = await Task.Run(() => _game.ListAsync(directory, listing.Token));
            if (listing != _listing) return;
            VersionList.ItemsSource = versions.ToList();
            ApplyFilter();
            if (!versions.Any(v => v.Name == _settings.Version))
                _settings.Version = versions.FirstOrDefault(v => v.Name == latest)?.Name ?? versions.FirstOrDefault()?.Name;
            VersionList.SelectedItem = versions.FirstOrDefault(v => v.Name == _settings.Version);
            _status = "Ready";
        }
        catch (Exception ex)
        {
            if (listing != _listing) return;
            Fail(ex is OperationCanceledException ? new HttpRequestException("Version list timed out", ex) : ex);
        }
        Refresh();
    }

    private IEnumerable<GameVersion> AllVersions() =>
        VersionList.ItemsSource as IEnumerable<GameVersion> ?? Array.Empty<GameVersion>();

    private void ApplyFilter()
    {
        if (VersionList.ItemsSource == null) return;
        var text = Search.Text.Trim();
        CollectionViewSource.GetDefaultView(VersionList.ItemsSource).Filter =
            item => ((GameVersion)item).Name.Contains(text, StringComparison.OrdinalIgnoreCase);
    }

    private void SearchChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
    private async void RefreshClick(object sender, RoutedEventArgs e) => await LoadVersionsAsync();

    private void VersionSelected(object sender, SelectionChangedEventArgs e)
    {
        if (VersionList.SelectedItem is not GameVersion v || v.Name == _settings.Version) return;
        _settings.Version = v.Name;
        SaveSettings();
        Refresh();
    }

    private void SaveSettings()
    {
        try { _store.Save(_settings); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Fail(ex); }
    }

    // ---------- account ----------

    private async Task RestoreSessionAsync()
    {
        if (!_auth.HasSavedAccount || _settings.EffectiveClientId.Length == 0 || _work != null) return;
        using var work = _work = new CancellationTokenSource(TimeSpan.FromSeconds(45));
        ShowActivity(true, Loc.T("Restoring"));
        Refresh();
        try
        {
            await SetAccountAsync(await _auth.RestoreAsync(_settings.EffectiveClientId, work.Token));
            HideActivity();
        }
        catch (Exception ex)
        {
            // Expired or offline: stay signed out and let the player sign in again.
            Log.Write(ex.ToString());
            HideActivity();
        }
        finally { _work = null; Refresh(); }
    }

    private async void SignClick(object sender, RoutedEventArgs e)
    {
        if (_work != null || _gameRunning) return;
        using var work = _work = new CancellationTokenSource(TimeSpan.FromMinutes(5));
        Refresh();
        try
        {
            if (_account == null)
            {
                ShowActivity(true, Loc.T("SigningIn"));
                await SetAccountAsync(await _auth.SignInAsync(_settings.EffectiveClientId, work.Token));
            }
            else
            {
                await _auth.SignOutAsync();
                await SetAccountAsync(null);
            }
            HideActivity();
        }
        catch (OperationCanceledException) { ShowActivity(false, Loc.T("Cancelled")); }
        catch (Exception ex)
        {
            if (_account != null && !_auth.HasSavedAccount) await SetAccountAsync(null);
            Fail(ex);
        }
        finally { _work = null; Refresh(); }
    }

    private async Task SetAccountAsync(Account? account)
    {
        _account = account;
        AvatarFace.Source = AvatarHat.Source = null;
        Refresh();
        if (account?.SkinUrl is not { } url) return;
        try
        {
            var bytes = await _http.GetByteArrayAsync(url.Replace("http://", "https://"));
            var skin = new BitmapImage();
            skin.BeginInit();
            skin.StreamSource = new MemoryStream(bytes);
            skin.CacheOption = BitmapCacheOption.OnLoad;
            skin.EndInit();
            AvatarFace.Source = new CroppedBitmap(skin, new Int32Rect(8, 8, 8, 8));
            AvatarHat.Source = new CroppedBitmap(skin, new Int32Rect(40, 8, 8, 8));
        }
        catch (Exception ex) { Log.Write($"Avatar not loaded: {ex.Message}"); }
    }

    // ---------- play ----------

    private async void PlayClick(object sender, RoutedEventArgs e)
    {
        if (_work != null || _gameRunning || _settings.Version is not { } version) return;
        if (UsesOfficialLauncher)
        {
            HandOff(version);
            return;
        }
        if (_account == null)
        {
            SignClick(sender, e);
            return;
        }

        Process? process = null;
        using var work = _work = new CancellationTokenSource();
        try
        {
            var settings = _settings.Clone();
            _progress = new DownloadProgress();
            _logLines.Clear();
            GameLog.Clear();
            ShowActivity(true);
            SetStatus("Checking");
            StartPolling(100);

            // Refreshes an expired token before launch.
            await SetAccountAsync(await _auth.RestoreAsync(settings.EffectiveClientId, work.Token));
            var session = _account!.Session;
            var progress = _progress;
            process = await Task.Run(() => _game.PrepareAsync(settings, session, version, progress, work.Token), work.Token);
            work.Token.ThrowIfCancellationRequested();

            _progress = null;
            SetStatus("Starting");
            GameService.Start(process, _output.Enqueue);
            _gameRunning = true;
        }
        catch (OperationCanceledException) when (work.IsCancellationRequested)
        {
            _status = "Ready";
            ShowActivity(false, Loc.T("Cancelled"));
        }
        catch (Exception ex) { Fail(ex); }
        finally
        {
            _work = null;
            _progress = null;
            if (!_gameRunning) _timer.Stop();
            Refresh();
        }

        if (_gameRunning && process != null) await WatchAsync(process);
    }

    private bool UsesOfficialLauncher => _settings.EffectiveClientId.Length == 0;

    // We cannot see what the official launcher does next, so never report the game as running.
    private void HandOff(string version)
    {
        try
        {
            if (OfficialLauncher.IsRunning())
            {
                ShowActivity(false, Loc.T("OfficialClose"));
                return;
            }
            OfficialLauncher.WriteProfile(_settings, version);
            ShowActivity(false, Loc.T(OfficialLauncher.TryOpen() ? "OfficialReady" : "OfficialOpen"));
        }
        catch (Exception ex) { Fail(ex); }
    }

    private async Task WatchAsync(Process process)
    {
        using (process)
        {
            var exit = process.WaitForExitAsync();
            // Report "running" only if it survives the first seconds.
            if (await Task.WhenAny(exit, Task.Delay(4000)) != exit)
            {
                SetStatus("Running");
                HideActivity();
                StartPolling(1000);
                if (_settings.MinimizeOnLaunch) WindowState = WindowState.Minimized;
            }
            await exit;
            _gameRunning = false;
            Poll();
            _timer.Stop();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;

            var code = process.ExitCode;
            _status = code == 0 ? "Closed" : "Ready";
            if (code == 0) HideActivity();
            else
            {
                ShowActivity(false, $"{Loc.T("Crashed")} {code}. {Loc.T("GameLog")} → {Loc.T("Play")}.");
                NavPlay.IsChecked = true;
                ShowPage("Play");
            }
        }
        await LoadInstalledFlagsAsync();
        Refresh();
    }

    private async Task LoadInstalledFlagsAsync()
    {
        var shown = _status;
        var panel = ActivityPanel.Visibility;
        var text = ActivityText.Text;
        await LoadVersionsAsync();
        _status = shown;
        ActivityPanel.Visibility = panel;
        ActivityText.Text = text;
    }

    private void CancelClick(object sender, RoutedEventArgs e) => _work?.Cancel();

    private void StartPolling(int ms)
    {
        _timer.Interval = TimeSpan.FromMilliseconds(ms);
        _timer.Start();
    }

    // Runs only while installing or while the game is open.
    private void Poll()
    {
        if (_progress != null)
        {
            var (ratio, detail) = _progress.Snapshot();
            ProgressFill.Width = ProgressTrack.ActualWidth * ratio;
            ProgressDetail.Text = detail;
            if (ratio > 0 && ratio < 1)
                StatusText.Text = ActivityText.Text = $"{Loc.T("Downloading")} {ratio:P0}";
        }
        if (_output.IsEmpty) return;
        while (_output.TryDequeue(out var line))
        {
            _logLines.Enqueue(line);
            if (_logLines.Count > 300) _logLines.Dequeue();
        }
        GameLog.Text = string.Join(Environment.NewLine, _logLines);
        GameLog.ScrollToEnd();
    }

    // ---------- mods ----------

    private string ModsFolder => Path.Combine(_settings.GameDirectory, "mods");

    private void LoadMods()
    {
        try
        {
            ModList.ItemsSource = Directory.Exists(ModsFolder)
                ? Directory.EnumerateFiles(ModsFolder)
                    .Select(f => Path.GetFileName(f))
                    .Where(n => n.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
                    .Order().ToList()
                : new List<string>();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Fail(ex); }
    }

    private void ModAction(Action action)
    {
        try
        {
            Directory.CreateDirectory(ModsFolder);
            action();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or Win32Exception) { Fail(ex); }
        LoadMods();
    }

    private void AddMod(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "Mods (*.jar)|*.jar", Multiselect = true };
        if (dialog.ShowDialog(this) != true) return;
        ModAction(() =>
        {
            foreach (var file in dialog.FileNames)
                File.Copy(file, Path.Combine(ModsFolder, Path.GetFileName(file)), false);
        });
    }

    private void ToggleMod(object sender, RoutedEventArgs e)
    {
        if (ModList.SelectedItem is not string name) return;
        var target = name.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase) ? name[..^".disabled".Length] : name + ".disabled";
        ModAction(() => File.Move(Path.Combine(ModsFolder, name), Path.Combine(ModsFolder, target)));
    }

    private void OpenMods(object sender, RoutedEventArgs e) =>
        ModAction(() => Process.Start(new ProcessStartInfo(ModsFolder) { UseShellExecute = true }));

    // ---------- window ----------

    private async void OpenSettings(object sender, RoutedEventArgs e)
    {
        var names = AllVersions().Select(v => v.Name).ToList();
        var dialog = new SettingsWindow(_settings.Clone(), names) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        var old = _settings;
        _settings = dialog.Result;
        SaveSettings();
        Loc.Instance.Language = _settings.Language;
        ApplyBackground();
        foreach (var panel in Panels(Root)) panel.Refresh();

        VersionList.SelectedItem = AllVersions().FirstOrDefault(v => v.Name == _settings.Version);
        if (old.EffectiveClientId != _settings.EffectiveClientId && _work == null) await SetAccountAsync(null);
        Refresh();
        if (old.GameDirectory != _settings.GameDirectory) await LoadVersionsAsync();
        if (old.EffectiveClientId != _settings.EffectiveClientId) await RestoreSessionAsync();
        if (PageMods.IsVisible) LoadMods();
    }

    private static IEnumerable<GlassPanel> Panels(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is GlassPanel panel) yield return panel;
            foreach (var inner in Panels(child)) yield return inner;
        }
    }

    private void MinimizeClick(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void MaximizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    private void CloseClick(object sender, RoutedEventArgs e) => Close();

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_closing) return;
        e.Cancel = true;
        _closing = true;
        _work?.Cancel();
        _listing?.Cancel();
        SaveSettings();
        // Close() is not allowed from inside Closing, so it runs after the fade.
        Motion.Exit(Root, Close);
    }
}
