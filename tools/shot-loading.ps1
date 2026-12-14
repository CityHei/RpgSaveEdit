param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\vxbig\file1.rvdata2',
    [string]$Shot = 'E:\VibeCoding\rpgse\shots\state-loading.png'
)
Add-Type -AssemblyName System.Drawing
$sig = @'
using System;
using System.Runtime.InteropServices;
public class Sh70 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Sh70' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Sh70]::SetProcessDPIAware()

Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = '"' + $Save + '"'
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)

$sw = [System.Diagnostics.Stopwatch]::StartNew()
$hwnd = [IntPtr]::Zero
while ($sw.ElapsedMilliseconds -lt 15000) {
    $proc.Refresh()
    if ($proc.HasExited) { break }
    if ($proc.MainWindowHandle -ne [IntPtr]::Zero) { $hwnd = $proc.MainWindowHandle; break }
    Start-Sleep -Milliseconds 5
}
if ($hwnd -eq [IntPtr]::Zero) { Write-Host 'no window'; exit 1 }
Write-Host "window at $($sw.ElapsedMilliseconds) ms"

function Grab([string]$path) {
    $r = New-Object Sh70+RECT
    [void][Sh70]::GetWindowRect($hwnd, [ref]$r)
    $w = $r.Right - $r.Left; $h = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $h)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Sh70]::PrintWindow($hwnd, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "shot $path at $($sw.ElapsedMilliseconds) ms"
}

Grab $Shot
Start-Sleep -Milliseconds 150
Grab ($Shot -replace '\.png$', '-later.png')
[void][Sh70]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 800
if (-not $proc.HasExited) { $proc.Kill() }

