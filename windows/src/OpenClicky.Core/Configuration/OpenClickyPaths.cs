// New on Windows (no single Swift twin): every path the Mac app spelled out in place —
// ~/.HiKlickey (shared with the CLI), ~/Library/Application Support/HiKlickey,
// ~/Library/Logs/HiKlickey — in one class, so tests can move them all under a temp directory.

namespace HiKlickey.Core.Configuration;

public static class HiKlickeyPaths
{
    private static readonly object OverrideLock = new();
    private static string? homeDirectoryOverride;
    private static string? localAppDataOverride;

    /// <summary>%USERPROFILE% (the Mac's ~), unless a test moved it.</summary>
    public static string HomeDirectory
    {
        get
        {
            lock (OverrideLock)
            {
                return homeDirectoryOverride ?? Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            }
        }
    }

    /// <summary>%LOCALAPPDATA%, unless a test moved it.</summary>
    public static string LocalAppDataDirectory
    {
        get
        {
            lock (OverrideLock)
            {
                return localAppDataOverride ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            }
        }
    }

    /// <summary>Moves the home and local app data roots (tests). Null leaves that root as it is.</summary>
    public static void OverrideRoots(string? homeDirectory, string? localAppDataDirectory)
    {
        lock (OverrideLock)
        {
            homeDirectoryOverride = homeDirectory;
            localAppDataOverride = localAppDataDirectory;
        }
    }

    public static void ResetOverrides() => OverrideRoots(null, null);

    // ~/.HiKlickey — the same folder and files as the CLI and the Mac app.

    /// <summary>%USERPROFILE%\.HiKlickey</summary>
    public static string SettingsDirectory => Path.Combine(HomeDirectory, ".HiKlickey");

    /// <summary>%USERPROFILE%\.HiKlickey\shell.json</summary>
    public static string ShellSettingsFile => Path.Combine(SettingsDirectory, "shell.json");

    /// <summary>%USERPROFILE%\.HiKlickey\dictation (styles, dictionary, shortcuts JSON).</summary>
    public static string DictationDirectory => Path.Combine(SettingsDirectory, "dictation");

    /// <summary>%USERPROFILE%\.HiKlickey\skills (the user's skill library, shared with the CLI).</summary>
    public static string UserSkillsDirectory => Path.Combine(SettingsDirectory, "skills");

    /// <summary>%USERPROFILE%\.HiKlickey\app-skills (the last fallback for app-teaching skills).</summary>
    public static string AppSkillsFallbackDirectory => Path.Combine(SettingsDirectory, "app-skills");

    /// <summary>%USERPROFILE%\HiKlickey — the agent's default workspace.</summary>
    public static string DefaultWorkspace => Path.Combine(HomeDirectory, "HiKlickey");

    // %LOCALAPPDATA%\HiKlickey — the Mac's Application Support and Logs folders.

    /// <summary>%LOCALAPPDATA%\HiKlickey</summary>
    public static string AppDataDirectory => Path.Combine(LocalAppDataDirectory, "HiKlickey");

    /// <summary>%LOCALAPPDATA%\HiKlickey\Logs</summary>
    public static string LogsDirectory => Path.Combine(AppDataDirectory, "Logs");

    /// <summary>%LOCALAPPDATA%\HiKlickey\Logs\app.log</summary>
    public static string LogFile => Path.Combine(LogsDirectory, "app.log");

    /// <summary>%LOCALAPPDATA%\HiKlickey\Models (Kokoro, Parakeet, …).</summary>
    public static string ModelsDirectory => Path.Combine(AppDataDirectory, "Models");

    /// <summary>%LOCALAPPDATA%\HiKlickey\dictation.sqlite (the take history).</summary>
    public static string DictationDatabaseFile => Path.Combine(AppDataDirectory, "dictation.sqlite");

    /// <summary>%LOCALAPPDATA%\HiKlickey\preferences.json (the UserDefaults replacement).</summary>
    public static string PreferencesFile => Path.Combine(AppDataDirectory, "preferences.json");

    /// <summary>
    /// "~", "~/x" and "~\x" against the home directory, and %VARIABLES% expanded — the Windows
    /// form of NSString.expandingTildeInPath.
    /// </summary>
    public static string ExpandTilde(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;
        var expanded = path;
        if (expanded == "~")
        {
            expanded = HomeDirectory;
        }
        else if (expanded.StartsWith("~/", StringComparison.Ordinal) || expanded.StartsWith("~\\", StringComparison.Ordinal))
        {
            expanded = Path.Combine(HomeDirectory, expanded[2..]);
        }
        if (expanded.Contains('%')) expanded = Environment.ExpandEnvironmentVariables(expanded);
        return expanded;
    }
}
