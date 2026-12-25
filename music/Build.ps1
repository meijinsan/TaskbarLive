[CmdletBinding()]
param(
    [switch]$Dev,
    [switch]$Test,
    [switch]$DesktopTest,
    [switch]$Bundle
)

$ErrorActionPreference = 'Stop'
if ($Bundle -and $Dev) { throw 'The YouTube bundle requires the regular Windows build.' }
Push-Location -LiteralPath $PSScriptRoot -StackName TaskbarLiveBuild
try {
    $framework = if ([Environment]::Is64BitOperatingSystem) { 'Framework64' } else { 'Framework' }
    $cc = Join-Path $env:WINDIR "Microsoft.NET\$framework\v4.0.30319\csc.exe"
    $meta = Join-Path $env:WINDIR 'System32\WinMetadata'
    $null = New-Item -Path '..\build\music' -ItemType Directory -Force
    $common = @('/nologo', '/unsafe+', '/optimize+', '/warnaserror+', '/codepage:65001',
        '/reference:System.Drawing.dll', '/reference:System.Windows.Forms.dll', '/reference:System.Runtime.dll',
        "/reference:$meta\Windows.Foundation.winmd", "/reference:$meta\Windows.Media.winmd",
        '/win32manifest:src\app.manifest')
    $source = @('..\src\Overlay.cs', '..\src\PixelScaler.cs', 'src\*.cs')
    $suffix = if ($Dev) { '.Dev' } else { '' }
    $app = "TaskbarLive$suffix.exe"
    $art = "..\build\music\Art$suffix.exe"
    $tests = "..\build\music\Tests$suffix.exe"
    if ($Dev) { $common += '/define:DEV_BUILD' }
    & $cc @common /target:exe "/out:$art" /main:Visualizer.Art Art.cs
    if ($LASTEXITCODE -ne 0) { throw 'Icon build failed.' }
    & $art
    if ($LASTEXITCODE -ne 0) { throw 'Icon rendering failed.' }
    $common += "/win32icon:..\build\music\Live$suffix.ico"
    $hostSource = @('/reference:System.Runtime.Serialization.dll', 'browser\host\Host.cs')
    if (!$Dev) {
        & .\browser\Package-Firefox.ps1
        & $cc @common /target:exe /out:browser\host\TaskbarLive.YouTube.exe /main:Visualizer.YouTubeHost @hostSource src\YouTubeSignal.cs
        if ($LASTEXITCODE -ne 0) { throw 'YouTube helper build failed. Close any connected YouTube tabs before rebuilding.' }
    }
    & $cc @common /target:winexe "/out:$app" @source
    if ($LASTEXITCODE -ne 0) { throw "Build failed. Exit $app before rebuilding it." }
    Write-Output "Built $PSScriptRoot\$app"
    if ($Test -or $DesktopTest) {
        & $cc @common /target:exe "/out:$tests" /main:Visualizer.Tests @source @hostSource tests\*.cs
        if ($LASTEXITCODE -ne 0) { throw 'Test compilation failed.' }
        if ($DesktopTest) { & $tests --desktop }
        else { & $tests }
        if ($LASTEXITCODE -ne 0) { throw 'Taskbar Live tests failed.' }
        if (Get-Command node -ErrorAction SilentlyContinue) {
            & node --test browser/tests/player.test.js browser/tests/worker.test.js
            if ($LASTEXITCODE -ne 0) { throw 'Browser helper tests failed.' }
        } else { Write-Warning 'Node.js unavailable. Skipped browser helper JavaScript tests.' }
    }
    if ($Bundle) {
        & .\Package-YouTube.ps1
        if ($Test -or $DesktopTest) { & .\tests\BundleTests.ps1 }
    }
}
finally {
    Pop-Location -StackName TaskbarLiveBuild
}
