using System.ComponentModel;

namespace FrostClient.Core;

// XAML binds to the indexer, so changing Language updates the whole UI at once.
public sealed class Loc : INotifyPropertyChanged
{
    public static Loc Instance { get; } = new();
    public event PropertyChangedEventHandler? PropertyChanged;

    private string _language = "en";
    public string Language
    {
        get => _language;
        set { _language = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]")); }
    }

    public string this[string key] =>
        Table.TryGetValue(key, out var t) ? (_language == "de" ? t.De : t.En) : key;

    public static string T(string key) => Instance[key];

    private static readonly Dictionary<string, (string En, string De)> Table = new()
    {
        ["OfficialName"] = ("Official launcher", "Offizieller Launcher"),
        ["OfficialAccount"] = ("Sign-in happens in the Minecraft Launcher", "Anmeldung erfolgt im Minecraft Launcher"),
        ["OfficialReady"] = ("Profile “FROST CLIENT” is ready. Press Play in the Minecraft Launcher.", "Profil „FROST CLIENT“ ist bereit. Im Minecraft Launcher auf Spielen klicken."),
        ["OfficialOpen"] = ("Profile “FROST CLIENT” is ready. Open the Minecraft Launcher and press Play.", "Profil „FROST CLIENT“ ist bereit. Minecraft Launcher öffnen und auf Spielen klicken."),
        ["OfficialClose"] = ("Close the Minecraft Launcher completely, then press PLAY again.", "Minecraft Launcher vollständig schließen und erneut auf SPIELEN klicken."),
        ["OfficialMissing"] = ("Install the official Minecraft Launcher, open it once, close it, then press PLAY again.", "Offiziellen Minecraft Launcher installieren, einmal öffnen, schließen und erneut auf SPIELEN klicken."),
        ["OfficialUnreadable"] = ("The official launcher's profile file is damaged and was left unchanged:", "Die Profildatei des offiziellen Launchers ist beschädigt und blieb unverändert:"),
        ["Home"] = ("Home", "Start"),
        ["Play"] = ("Play", "Spielen"),
        ["Versions"] = ("Versions", "Versionen"),
        ["Mods"] = ("Mods", "Mods"),
        ["Settings"] = ("Settings", "Einstellungen"),
        ["PlayButton"] = ("PLAY", "SPIELEN"),
        ["Cancel"] = ("Cancel", "Abbrechen"),
        ["SignIn"] = ("Sign in with Microsoft", "Mit Microsoft anmelden"),
        ["SignOut"] = ("Sign out", "Abmelden"),
        ["SignedOut"] = ("Not signed in", "Nicht angemeldet"),
        ["SignedIn"] = ("Microsoft account", "Microsoft-Konto"),
        ["SigningIn"] = ("Waiting for Microsoft sign-in in your browser…", "Warte auf die Microsoft-Anmeldung im Browser…"),
        ["Restoring"] = ("Restoring your session…", "Sitzung wird wiederhergestellt…"),
        ["Tagline"] = ("Java Edition launcher", "Launcher für die Java Edition"),
        ["Selected"] = ("Selected version", "Ausgewählte Version"),
        ["NoVersion"] = ("none", "keine"),
        ["Ready"] = ("Ready", "Bereit"),
        ["LoadingVersions"] = ("Loading version list…", "Versionsliste wird geladen…"),
        ["Checking"] = ("Checking game files…", "Spieldateien werden geprüft…"),
        ["Downloading"] = ("Downloading", "Wird heruntergeladen"),
        ["Starting"] = ("Starting Minecraft…", "Minecraft wird gestartet…"),
        ["Running"] = ("Minecraft is running", "Minecraft läuft"),
        ["Closed"] = ("Minecraft closed", "Minecraft wurde beendet"),
        ["Crashed"] = ("Minecraft stopped with exit code", "Minecraft wurde beendet mit Code"),
        ["Cancelled"] = ("Cancelled", "Abgebrochen"),
        ["Search"] = ("Search versions", "Versionen suchen"),
        ["Refresh"] = ("Refresh", "Aktualisieren"),
        ["AddMod"] = ("Add mod", "Mod hinzufügen"),
        ["Toggle"] = ("Enable / disable", "Aktivieren / deaktivieren"),
        ["OpenFolder"] = ("Open folder", "Ordner öffnen"),
        ["ModsNote"] = ("Vanilla releases do not load mods. Install Fabric or Forge into this game directory, then pick that version.",
                        "Vanilla-Versionen laden keine Mods. Installiere Fabric oder Forge in dieses Spielverzeichnis und wähle dann diese Version."),
        ["GameLog"] = ("Game output", "Spielausgabe"),
        ["Ram"] = ("Memory (MB)", "Arbeitsspeicher (MB)"),
        ["Directory"] = ("Game directory", "Spielverzeichnis"),
        ["Browse"] = ("Browse", "Durchsuchen"),
        ["Version"] = ("Game version", "Spielversion"),
        ["Resolution"] = ("Resolution (width × height)", "Auflösung (Breite × Höhe)"),
        ["Fullscreen"] = ("Fullscreen", "Vollbild"),
        ["Language"] = ("Language", "Sprache"),
        ["Background"] = ("Background image (empty = built in)", "Hintergrundbild (leer = Standard)"),
        ["Overlay"] = ("Background darkness", "Hintergrundabdunklung"),
        ["Parallax"] = ("Background parallax", "Parallaxe"),
        ["Java"] = ("Java executable (empty = managed automatically)", "Java-Programm (leer = automatisch)"),
        ["ClientId"] = ("Azure client ID (for Microsoft sign-in)", "Azure-Client-ID (für die Microsoft-Anmeldung)"),
        ["Minimize"] = ("Minimize when the game starts", "Beim Spielstart minimieren"),
        ["Reset"] = ("Reset settings", "Zurücksetzen"),
        ["Save"] = ("Save", "Speichern"),
    };
}
