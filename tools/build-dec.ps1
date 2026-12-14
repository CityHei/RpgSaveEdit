param([string]$OutName = 'dec.exe', [string[]]$Source)
$t = 'E:\VibeCoding\rpgse\tools'
$csc = "$t\roslyn\tasks\net472\csc.exe"
$refdir = "$t\refasm48\build\.NETFramework\v4.8"
$refs = @(
  "$refdir\mscorlib.dll",
  "$refdir\System.dll",
  "$refdir\System.Core.dll",
  "$refdir\System.Xml.dll",
  "$refdir\System.Xml.Linq.dll",
  "$refdir\System.Configuration.dll",
  "$refdir\System.Web.Extensions.dll",
  "$refdir\System.Net.Http.dll",
  "$refdir\System.Drawing.dll",
  "$refdir\System.Windows.Forms.dll",
  "$refdir\WindowsBase.dll",
  "$refdir\PresentationCore.dll",
  "$refdir\PresentationFramework.dll",
  "$refdir\System.Xaml.dll",
  "$refdir\System.Data.dll",
  "$refdir\System.Runtime.Serialization.dll",
  "$refdir\System.Numerics.dll",
  "$refdir\System.ServiceModel.dll",
  "$refdir\Facades\netstandard.dll",
  "$t\decompiler\lib\netstandard2.0\ICSharpCode.Decompiler.dll",
  "$t\srm\lib\net461\System.Reflection.Metadata.dll",
  "$t\sci\lib\net461\System.Collections.Immutable.dll"
)
$cargs = @('/nologo', '/langversion:latest', '/target:exe', '/nostdlib+', '/optimize+', "/out:$t\dec\$OutName", '/utf8output')
foreach ($r in $refs) { $cargs += "/reference:$r" }
foreach ($s in $Source) { $cargs += $s }
if (-not $Source) { $cargs += "$t\dec\Program.cs" }
& $csc @cargs
"exit=$LASTEXITCODE"

