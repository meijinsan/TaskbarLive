[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Use the same tested EXE for both downloads. Include only runtime files,
# with the manifests beside their native host and the XPI already built.
$files = @(
    'TaskbarLive.exe'
    'browser/host/TaskbarLive.YouTube.exe'
    'browser/host/local.taskbarlive.youtube.json'
    'browser/host/local.taskbarlive.youtube.firefox.json'
    'browser/extension/manifest.json'
    'browser/extension/bridge.js'
    'browser/extension/player.js'
    'browser/extension/worker.js'
    'browser/TaskbarLive-Firefox.xpi'
)
$dist = New-Item -Path (Join-Path $PSScriptRoot '..\dist') -ItemType Directory -Force
$bundle = Join-Path $dist.FullName 'TaskbarLive-With-YouTube.zip'
$stream = [System.IO.MemoryStream]::new()
try {
    $zip = [System.IO.Compression.ZipArchive]::new($stream, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        foreach ($entry in $files) {
            $path = Join-Path $PSScriptRoot $entry
            $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $path, $entry)
        }
    }
    finally { $zip.Dispose() }
    [System.IO.File]::WriteAllBytes($bundle, $stream.ToArray())
}
finally { $stream.Dispose() }
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'TaskbarLive.exe') -Destination $dist.FullName
Write-Output "Packaged TaskbarLive.exe and TaskbarLive-With-YouTube.zip in $($dist.FullName)"
