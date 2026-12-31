using System.Diagnostics;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.ProcessBuilder;
using FrostClient.Core;

namespace FrostClient.Minecraft;

public sealed record GameVersion(string Name, DateTimeOffset Released, bool Installed)
{
    public string Info => (Installed ? "● installed   " : "") + (Released.Year > 2000 ? Released.ToString("yyyy-MM-dd") : "");
}

public sealed class GameService
{
    // Releases only. Locally installed Fabric/Forge profiles also report as "release".
    public async Task<(IReadOnlyList<GameVersion> Versions, string? Latest)> ListAsync(string directory, CancellationToken token)
    {
        var path = new MinecraftPath(directory);
        var all = await new MinecraftLauncher(path).GetAllVersionsAsync(token);
        var releases = all
            .Where(v => v.Type == "release")
            .Select(v => new GameVersion(v.Name, v.ReleaseTime, File.Exists(path.GetVersionJarPath(v.Name))))
            .ToList();
        return (releases, all.LatestReleaseName);
    }

    // Existing files are checked by hash, so only missing or damaged ones are downloaded again.
    public async Task<Process> PrepareAsync(AppSettings settings, MSession session, string version,
        DownloadProgress progress, CancellationToken token)
    {
        Directory.CreateDirectory(settings.GameDirectory);
        var launcher = new MinecraftLauncher(new MinecraftPath(settings.GameDirectory));
        await launcher.InstallAsync(version, progress, progress, token);
        token.ThrowIfCancellationRequested();

        var option = new MLaunchOption
        {
            Session = session,
            MaximumRamMb = settings.RamMb,
            MinimumRamMb = Math.Min(1024, settings.RamMb),
            ScreenWidth = settings.Width,
            ScreenHeight = settings.Height,
            FullScreen = settings.Fullscreen,
        };
        // Left empty, the library uses the Java runtime Mojang specifies for this version.
        if (!string.IsNullOrWhiteSpace(settings.JavaPath))
        {
            if (!File.Exists(settings.JavaPath))
                throw new InvalidOperationException("The Java path in Settings does not exist.");
            option.JavaPath = settings.JavaPath;
        }
        return await launcher.BuildProcessAsync(version, option, token);
    }

    // Returns only after Windows has really created the process.
    public static void Start(Process process, Action<string> output)
    {
        var info = process.StartInfo;
        info.UseShellExecute = false;
        info.CreateNoWindow = true;
        info.RedirectStandardOutput = true;
        info.RedirectStandardError = true;
        process.EnableRaisingEvents = true;
        process.OutputDataReceived += (_, e) => { if (e.Data != null) output(Log.Scrub(e.Data)); };
        process.ErrorDataReceived += (_, e) => { if (e.Data != null) output(Log.Scrub(e.Data)); };
        if (!process.Start())
            throw new InvalidOperationException("Minecraft process could not be started.");
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }
}
