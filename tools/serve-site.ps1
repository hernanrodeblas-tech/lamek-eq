# Serves the generated web site (_site) on this PC only, for a look before publishing:
#   dotnet run --project tools\SiteBuilder        (builds _site)
#   powershell -ExecutionPolicy Bypass -File tools\serve-site.ps1    then open http://localhost:8099/
param([int]$Port = 8099, [string]$Root = (Join-Path (Split-Path $PSScriptRoot -Parent) '_site'))
$ErrorActionPreference = 'Stop'
$types = @{ '.html' = 'text/html; charset=utf-8'; '.css' = 'text/css'; '.svg' = 'image/svg+xml'; '.png' = 'image/png'; '.gif' = 'image/gif';
            '.xml' = 'application/xml'; '.txt' = 'text/plain'; '.js' = 'text/javascript'; '.json' = 'application/json'; '.ico' = 'image/x-icon' }
$listener = New-Object System.Net.HttpListener
$listener.Prefixes.Add("http://localhost:$Port/")
$listener.Start()
Write-Host "Serving $Root at http://localhost:$Port/ (Ctrl+C to stop)"
try {
    while ($listener.IsListening) {
        $ctx = $listener.GetContext()
        try {
            $path = [Uri]::UnescapeDataString($ctx.Request.Url.AbsolutePath).TrimStart('/')
            $file = Join-Path $Root $path
            if (Test-Path $file -PathType Container) { $file = Join-Path $file 'index.html' }
            $full = [IO.Path]::GetFullPath($file)
            if (-not $full.StartsWith([IO.Path]::GetFullPath($Root)) -or -not (Test-Path $full -PathType Leaf)) { $ctx.Response.StatusCode = 404; $full = Join-Path $Root '404.html' }
            $bytes = [IO.File]::ReadAllBytes($full)
            $ctx.Response.ContentType = $types[[IO.Path]::GetExtension($full)]
            if ($ctx.Request.HttpMethod -ne 'HEAD') { $ctx.Response.OutputStream.Write($bytes, 0, $bytes.Length) }
        } catch { } finally { try { $ctx.Response.Close() } catch { } }
    }
} finally { $listener.Stop() }
