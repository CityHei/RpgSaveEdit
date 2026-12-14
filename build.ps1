param(
    [string]$Configuration = 'Release',
    [switch]$DebugInfo,
    [switch]$Console
)

$ErrorActionPreference = 'Stop'
Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
$root = $PSScriptRoot
$app = Join-Path $root 'src\app'
$tools = Join-Path $root 'tools'
$csc = Join-Path $tools 'roslyn\tasks\net472\csc.exe'
$refdir = Join-Path $tools 'refasm48\build\.NETFramework\v4.8'
$outDir = Join-Path $root 'dist\bin'
if ($Console) { $outDir = Join-Path $outDir 'console' }
New-Item -ItemType Directory -Force -Path $outDir | Out-Null

$refNames = @(
    'mscorlib.dll',
    'System.dll',
    'System.Core.dll',
    'System.Xml.dll',
    'System.Xml.Linq.dll',
    'System.Xaml.dll',
    'WindowsBase.dll',
    'PresentationCore.dll',
    'PresentationFramework.dll',
    'System.Web.Extensions.dll',
    'System.Configuration.dll',
    'System.Drawing.dll',
    'System.Runtime.Serialization.dll',
    'System.Data.dll',
    'System.Numerics.dll'
)

$resources = @(
    @{ Path = (Join-Path $app 'Resources\app.baml'); Name = 'app.baml' },
    @{ Path = (Join-Path $app 'Resources\errorlog.baml'); Name = 'errorlog.baml' },
    @{ Path = (Join-Path $app 'Assets\app-256.png'); Name = 'app-256.png' },
    @{ Path = (Join-Path $app 'Assets\moods\greet-128.png'); Name = 'mood-greet.png' },
    @{ Path = (Join-Path $app 'Assets\moods\cheer-128.png'); Name = 'mood-cheer.png' },
    @{ Path = (Join-Path $app 'Assets\moods\oops-128.png'); Name = 'mood-oops.png' },
    @{ Path = (Join-Path $app 'Assets\moods\stretch-128.png'); Name = 'mood-stretch.png' },
    @{ Path = (Join-Path $app 'Assets\moods\tongue-128.png'); Name = 'mood-tongue.png' }
)

# WPF loads its markup from a single ResourceManager stream named
# <Assembly>.g.resources; pack the BAML files into it like PresentationBuildTasks does.
$mkres = Join-Path $tools 'dec\mkres.exe'
$gres = Join-Path $app 'Resources\RpgMakerSaveEdit.g.resources'
$mkresArgs = @($gres)
foreach ($res in $resources) { $mkresArgs += ($res.Name + '=' + $res.Path) }
& $mkres $mkresArgs
if ($LASTEXITCODE -ne 0) { Write-Host 'BUILD FAILED (resource packing)' -ForegroundColor Red; exit 1 }
$gresResource = @{ Path = $gres; Name = 'RpgMakerSaveEdit.g.resources' }

$sources = @(Get-ChildItem $app -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })

$exeName = 'RpgMakerSaveEdit.exe'
$exePath = Join-Path $outDir $exeName
# Compile into a temp file first: antivirus and indexers briefly lock new
# executables, and a failed write would leave the output deleted.
$tempDir = Join-Path $env:TEMP 'rpgse-build'
New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
$tempExe = Join-Path $tempDir $exeName
$cargs = New-Object System.Collections.Generic.List[string]
$cargs.Add('/nologo')
$cargs.Add('/target:' + $(if ($Console) { 'exe' } else { 'winexe' }))
$cargs.Add('/platform:anycpu')
$cargs.Add('/langversion:latest')
$cargs.Add('/optimize+')
$cargs.Add('/nostdlib+')
$cargs.Add('/utf8output')
$cargs.Add('/warn:4')
$cargs.Add('/out:' + $tempExe)
$cargs.Add('/win32icon:' + (Join-Path $app 'Assets\app.ico'))
if ($DebugInfo) { $cargs.Add('/debug:portable') } else { $cargs.Add('/debug-') }
if ($Configuration -eq 'Release') { $cargs.Add('/define:RELEASE') } else { $cargs.Add('/define:DEBUG') }
foreach ($r in $refNames) { $cargs.Add('/reference:' + (Join-Path $refdir $r)) }
$cargs.Add('/resource:' + $gresResource.Path + ',' + $gresResource.Name)
foreach ($s in $sources) { $cargs.Add($s) }

& $csc $cargs.ToArray() 2>&1 | ForEach-Object { $_ }
if ($LASTEXITCODE -ne 0) {
    Write-Host "BUILD FAILED ($LASTEXITCODE)" -ForegroundColor Red
    exit $LASTEXITCODE
}
$copied = $false
for ($attempt = 0; $attempt -lt 20 -and -not $copied; $attempt++) {
    try {
        Copy-Item $tempExe $exePath -Force -ErrorAction Stop
        $copied = $true
    } catch {
        Start-Sleep -Milliseconds 250
    }
}
if (-not $copied) {
    # A scanner can hold a read handle on an existing exe; renaming still works,
    # so move it aside and copy again.
    $bak = $exePath + '.old'
    Remove-Item $bak -Force -ErrorAction SilentlyContinue
    try { Rename-Item -Path $exePath -NewName (Split-Path $bak -Leaf) -ErrorAction Stop; Write-Host "renamed locked exe aside" -ForegroundColor Yellow } catch { }
    try { Copy-Item $tempExe $exePath -Force -ErrorAction Stop; $copied = $true } catch { }
}
if (-not $copied) { Write-Host "COPY FAILED -> $exePath" -ForegroundColor Red; exit 1 }
Write-Host ("BUILD OK -> {0} ({1:N0} bytes)" -f $exePath, (Get-Item $exePath).Length) -ForegroundColor Green









