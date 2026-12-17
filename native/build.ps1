# Builds the Lamek EQ DSP plugin (64-bit DLL loaded by Equalizer APO).
#
# Needs a MinGW-w64 style compiler: llvm-mingw (https://github.com/mstorsjo/llvm-mingw) or MSYS2's mingw-w64.
# It is looked for in $env:LAMEKEQ_CC, then on PATH. The output goes to native\prebuilt\LamekEQDsp.dll (kept in the repository, so the app
# builds without a C compiler) and the app build copies it next to LamekEQ.exe.
param([string]$Compiler = $env:LAMEKEQ_CC)

$ErrorActionPreference = 'Stop'
$here = Split-Path -Parent $MyInvocation.MyCommand.Path

if (-not $Compiler) {
    foreach ($name in 'x86_64-w64-mingw32-clang', 'x86_64-w64-mingw32-gcc', 'clang', 'gcc') {
        $cmd = Get-Command $name -ErrorAction SilentlyContinue
        if ($cmd) { $Compiler = $cmd.Source; break }
    }
}
if (-not $Compiler) { throw 'No C compiler found. Install llvm-mingw or set LAMEKEQ_CC to its x86_64-w64-mingw32-clang.exe.' }

$out = Join-Path $here 'prebuilt'
New-Item -ItemType Directory -Force $out | Out-Null
$dll = Join-Path $out 'LamekEQDsp.dll'
$src = Join-Path $here 'LamekEQDsp\lamekeq_dsp.c'

# Static runtime: the DLL only depends on Windows' own UCRT and kernel32, so it loads inside audiodg.exe as is.
& $Compiler -std=c11 -O2 -Wall -Wextra -shared -static -s -o $dll $src '-Wl,--no-insert-timestamp'
if ($LASTEXITCODE -ne 0) { throw "Compiler failed ($LASTEXITCODE)" }
Write-Host "Built $dll"
