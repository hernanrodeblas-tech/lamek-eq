using System.IO;
using System.Net.Http;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LamekEQ.App.Localization;
using LamekEQ.App.Services;
using LamekEQ.Core.Profiles;
using LamekEQ.Core.Updates;

namespace LamekEQ.App.ViewModels;

/// <summary>
/// New versions: checks GitHub shortly after start and every 12 hours (if allowed), shows a banner on the main panel
/// and a notice once, and updates in place with one click (download, check, silent install, Lamek EQ opens again).
/// </summary>
public sealed partial class UpdateViewModel : ObservableObject
{
    private static readonly TimeSpan FirstCheck = TimeSpan.FromSeconds(20), Every = TimeSpan.FromHours(12);

    private readonly HttpClient _http;
    private readonly Action<UpdateSettings> _save;
    private readonly Action<string> _notice;
    private readonly Action _exit;
    private readonly DispatcherTimer _timer = new();
    private string? _skipped;
    private string? _announced;
    private CancellationTokenSource? _download;

    /// <summary>Check GitHub at start and every 12 hours.</summary>
    [ObservableProperty] private bool _autoCheck;
    /// <summary>A newer version, when there is one.</summary>
    [ObservableProperty] private ReleaseInfo? _available;
    /// <summary>The banner on the main panel (a newer version the user did not put off).</summary>
    [ObservableProperty] private bool _showBanner;
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string _status = "";
    [ObservableProperty] private bool _statusIsError;

    public string CurrentVersionText => Loc.F("UpdateCurrent", Updater.CurrentVersionText);
    public string AvailableText => Available is { } r ? Loc.F("UpdateAvailable", r.Version.ToString(3)) : "";
    public bool HasUpdate => Available is not null;
    /// <summary>Installed with the installer: updates in place. A copy from the ZIP opens the download page instead.</summary>
    public bool CanInstall => Available?.SetupUrl is not null && Updater.IsInstalledCopy;
    public string InstallText => Loc.T(CanInstall ? "UpdateInstall" : "UpdateDownload");

    public UpdateViewModel(UpdateSettings s, HttpClient http, Action<UpdateSettings> save, Action<string> notice, Action exit)
    {
        _http = http;
        _save = save;
        _notice = notice;
        _exit = exit;
        _autoCheck = s.AutoCheck;
        _skipped = s.SkippedVersion;
        _timer.Tick += async (_, _) => { _timer.Interval = Every; await CheckAsync(manual: false); };
        Loc.Instance.LanguageChanged += () =>
        {
            OnPropertyChanged(nameof(CurrentVersionText));
            OnPropertyChanged(nameof(AvailableText));
            OnPropertyChanged(nameof(InstallText));
        };
        // Demo and documentation instances never go online for this.
        if (!DeviceService.Demo) ScheduleChecks();
    }

    public UpdateSettings ToSettings() => new() { AutoCheck = AutoCheck, SkippedVersion = _skipped };

    partial void OnAutoCheckChanged(bool value)
    {
        _save(ToSettings());
        if (!DeviceService.Demo) ScheduleChecks();
    }

    partial void OnAvailableChanged(ReleaseInfo? value)
    {
        OnPropertyChanged(nameof(AvailableText));
        OnPropertyChanged(nameof(HasUpdate));
        OnPropertyChanged(nameof(CanInstall));
        OnPropertyChanged(nameof(InstallText));
    }

    private void ScheduleChecks()
    {
        _timer.Stop();
        if (!AutoCheck) return;
        _timer.Interval = FirstCheck;
        _timer.Start();
    }

    [RelayCommand]
    private Task CheckNow() => CheckAsync(manual: true);

    private async Task CheckAsync(bool manual)
    {
        if (IsBusy) return;
        IsBusy = true;
        StatusIsError = false;
        if (manual) Status = Loc.T("UpdateChecking");
        try
        {
            var release = await Updater.CheckAsync(_http);
            Available = release is not null && ReleaseCheck.IsNewer(release, Updater.CurrentVersion) ? release : null;
            if (Available is { } r)
            {
                var v = r.Version.ToString(3);
                // Put off by the user: not shown again on its own (a manual check still shows it).
                ShowBanner = manual || v != _skipped;
                Status = AvailableText;
                if (ShowBanner && _announced != v && !manual) { _announced = v; _notice(AvailableText); }
            }
            else
            {
                ShowBanner = false;
                Status = Loc.F("UpdateUpToDate", Updater.CurrentVersionText);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException)
        {
            // Offline at start is normal: only a check the user asked for says so.
            if (manual) { Status = Loc.F("UpdateCheckFailed", ex.Message); StatusIsError = true; }
        }
        finally { IsBusy = false; }
    }

    /// <summary>Banner "Not now": this version is not announced again (a newer one will be).</summary>
    [RelayCommand]
    private void Later()
    {
        if (Available is { } r) _skipped = r.Version.ToString(3);
        ShowBanner = false;
        _save(ToSettings());
    }

    [RelayCommand]
    private void OpenNotes() => Updater.OpenPage(Available?.PageUrl ?? ReleaseCheck.ReleasesPage);

    [RelayCommand]
    private async Task Install()
    {
        if (Available is not { } release || IsBusy) return;
        if (!CanInstall) { Updater.OpenPage(release.PageUrl); return; }
        IsBusy = true;
        StatusIsError = false;
        _download = new CancellationTokenSource();
        try
        {
            var progress = new Progress<double>(p => Status = Loc.F("UpdateDownloading", p * 100));
            Status = Loc.F("UpdateDownloading", 0.0);
            var path = await Updater.DownloadAsync(_http, release, progress, _download.Token);
            Status = Loc.T("UpdateInstalling");
            if (!Updater.RunInstaller(path)) { Status = Loc.T("UpdateCancelled"); return; }
            // The installer replaces the files and opens Lamek EQ again: leave now (the 7.1 bridge gives the sound back).
            _exit();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidDataException or InvalidOperationException or UnauthorizedAccessException)
        {
            Status = Loc.F("UpdateFailed", ex.Message);
            StatusIsError = true;
        }
        finally
        {
            IsBusy = false;
            _download?.Dispose();
            _download = null;
        }
    }

    public void Dispose()
    {
        _timer.Stop();
        _download?.Cancel();
    }
}
