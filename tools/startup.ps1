param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mv\www\Save\file1.rpgsave',
    [int]$Runs = 3
)

$sig = @'
using System;
using System.Runtime.InteropServices;
public class St36 {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
'@
if (-not ('St36' -as [type])) { Add-Type -TypeDefinition $sig }

$results = @()
for ($i = 0; $i -lt $Runs; $i++) {
    Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 400
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Exe
    $psi.Arguments = '"' + $Save + '"'
    $psi.UseShellExecute = $false
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    $p = [System.Diagnostics.Process]::Start($psi)
    $hwnd = [IntPtr]::Zero
    while ($sw.ElapsedMilliseconds -lt 20000) {
        $p.Refresh()
        if ($p.HasExited) { break }
        if ($p.MainWindowHandle -ne [IntPtr]::Zero) { $hwnd = $p.MainWindowHandle; break }
        Start-Sleep -Milliseconds 10
    }
    $t = $sw.ElapsedMilliseconds
    # wait a moment for first paint of content
    Start-Sleep -Milliseconds 600
    [void][St36]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 800
    if (-not $p.HasExited) { $p.Kill() }
    $results += $t
    Write-Host ("run {0}: window handle after {1} ms" -f $i, $t)
}
$sorted = $results | Sort-Object
Write-Host ("min={0} ms  median={1} ms  max={2} ms" -f $sorted[0], $sorted[[int]($sorted.Count/2)], $sorted[-1])

