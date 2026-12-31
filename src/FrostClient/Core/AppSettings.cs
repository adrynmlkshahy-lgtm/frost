using System.Text.Json;
using FrostClient.Branding;

namespace FrostClient.Core;

public sealed class AppSettings
{
    public int RamMb { get; set; } = 4096;
    public string GameDirectory { get; set; } = DefaultGameDirectory;
    public string? Version { get; set; }
    public int Width { get; set; } = 1280;
    public int Height { get; set; } = 720;
    public bool Fullscreen { get; set; }
    public string Language { get; set; } = "en";
    public string BackgroundPath { get; set; } = "";
    public double Overlay { get; set; } = 0.35;
    public bool Parallax { get; set; } = true;
    public string JavaPath { get; set; } = "";
    public string ClientId { get; set; } = "";
    public bool MinimizeOnLaunch { get; set; } = true;

    public static string DefaultGameDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".frostclient");

    public string EffectiveClientId =>
        string.IsNullOrWhiteSpace(ClientId) ? AppInfo.DefaultClientId : ClientId.Trim();

    public AppSettings Clone() => (AppSettings)MemberwiseClone();

    // Repairs values from a hand-edited or outdated file.
    public AppSettings Normalize(int maxRamMb)
    {
        RamMb = Math.Clamp(RamMb, 1024, Math.Max(1024, maxRamMb));
        Width = Math.Clamp(Width, 640, 7680);
        Height = Math.Clamp(Height, 480, 4320);
        Overlay = double.IsFinite(Overlay) ? Math.Clamp(Overlay, 0.15, 0.8) : 0.35;
        if (string.IsNullOrWhiteSpace(GameDirectory)) GameDirectory = DefaultGameDirectory;
        if (Language is not ("en" or "de")) Language = "en";
        BackgroundPath ??= "";
        JavaPath ??= "";
        ClientId ??= "";
        return this;
    }
}

public sealed class SettingsStore(string? path = null)
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path = path ?? Path.Combine(AppInfo.DataDir, "settings.json");

    public static int PhysicalRamMb =>
        (int)Math.Min(int.MaxValue, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes / (1024 * 1024));

    public AppSettings Load()
    {
        try
        {
            if (File.Exists(_path))
                return (JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path)) ?? new()).Normalize(PhysicalRamMb);
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            Log.Write($"Settings unreadable, using defaults: {ex.Message}");
            try { File.Copy(_path, _path + ".bad", true); }
            catch (Exception copy) when (copy is IOException or UnauthorizedAccessException) { }
        }
        return new AppSettings().Normalize(PhysicalRamMb);
    }

    // Write to a temp file, then swap, so a crash cannot leave half a file.
    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
        File.Move(temp, _path, true);
    }
}
