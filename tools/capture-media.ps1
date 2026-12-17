# Regenerates the screenshots and animations in docs\media (for the README, the guide and the media kit).
#
# The app captures itself (see src\LamekEQ.App\Services\MediaCapture.cs) in a fully isolated demo instance:
# throw-away settings folder, fake Equalizer APO folder and made-up audio outputs. Your real settings, devices and
# sound are never touched. It needs an internet connection (the demo profiles use real AutoEQ corrections) and the
# window must stay visible on screen while it runs (about two minutes per language).
#
#   powershell -ExecutionPolicy Bypass -File tools\capture-media.ps1            # Spanish and English
#   powershell -ExecutionPolicy Bypass -File tools\capture-media.ps1 -Languages es
#   ... -Ffmpeg C:\path\ffmpeg.exe              # also records the tour video (about 3 minutes more per language)
#   ... -Ffmpeg C:\path\ffmpeg.exe -VideoOnly   # only the video
param(
    [string[]]$Languages = @('es', 'en'),
    [string]$Exe = '',
    [int]$TimeoutSeconds = 420,
    # ffmpeg.exe for the tour video (docs\media\<lang>\video\tour.mp4); without it no video is recorded.
    [string]$Ffmpeg = $env:LAMEKEQ_FFMPEG,
    # Only the tour video: the screenshots and animations are left as they are.
    [switch]$VideoOnly
)
if ($VideoOnly -and -not $Ffmpeg) { throw '-VideoOnly needs -Ffmpeg <path to ffmpeg.exe>' }
if ($Ffmpeg) { $TimeoutSeconds += 900 }

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$out = Join-Path $repo 'docs\media'

if (-not $Exe) {
    $build = Join-Path $env:TEMP 'lamekeq-capture-build'
    & dotnet build (Join-Path $repo 'src\LamekEQ.App') -c Release -o $build --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $Exe = Join-Path $build 'LamekEQ.exe'
}

foreach ($lang in $Languages) {
    $work = Join-Path $env:TEMP "lamekeq-capture-$lang"
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    New-Item -ItemType Directory -Force "$work\data", "$work\apo" | Out-Null
    # A fake Equalizer APO folder that already includes Lamek EQ's file, so the app shows itself as connected.
    Set-Content "$work\apo\config.txt" @('# fake Equalizer APO config for the documentation capture', "Include: $work\apo\LamekEQ\lamekeq.txt") -Encoding ASCII
    if ($VideoOnly) { Remove-Item "$out\$lang\video" -Recurse -Force -ErrorAction SilentlyContinue }
    elseif (Test-Path "$out\$lang") { Remove-Item "$out\$lang" -Recurse -Force }

    $psi = New-Object System.Diagnostics.ProcessStartInfo $Exe
    $psi.UseShellExecute = $false
    $psi.EnvironmentVariables['LAMEKEQ_DEMO'] = '1'
    $psi.EnvironmentVariables['LAMEKEQ_DATA_DIR'] = "$work\data"
    $psi.EnvironmentVariables['LAMEKEQ_APO_CONFIG'] = "$work\apo"
    $psi.EnvironmentVariables['LAMEKEQ_CAPTURE'] = $out
    $psi.EnvironmentVariables['LAMEKEQ_CAPTURE_LANG'] = $lang
    if ($Ffmpeg) { $psi.EnvironmentVariables['LAMEKEQ_FFMPEG'] = $Ffmpeg }
    if ($VideoOnly) { $psi.EnvironmentVariables['LAMEKEQ_CAPTURE_ONLY'] = 'video' }
    Write-Host "Capturing ($lang)..."
    $p = [System.Diagnostics.Process]::Start($psi)
    if (-not $p.WaitForExit($TimeoutSeconds * 1000)) {
        $p.Kill()
        throw "Capture ($lang) did not finish in $TimeoutSeconds s"
    }
    $log = Join-Path $out "$lang\capture.log"
    if (-not (Test-Path $log) -or (Get-Content $log | Select-Object -Last 1).Trim() -ne 'ok') { throw "Capture ($lang) failed: $(Get-Content $log -Raw -ErrorAction SilentlyContinue)" }
    Remove-Item $log
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
    $files = Get-ChildItem "$out\$lang" -Recurse -File
    Write-Host ("  {0} files, {1:0.0} MB" -f $files.Count, (($files | Measure-Object Length -Sum).Sum / 1MB))
}
