using System.Windows;
using System.Windows.Controls;
using FrostClient.Core;
using Microsoft.Win32;

namespace FrostClient.UI;

public partial class SettingsWindow : Window, IBackdropHost
{
    public AppSettings Result { get; private set; }
    public BackdropView Backdrop => BackdropImage;

    public SettingsWindow(AppSettings settings, IReadOnlyList<string> versions)
    {
        Result = settings;
        InitializeComponent();
        BackdropImage.Load(settings.BackgroundPath);
        Ram.Maximum = Math.Max(2048, SettingsStore.PhysicalRamMb);
        Versions.ItemsSource = versions;
        Fill(settings);
        SourceInitialized += (_, _) => Motion.RoundCorners(this);
        Loaded += (_, _) => Motion.Enter(Root);
    }

    private void Fill(AppSettings s)
    {
        Ram.Value = s.RamMb;
        Folder.Text = s.GameDirectory;
        Versions.SelectedItem = s.Version;
        ResWidth.Text = s.Width.ToString();
        ResHeight.Text = s.Height.ToString();
        Fullscreen.IsChecked = s.Fullscreen;
        Minimize.IsChecked = s.MinimizeOnLaunch;
        LanguageBox.SelectedIndex = s.Language == "de" ? 1 : 0;
        BackgroundFile.Text = s.BackgroundPath;
        Overlay.Value = s.Overlay;
        ParallaxBox.IsChecked = s.Parallax;
        Java.Text = s.JavaPath;
        ClientId.Text = s.ClientId;
        // ValueChanged does not fire when a value equals the slider default.
        Shade.Opacity = Overlay.Value;
        RamLabel.Text = $"{Loc.T("Ram")}: {Ram.Value:0} / {SettingsStore.PhysicalRamMb}";
    }

    private void RamChanged(object sender, RoutedPropertyChangedEventArgs<double> e) =>
        RamLabel.Text = $"{Loc.T("Ram")}: {e.NewValue:0} / {SettingsStore.PhysicalRamMb}";

    private void OverlayChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => Shade.Opacity = e.NewValue;

    private void BrowseDirectory(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        if (dialog.ShowDialog(this) == true) Folder.Text = dialog.FolderName;
    }

    private void BrowseBackground(object sender, RoutedEventArgs e) => Pick(BackgroundFile, "Images|*.jpg;*.jpeg;*.png;*.bmp");
    private void BrowseJava(object sender, RoutedEventArgs e) => Pick(Java, "Java|javaw.exe;java.exe");

    private void Pick(TextBox target, string filter)
    {
        var dialog = new OpenFileDialog { Filter = filter };
        if (dialog.ShowDialog(this) == true) target.Text = dialog.FileName;
    }

    // Keeps the client ID: it is setup, not a preference.
    private void ResetClick(object sender, RoutedEventArgs e) =>
        Fill(new AppSettings { ClientId = ClientId.Text, Version = Result.Version }.Normalize(SettingsStore.PhysicalRamMb));

    private void SaveClick(object sender, RoutedEventArgs e)
    {
        var s = Result.Clone();
        s.RamMb = (int)Ram.Value;
        s.GameDirectory = Path.IsPathFullyQualified(Folder.Text.Trim()) ? Folder.Text.Trim() : Result.GameDirectory;
        s.Version = Versions.SelectedItem as string ?? Result.Version;
        s.Width = int.TryParse(ResWidth.Text, out var w) ? w : Result.Width;
        s.Height = int.TryParse(ResHeight.Text, out var h) ? h : Result.Height;
        s.Fullscreen = Fullscreen.IsChecked == true;
        s.MinimizeOnLaunch = Minimize.IsChecked == true;
        s.Language = (string)((ComboBoxItem)LanguageBox.SelectedItem).Tag;
        s.BackgroundPath = BackgroundFile.Text.Trim();
        s.Overlay = Overlay.Value;
        s.Parallax = ParallaxBox.IsChecked == true;
        s.JavaPath = Java.Text.Trim().Trim('"');
        s.ClientId = ClientId.Text.Trim();
        Result = s.Normalize(SettingsStore.PhysicalRamMb);
        DialogResult = true;
    }
}
