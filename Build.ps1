[CmdletBinding()]
param(
    [switch]$Test,
    [switch]$MediaTest,
    [switch]$UpdatePortable
)
Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$portable = Join-Path $root 'portable'
$dist = Join-Path $root 'dist'
$work = Join-Path $root ('build\' + [IO.Path]::GetRandomFileName())
$stage = Join-Path $work 'Codex-Intro-Shuffle'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$compiler = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $compiler)) { throw 'Install the Windows .NET Framework 4.x build tools first.' }
$refs = @('/nologo','/optimize+','/platform:anycpu','/codepage:65001','/utf8output',
    '/r:System.Web.Extensions.dll','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xaml.dll',
    "/r:$wpf\WindowsBase.dll","/r:$wpf\PresentationCore.dll","/r:$wpf\PresentationFramework.dll")
[void][IO.Directory]::CreateDirectory("$stage\media")
[void][IO.Directory]::CreateDirectory($dist)
$player = Join-Path $stage 'CodexIntroShuffle.exe'
& $compiler @refs '/target:winexe' "/out:$player" "/win32icon:$root\assets\app.ico" "$root\src\Launcher.cs" "$root\src\Options.cs" "$root\src\ShuffleDeck.cs" "$root\src\SkipControl.cs"
if ($LASTEXITCODE) { throw 'Launcher build failed' }

# Keep personal clips, logs and playback history out of the distribution.
$films = @('startup.mp4','xinyuehu.mp4','dania.mp4','anna.mp4')
foreach ($name in $films) {
    $film = Join-Path $portable "media\$name"
    if (!(Test-Path -LiteralPath $film -PathType Leaf)) { throw "Missing release clip: $name" }
    Copy-Item -LiteralPath $film -Destination "$stage\media\$name"
    if ((Get-FileHash -LiteralPath $film).Hash -ne (Get-FileHash -LiteralPath "$stage\media\$name").Hash) {
        throw "Clip copy failed: $name"
    }
}
Copy-Item -LiteralPath "$portable\launcher.json","$portable\QUICKSTART.txt","$root\LICENSE","$root\NOTICE.md" -Destination $stage
if ($Test -or $MediaTest) {
    $runner = Join-Path $work 'ShuffleTests.exe'
    Copy-Item -LiteralPath $player -Destination $work
    & $compiler @refs '/target:exe' "/out:$runner" "/r:$player" "$root\tests\ShuffleTests.cs"
    if ($LASTEXITCODE) { throw 'Test build failed' }
    $testArgs = @($stage, $work)
    if ($MediaTest) { $testArgs += '--media' }
    & $runner @testArgs
    if ($LASTEXITCODE) { throw 'Launcher tests failed' }
}
$version = (Get-Item -LiteralPath $player).VersionInfo.FileVersion
$version = ($version -split '\.')[0..2] -join '.'
$zipName = "Codex-Intro-Shuffle-v$version-windows.zip"
$zip = Join-Path $work $zipName
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage,$zip,[IO.Compression.CompressionLevel]::Optimal,$true)
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
Copy-Item -LiteralPath $zip -Destination (Join-Path $dist $zipName) -Force
[IO.File]::WriteAllText((Join-Path $dist "$zipName.sha256"),"$hash  $zipName"+[Environment]::NewLine,[Text.Encoding]::ASCII)
if ($UpdatePortable) {
    Copy-Item -LiteralPath $player -Destination "$portable\CodexIntroShuffle.exe" -Force
    $items = @('CodexIntroShuffle.exe','launcher.json') + @($films | ForEach-Object { "media/$_" })
    $checks = foreach ($item in $items) {
        (Get-FileHash -LiteralPath (Join-Path $portable $item) -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $item
    }
    [IO.File]::WriteAllLines((Join-Path $portable 'SHA256SUMS.txt'),[string[]]$checks,[Text.Encoding]::ASCII)
}
Write-Output "Built $zipName"
Write-Output "SHA256 $hash"
