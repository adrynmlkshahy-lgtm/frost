using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Nodes;
using FrostClient.Core;

namespace FrostClient.Minecraft;

// Used while no approved client ID is set: the official Minecraft Launcher signs in and runs the game.
// This only writes a profile for it and opens it. No account data is read or written here.
public static class OfficialLauncher
{
    private const string StorePackage = "Microsoft.4297127D64EC6_8wekyb3d8bbwe";
    private static readonly string[] ProfileFiles = ["launcher_profiles.json", "launcher_profiles_microsoft_store.json"];

    public static string DefaultDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");

    // The launcher rewrites its profile file when it exits, which would undo our change.
    public static bool IsRunning() =>
        Process.GetProcessesByName("Minecraft").Length + Process.GetProcessesByName("MinecraftLauncher").Length > 0;

    public static void WriteProfile(AppSettings settings, string version, string? directory = null)
    {
        directory ??= DefaultDirectory;
        var files = ProfileFiles.Select(f => Path.Combine(directory, f)).Where(File.Exists).ToList();
        if (files.Count == 0)
            throw new InvalidOperationException(Loc.T("OfficialMissing"));

        Directory.CreateDirectory(settings.GameDirectory);
        foreach (var file in files)
        {
            JsonObject root;
            try
            {
                root = JsonNode.Parse(File.ReadAllText(file)) as JsonObject ?? throw new JsonException();
            }
            catch (JsonException ex)
            {
                // Never overwrite a file we cannot read.
                throw new InvalidOperationException($"{Loc.T("OfficialUnreadable")} {file}", ex);
            }

            if (root["profiles"] is not JsonObject profiles) root["profiles"] = profiles = new JsonObject();
            var now = DateTime.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'", System.Globalization.CultureInfo.InvariantCulture);
            var profile = new JsonObject
            {
                ["name"] = "FROST CLIENT",
                ["type"] = "custom",
                ["icon"] = "Ice_Packed",
                ["created"] = now,
                ["lastUsed"] = now,
                ["lastVersionId"] = version,
                ["gameDir"] = settings.GameDirectory,
                ["javaArgs"] = $"-Xmx{settings.RamMb}M",
                ["resolution"] = new JsonObject { ["width"] = settings.Width, ["height"] = settings.Height },
            };
            if (!string.IsNullOrWhiteSpace(settings.JavaPath)) profile["javaDir"] = settings.JavaPath;
            profiles["frost-client"] = profile;

            File.Copy(file, file + ".frost-backup", true);
            var temp = file + ".tmp";
            File.WriteAllText(temp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, file, true);
        }
    }

    // False means it was not found and the player has to open it.
    public static bool TryOpen()
    {
        foreach (var folder in new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles })
        {
            var exe = Path.Combine(Environment.GetFolderPath(folder), "Minecraft Launcher", "MinecraftLauncher.exe");
            if (!File.Exists(exe)) continue;
            using var started = Process.Start(new ProcessStartInfo(exe) { UseShellExecute = true });
            return true;
        }
        var store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", StorePackage);
        if (!Directory.Exists(store)) return false;
        using var shell = Process.Start("explorer.exe", $@"shell:AppsFolder\{StorePackage}!Minecraft");
        return true;
    }
}
