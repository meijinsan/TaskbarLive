[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$music = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $music '..\dist'
$browser = Join-Path $music 'browser'
$exe = (Get-FileHash -LiteralPath (Join-Path $music 'TaskbarLive.exe')).Hash
if ((Get-FileHash -LiteralPath (Join-Path $dist 'TaskbarLive.exe')).Hash -ne $exe) {
    throw 'The standalone download differs from the regular build.'
}

# Resolve the runtime paths that the browsers will actually use.
$expected = @('TaskbarLive.exe', 'browser/TaskbarLive-Firefox.xpi', 'browser/extension/manifest.json')
foreach ($manifest in 'local.taskbarlive.youtube.json', 'local.taskbarlive.youtube.firefox.json') {
    $native = Get-Content -LiteralPath (Join-Path $browser "host\$manifest") -Raw | ConvertFrom-Json
    $expected += "browser/host/$manifest", "browser/host/$($native.path)"
}
$extension = Get-Content -LiteralPath (Join-Path $browser 'extension\manifest.json') -Raw | ConvertFrom-Json
$expected += "browser/extension/$($extension.background.service_worker)"
foreach ($script in $extension.content_scripts.js) { $expected += "browser/extension/$script" }
$expected = @($expected | Sort-Object -Unique)

$zip = [System.IO.Compression.ZipFile]::OpenRead((Join-Path $dist 'TaskbarLive-With-YouTube.zip'))
try {
    if ($zip.Entries.Count -ne $expected.Count) { throw 'Unexpected bundle file count.' }
    foreach ($path in $expected) {
        $entry = $zip.GetEntry($path)
        if (!$entry -or !$entry.Length) { throw "Missing or empty bundle file $path" }
        $stream = $entry.Open()
        try { $hash = (Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
        finally { $stream.Dispose() }
        if ($hash -ne (Get-FileHash -LiteralPath (Join-Path $music $path)).Hash) {
            throw "Bundle file differs from build output $path"
        }
    }
}
finally { $zip.Dispose() }
Write-Output "PASS  Standalone EXE and all $($expected.Count) YouTube bundle files match the build"
