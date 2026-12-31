namespace FrostClient.Branding;

public static class AppInfo
{
    public const string Name = "FROST CLIENT";
    public const string Version = "1.0.0";

    // Your Azure application (client) ID. Can also be entered in Settings. See README.
    public const string DefaultClientId = "";

    public static readonly string DataDir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FrostClient");
}
