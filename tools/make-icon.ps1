# Writes src/LamekEQ.App/Assets/LamekEQ.ico from the glyph defined in src/LamekEQ.App/Services/Glyph.cs (the same
# definition the tray icon is drawn from): white mark on a black rounded tile, at every size Windows asks for.
#   powershell -ExecutionPolicy Bypass -File tools\make-icon.ps1
$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
$out = Join-Path $repo 'src\LamekEQ.App\Assets\LamekEQ.ico'
$build = Join-Path $env:TEMP 'lamekeq-icon-build'
& dotnet build (Join-Path $repo 'src\LamekEQ.App') -c Release -o $build --nologo -v q | Out-Host
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$p = Start-Process -FilePath (Join-Path $build 'LamekEQ.exe') -ArgumentList '--write-icon', "`"$out`"" -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "Icon writer failed ($($p.ExitCode))" }
Write-Host "Wrote $out ($((Get-Item $out).Length) bytes)"
