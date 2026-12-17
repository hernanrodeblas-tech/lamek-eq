using Microsoft.Win32;

namespace LamekEQ.App.Services;

/// <summary>"Start with Windows" through the current user's Run key (no admin rights needed).</summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValue = "LamekEQ";
    public const string MinimizedArgument = "--minimized";

    public static bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(RunValue) is string;
        }
    }

    /// <summary>The Run value the app used while it was called OpenAural.</summary>
    private const string LegacyRunValue = "OpenAural";

    /// <summary>First start after the rename: an old "start with Windows" entry becomes ours, pointing at this exe.</summary>
    public static void MigrateLegacy()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key?.GetValue(LegacyRunValue) is not string) return;
            key.DeleteValue(LegacyRunValue, throwOnMissingValue: false);
            Set(true);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException) { }
    }

    public static void Set(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.SetValue(RunValue, $"\"{Environment.ProcessPath}\" {MinimizedArgument}");
        else key.DeleteValue(RunValue, throwOnMissingValue: false);
    }
}
