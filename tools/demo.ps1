# Opens Lamek EQ as an isolated demo, for recording videos and taking screenshots by hand.
#
# Made-up audio outputs, demo profiles (real AutoEQ corrections, so it needs internet the first time) and a fake
# Equalizer APO folder: your real settings, devices and sound are never touched, and nothing you do in the demo is
# heard. It runs next to your normal Lamek EQ. The demo keeps its state between runs; -Reset starts it again.
#
#   powershell -ExecutionPolicy Bypass -File tools\demo.ps1                 # Spanish
#   powershell -ExecutionPolicy Bypass -File tools\demo.ps1 -Language en -Reset
param(
    [ValidateSet('es', 'en')][string]$Language = 'es',
    [switch]$Reset,
    [string]$Exe = ''
)

$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)

if (-not $Exe) {
    $build = Join-Path $env:TEMP 'lamekeq-demo-build'
    & dotnet build (Join-Path $repo 'src\LamekEQ.App') -c Release -o $build --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
    $Exe = Join-Path $build 'LamekEQ.exe'
}

$work = Join-Path $env:TEMP "lamekeq-demo-$Language"
if ($Reset) { Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force "$work\data", "$work\apo" | Out-Null
if (-not (Test-Path "$work\apo\config.txt")) {
    Set-Content "$work\apo\config.txt" @('# fake Equalizer APO config for the Lamek EQ demo', "Include: $work\apo\LamekEQ\lamekeq.txt") -Encoding ASCII
}

$psi = New-Object System.Diagnostics.ProcessStartInfo $Exe
$psi.UseShellExecute = $false
$psi.EnvironmentVariables['LAMEKEQ_DEMO'] = '1'
$psi.EnvironmentVariables['LAMEKEQ_DATA_DIR'] = "$work\data"
$psi.EnvironmentVariables['LAMEKEQ_APO_CONFIG'] = "$work\apo"
$psi.EnvironmentVariables['LAMEKEQ_CAPTURE_LANG'] = $Language
[System.Diagnostics.Process]::Start($psi) | Out-Null
Write-Host "Demo started ($Language). State kept in $work"
