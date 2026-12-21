[CmdletBinding()]
param(
    [string] $FFmpeg = 'ffmpeg',
    [switch] $Minute,
    [switch] $Pixel,
    [switch] $Proof
)

# The trailer uses a synthetic group and transport. No capture of the desktop
# or connection to an actual media player is needed.
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot) -StackName LivePromo
try {
    $framework = if ([Environment]::Is64BitOperatingSystem) { 'Framework64' } else { 'Framework' }
    $cc = Join-Path $env:WINDIR "Microsoft.NET\$framework\v4.0.30319\csc.exe"
    $meta = Join-Path $env:WINDIR 'System32\WinMetadata'
    $folder = if ($Pixel) { 'build\music\emily-pixel' } elseif ($Minute) { 'build\music\trailer60' } else { 'build\music\trailer' }
    $edition = if ($Pixel) { 'pixel' } elseif ($Minute) { '60' } else { '30' }
    $null = New-Item -Path $folder -ItemType Directory -Force
    $flags = @('/nologo', '/unsafe+', '/optimize+', '/warnaserror+', '/codepage:65001',
        '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll', '/reference:System.Runtime.dll',
        "/reference:$meta\Windows.Foundation.winmd", "/reference:$meta\Windows.Media.winmd")
    & $cc @flags /target:exe /main:Visualizer.LiveTrailer "/out:$folder\LiveTrailer.exe" src\Overlay.cs src\PixelScaler.cs music\src\*.cs music\trailer\*.cs
    if ($LASTEXITCODE) { throw 'Trailer compilation failed.' }
    $file = "$folder\TaskbarLive-Trailer"
    if ($Pixel) {
        $file = "$folder\TaskbarLive-1.0-Emily-Pixel"
        & python -B music\trailer\soundtrack\emily_pixel.py "$file.wav"
        if ($LASTEXITCODE) { throw 'Chiptune synthesis failed.' }
    } elseif ($Minute) { $file += '-60s' }
    if ($Proof) {
        & ".\$folder\LiveTrailer.exe" --proof $edition
        if ($LASTEXITCODE) { throw 'Proof render failed.' }
        Write-Output "Storyboard in $folder\Proof.png"
        return
    }
    $encoder = (Get-Command $FFmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    & ".\$folder\LiveTrailer.exe" $encoder $edition
    if ($LASTEXITCODE) { throw 'Trailer render failed.' }
    & $encoder -hide_banner -v error -y -i "$file.mp4" -vf 'fps=30,scale=1280:720:flags=lanczos' -c:v libx264 -threads 6 -preset medium -crf 23 -pix_fmt yuv420p -c:a copy -movflags +faststart "$file-720p.mp4"
    if ($LASTEXITCODE) { throw '720p copy failed.' }
    $null = New-Item -Path 'dist' -ItemType Directory -Force
    foreach ($size in @('', '-720p')) {
        $output = "$file$size.mp4"
        $result = & $encoder -hide_banner -v error -xerror -progress pipe:1 -i $output -f null -
        $count = $(if ($Pixel -or $Minute) { 60 } else { 30 }) * $(if ($size) { 30 } else { 60 })
        if ($LASTEXITCODE -or $result -notcontains "frame=$count") { throw "Incomplete video in $output" }
        Copy-Item -LiteralPath $output -Destination dist -Force
        Write-Output "Verified $count frames in $output"
    }
    Copy-Item -LiteralPath "$file-Cover.png" -Destination dist -Force
    if ($Pixel) { Copy-Item -LiteralPath "$folder\Emily-Pixel.wav" -Destination 'dist\Emily-Taskbar-Live-Pixel.wav' -Force }
} finally {
    Pop-Location -StackName LivePromo
}
