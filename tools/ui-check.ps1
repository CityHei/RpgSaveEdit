# Compiles src/app together with tools/dec/UiCheck.cs and runs the assertions that do not
# need a window: colour hex literals, label mapping, and the menu styles building + laying out.
# Exit code 0 = all assertions passed.
param(
    [string]$Out = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$app = Join-Path $root 'src\app'
$tools = $PSScriptRoot
$csc = Join-Path $tools 'roslyn\tasks\net472\csc.exe'
$refdir = Join-Path $tools 'refasm48\build\.NETFramework\v4.8'
# Next to the other small tools; the system temp folder is often unwritable for unsigned
# binaries in restricted environments, which is what build.ps1 works around with $env:TEMP.
if (-not $Out) { $Out = Join-Path $tools 'dec\uicheck.exe' }

$refNames = @(
    'mscorlib.dll', 'System.dll', 'System.Core.dll', 'System.Xml.dll', 'System.Xml.Linq.dll',
    'System.Xaml.dll', 'WindowsBase.dll', 'PresentationCore.dll', 'PresentationFramework.dll',
    'System.Web.Extensions.dll', 'System.Configuration.dll', 'System.Drawing.dll',
    'System.Runtime.Serialization.dll', 'System.Data.dll', 'System.Numerics.dll'
)

$sources = @(Get-ChildItem $app -Recurse -Filter '*.cs' | ForEach-Object { $_.FullName })
$sources += (Join-Path $tools 'dec\UiCheck.cs')

# Array literals bind ',' more loosely than '+', so build the switch list with Add().
$cargs = New-Object System.Collections.Generic.List[string]
foreach ($flag in @('/nologo', '/target:exe', '/platform:anycpu', '/langversion:latest', '/optimize+',
    '/nostdlib+', '/utf8output', '/warn:4', '/define:RELEASE', '/main:UiCheck')) { $cargs.Add($flag) }
$outFlag = '/out:' + $Out
$cargs.Add($outFlag)
foreach ($r in $refNames) { $flag = '/reference:' + (Join-Path $refdir $r); $cargs.Add($flag) }
foreach ($s in $sources) { $cargs.Add($s) }

& $csc $cargs.ToArray()
if ($LASTEXITCODE -ne 0) { Write-Host ('UI CHECK COMPILE FAILED ' + $LASTEXITCODE); exit 1 }
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
& $Out
Write-Host ('uicheck exit=' + $LASTEXITCODE)
exit $LASTEXITCODE
