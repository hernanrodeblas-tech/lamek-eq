using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using Microsoft.Win32;
using LamekEQ.Core.Updates;

namespace LamekEQ.App.Services;

/// <summary>
/// Updates: asks GitHub for the latest release, downloads its installer (checked against the size and SHA-256 GitHub
/// gives) and runs it silently with administrator rights; the installer closes nothing of the user's, keeps the chosen
/// options (start with Windows, desktop icon…) and opens Lamek EQ again when it is done. A copy run from the ZIP
/// (not installed) is only told where to download.
/// </summary>
public static class Updater
{
    /// <summary>The installer's AppId (installer\LamekEQ.iss): its uninstall entry says where Lamek EQ is installed.</summary>
    private const string UninstallKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\{7E3A2C5B-4F1D-4C8E-9B2A-6D5E4F3C2B1A}_is1";

    public static Version CurrentVersion { get; } =
        ReleaseCheck.Normalize(typeof(Updater).Assembly.GetName().Version ?? new Version(0, 0));

    public static string CurrentVersionText => $"{CurrentVersion.Major}.{CurrentVersion.Minor}.{CurrentVersion.Build}";

    /// <summary>This copy is the one the installer put in place (so the installer can replace it).</summary>
    public static bool IsInstalledCopy
    {
        get
        {
            try
            {
                using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
                using var key = hklm.OpenSubKey(UninstallKey);
                if (key?.GetValue("InstallLocation") is not string location || location.Length == 0) return false;
                return string.Equals(Path.GetFullPath(location).TrimEnd('\\'), Path.GetFullPath(AppContext.BaseDirectory).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or IOException or UnauthorizedAccessException or ArgumentException) { return false; }
        }
    }

    /// <summary>The latest release, or null if there is none usable. Throws on network errors.</summary>
    public static async Task<ReleaseInfo?> CheckAsync(HttpClient http, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ReleaseCheck.LatestApiUrl);
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await http.SendAsync(request, ct);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null; // nothing published yet
        response.EnsureSuccessStatusCode();
        return ReleaseCheck.Parse(await response.Content.ReadAsStringAsync(ct));
    }

    private static string DownloadFolder => Path.Combine(Path.GetTempPath(), "LamekEQ-update");

    /// <summary>Downloads the installer and checks it; returns its path. Throws if it does not match what GitHub announced.</summary>
    public static async Task<string> DownloadAsync(HttpClient http, ReleaseInfo release, IProgress<double>? progress, CancellationToken ct = default)
    {
        if (release.SetupUrl is not { } url) throw new InvalidOperationException("no installer in this release");
        Directory.CreateDirectory(DownloadFolder);
        foreach (var old in Directory.EnumerateFiles(DownloadFolder, "LamekEQ-Setup-*.exe"))
            try { File.Delete(old); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        var path = Path.Combine(DownloadFolder, $"LamekEQ-Setup-{release.Version.ToString(3)}.exe");
        var partial = path + ".part";

        using (var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct))
        {
            response.EnsureSuccessStatusCode();
            long total = response.Content.Headers.ContentLength ?? release.SetupSize;
            await using var source = await response.Content.ReadAsStreamAsync(ct);
            await using var target = new FileStream(partial, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
            var buffer = new byte[81920];
            long done = 0;
            int read;
            while ((read = await source.ReadAsync(buffer, ct)) > 0)
            {
                await target.WriteAsync(buffer.AsMemory(0, read), ct);
                done += read;
                if (total > 0) progress?.Report(Math.Min(1, (double)done / total));
            }
        }

        var info = new FileInfo(partial);
        if (release.SetupSize > 0 && info.Length != release.SetupSize)
        {
            File.Delete(partial);
            throw new InvalidDataException($"size {info.Length} ≠ {release.SetupSize}");
        }
        if (release.SetupSha256 is { } expected)
        {
            string actual;
            await using (var f = File.OpenRead(partial)) actual = Convert.ToHexString(await SHA256.HashDataAsync(f, ct)).ToLowerInvariant();
            if (actual != expected)
            {
                File.Delete(partial);
                throw new InvalidDataException("SHA-256 does not match");
            }
        }
        File.Move(partial, path, overwrite: true);
        return path;
    }

    /// <summary>
    /// Starts the installer silently (Windows asks for administrator rights). False if the user said no. Extras are
    /// never added on an update: /UPDATE=1 makes the installer skip them (no Equalizer APO or VB-CABLE downloads) and open
    /// Lamek EQ again at the end.
    /// </summary>
    public static bool RunInstaller(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path, "/SILENT /SUPPRESSMSGBOXES /NORESTART /NOCANCEL /UPDATE=1")
            {
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = Path.GetDirectoryName(path)!,
            });
            return true;
        }
        catch (System.ComponentModel.Win32Exception) { return false; }
    }

    public static void OpenPage(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (System.ComponentModel.Win32Exception) { }
    }
}
