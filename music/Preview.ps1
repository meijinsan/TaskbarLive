[CmdletBinding()]
param(
    [string]$FFmpeg = 'ffmpeg',
    [switch]$SkipBuild,
    [switch]$Guitar,
    [switch]$Instruments
)

$ErrorActionPreference = 'Stop'
if ($Guitar -and $Instruments) { throw 'Choose either -Guitar or -Instruments for this render.' }
$encoder = (Get-Command $FFmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
if (-not $SkipBuild) { & (Join-Path $PSScriptRoot 'Build.ps1') -Test }
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..\build\music') -StackName TaskbarLiveMovie
try {
    if ($Instruments -or $Guitar) {
        $source = if ($Instruments) { 'Instruments' } else { 'Guitar' }
        $mode = '--' + $source.ToLowerInvariant()
        $movie = "$source.mp4"
        $still = "$source.png"
    } else {
        $mode = '--movie'
        $source = 'show'
        $movie = 'TaskbarLive.mp4'
        $still = 'TaskbarLive-size.png'
    }
    & .\Tests.exe $mode
    if ($LASTEXITCODE -ne 0) { throw 'Music preview rendering failed.' }

    Add-Type -AssemblyName System.Drawing
    $native = [System.Drawing.Image]::FromFile((Join-Path $PWD $still))
    try { $size = '{0}x{1}' -f $native.Width, $native.Height }
    finally { $native.Dispose() }
    $raw = @('-v', 'error', '-y', '-f', 'rawvideo', '-pixel_format', 'bgra',
        '-video_size', $size, '-framerate', '30')
    $scale = 'scale=iw*2:ih*2:flags=neighbor'
    & $encoder @raw -i "$source.bgra" -i "$source.wav" -vf $scale -c:v libx264 -crf 16 -pix_fmt yuv420p `
        -c:a aac -b:a 160k -movflags +faststart $movie
    if ($LASTEXITCODE -ne 0) { throw 'Music preview encoding failed.' }
    if ($Instruments) {
        Write-Output "Rendered Instruments.mp4 and Instruments.png in $PWD"
    } elseif ($Guitar) {
        Write-Output "Rendered Guitar.mp4, Guitar.png and GuitarDetail.png in $PWD"
    } else {
        Write-Output "Rendered TaskbarLive.mp4, TaskbarLive.png, TaskbarLive-size.png and TaskbarLive-compact.png in $PWD"
    }
}
finally {
    Pop-Location -StackName TaskbarLiveMovie
}
