using System.Text.Json;
using System.Text.Json.Serialization;
using LamekEQ.Core.Dsp;

namespace LamekEQ.Core.Profiles;

/// <summary>Loads and saves <see cref="AppSettings"/> as JSON.</summary>
public sealed class SettingsStore(string path)
{
    /// <summary>%APPDATA%\LamekEQ, or the folder in the LAMEKEQ_DATA_DIR environment variable (development: an
    /// isolated copy of the app that cannot touch the real settings).</summary>
    public static string DefaultDirectory =>
        Environment.GetEnvironmentVariable("LAMEKEQ_DATA_DIR") is { Length: > 0 } dir
            ? dir
            : System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LamekEQ");

    public static SettingsStore CreateDefault() => new(System.IO.Path.Combine(DefaultDirectory, "settings.json"));

    /// <summary>Where the app kept its data while it was called OpenAural.</summary>
    public static string LegacyDirectory =>
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenAural");

    /// <summary>
    /// First start after the rename: the old data folder (settings, imported heads, downloads, hearing history) becomes
    /// the new one, and paths inside settings.json that pointed into it are rewritten. Moved when possible, copied when
    /// the old folder is in use (an old copy of the app still open). Does nothing when there is no old folder or the
    /// new one already holds data. Returns true when it migrated.
    /// </summary>
    public static bool MigrateLegacyDirectory(string legacy, string current)
    {
        if (!Directory.Exists(legacy)) return false;
        if (Directory.Exists(current) && Directory.EnumerateFileSystemEntries(current).Any()) return false;
        try
        {
            if (Directory.Exists(current)) Directory.Delete(current);
            Directory.Move(legacy, current);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            CopyDirectory(legacy, current);
        }
        var settings = System.IO.Path.Combine(current, "settings.json");
        if (File.Exists(settings))
        {
            var text = File.ReadAllText(settings);
            // Paths are JSON-escaped in the file (one backslash written as two); the folder may differ in case.
            var fixedText = System.Text.RegularExpressions.Regex.Replace(text,
                System.Text.RegularExpressions.Regex.Escape(legacy.Replace("\\", "\\\\")),
                current.Replace("\\", "\\\\").Replace("$", "$$"), System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            if (fixedText != text) AtomicFile.WriteAllText(settings, fixedText);
        }
        return true;
    }

    private static void CopyDirectory(string from, string to)
    {
        Directory.CreateDirectory(to);
        foreach (var file in Directory.EnumerateFiles(from, "*", SearchOption.AllDirectories))
        {
            var target = System.IO.Path.Combine(to, System.IO.Path.GetRelativePath(from, file));
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
            try { File.Copy(file, target, overwrite: false); }
            catch (IOException) { /* a file in use (a log being written): the rest still comes along */ }
        }
    }

    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() },
    };

    public string Path { get; } = path;

    /// <summary>A new install opens with the cockpit. Settings that exist keep their view, also those from before it was saved (cards).</summary>
    private static AppSettings NewInstall() => new() { Ui = new UiSettings { Layout = DashboardLayout.Cockpit } };

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(Path)) return NewInstall();
            var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(Path), JsonOptions) ?? new AppSettings();
            return s with { Version = 2, Ui = s.Ui is { } ui ? ui with { Tray = ui.Tray ?? new TrayMenuSettings() } : new UiSettings(), Devices = s.Devices.Select(d => d.Migrated()).ToList() };
        }
        catch (JsonException)
        {
            // Keep the broken file for inspection and start fresh rather than refusing to start.
            File.Copy(Path, Path + ".broken", overwrite: true);
            return NewInstall();
        }
    }

    public void Save(AppSettings settings) =>
        AtomicFile.WriteAllText(Path, JsonSerializer.Serialize(settings, JsonOptions));
}
