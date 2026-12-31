using CmlLib.Core;
using CmlLib.Core.Installers;

namespace FrostClient.Minecraft;

// Installer threads report very often. Keep only the latest values; the UI polls them.
public sealed class DownloadProgress : IProgress<InstallerProgressChangedEventArgs>, IProgress<ByteProgress>
{
    private long _total, _done;
    private volatile InstallerProgressChangedEventArgs? _file;

    public void Report(InstallerProgressChangedEventArgs value) => _file = value;

    public void Report(ByteProgress value)
    {
        Interlocked.Exchange(ref _total, value.TotalBytes);
        Interlocked.Exchange(ref _done, value.ProgressedBytes);
    }

    public (double Ratio, string Detail) Snapshot()
    {
        long total = Interlocked.Read(ref _total), done = Interlocked.Read(ref _done);
        var file = _file;
        var ratio = total > 0 ? Math.Clamp((double)done / total, 0, 1) : 0;
        var detail = file == null ? "" : $"{file.ProgressedTasks}/{file.TotalTasks}  {file.Name}";
        return (ratio, detail);
    }
}
