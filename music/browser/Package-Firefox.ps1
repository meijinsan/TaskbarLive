[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Only the manifest differs. Package the same three scripts that run on
# Chrome and Edge, with no native executable, tests or other browser files.
$package = Join-Path $PSScriptRoot 'TaskbarLive-Firefox.xpi'
$files = [ordered]@{
    'manifest.json' = 'firefox\manifest.json'
    'bridge.js'     = 'extension\bridge.js'
    'player.js'     = 'extension\player.js'
    'worker.js'     = 'extension\worker.js'
}
foreach ($file in $files.Values) {
    if (-not (Test-Path -LiteralPath (Join-Path $PSScriptRoot $file) -PathType Leaf)) {
        throw "Missing Firefox package file $file"
    }
}
$stream = [System.IO.MemoryStream]::new()
try {
    $zip = [System.IO.Compression.ZipArchive]::new($stream, [System.IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        foreach ($entry in $files.GetEnumerator()) {
            $path = Join-Path $PSScriptRoot $entry.Value
            $null = [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $path, $entry.Key)
        }
    }
    finally { $zip.Dispose() }
    # Firefox can keep a loaded XPI mapped. A visualizer-only rebuild
    # should leave that file and the user's browser session alone.
    $bytes = $stream.ToArray()
    if ((Test-Path -LiteralPath $package -PathType Leaf) -and
        [System.Collections.StructuralComparisons]::StructuralEqualityComparer.Equals(
            [System.IO.File]::ReadAllBytes($package), $bytes)) {
        Write-Output "Unchanged $package"
        return
    }
    [System.IO.File]::WriteAllBytes($package, $bytes)
}
finally { $stream.Dispose() }
Write-Output "Built $package"
