using Microsoft.Win32;

namespace LamekEQ.App.Services;

public sealed record ApoInfo(bool Installed, string? InstallPath, string? ConfigPath)
{
    /// <summary>
    /// The tool that installs APO on devices: DeviceSelector.exe since Equalizer APO 1.4, Configurator.exe before.
    /// </summary>
    public string? DeviceSelectorPath =>
        InstallPath is null
            ? null
            : new[] { "DeviceSelector.exe", "Configurator.exe" }
                .Select(name => Path.Combine(InstallPath, name))
                .FirstOrDefault(File.Exists);
}

/// <summary>Finds Equalizer APO and whether it is attached to a given output device.</summary>
public static class ApoLocator
{
    private const string DefaultInstall = @"C:\Program Files\EqualizerAPO";

    public static ApoInfo Detect()
    {
        // Development: point the app at a scratch "config" folder instead of the real Equalizer APO.
        if (Environment.GetEnvironmentVariable("LAMEKEQ_APO_CONFIG") is { Length: > 0 } fake)
        {
            Directory.CreateDirectory(fake);
            return new ApoInfo(true, null, fake);
        }

        string? install = null, config = null;
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = hklm.OpenSubKey(@"SOFTWARE\EqualizerAPO");
            install = key?.GetValue("InstallPath") as string;
            config = key?.GetValue("ConfigPath") as string;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException) { }

        install ??= Directory.Exists(DefaultInstall) ? DefaultInstall : null;
        config ??= install is not null ? Path.Combine(install, "config") : null;
        bool ok = config is not null && Directory.Exists(config);
        return new ApoInfo(ok, install, ok ? config : null);
    }

    /// <summary>
    /// True when one of the device's audio effects (FxProperties) is a COM class served by EqualizerAPO.dll;
    /// null when it cannot be determined. Resolving the CLSID avoids hard-coding Equalizer APO's GUIDs.
    /// </summary>
    public static bool? IsAttachedTo(string endpointGuid, bool capture = false)
    {
        try
        {
            using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var fx = hklm.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\{(capture ? "Capture" : "Render")}\{endpointGuid}\FxProperties");
            if (fx is null) return false;
            foreach (var name in fx.GetValueNames())
            {
                if (fx.GetValue(name) is not string value || !Guid.TryParse(value, out var clsid)) continue;
                using var server = hklm.OpenSubKey($@"SOFTWARE\Classes\CLSID\{clsid:B}\InprocServer32");
                if (server?.GetValue(null) is string dll && dll.Contains("EqualizerAPO", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return null;
        }
    }
}
