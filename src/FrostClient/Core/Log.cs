using System.Text.RegularExpressions;
using FrostClient.Branding;

namespace FrostClient.Core;

public static partial class Log
{
    private static readonly object Gate = new();
    public static readonly string FilePath = Path.Combine(AppInfo.DataDir, "launcher.log");

    [GeneratedRegex(@"eyJ[\w-]+\.[\w-]+\.[\w-]+|(?<=--accessToken\s)\S+")]
    private static partial Regex Secrets();

    public static string Scrub(string text) => Secrets().Replace(text, "[hidden]");

    public static void Write(string message)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(AppInfo.DataDir);
                var file = new FileInfo(FilePath);
                if (file.Exists && file.Length > 1_000_000) file.Delete();
                File.AppendAllText(FilePath, $"{DateTime.Now:s} {Scrub(message)}{Environment.NewLine}");
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
