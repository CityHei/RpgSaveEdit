param(
    [string]$ProcessName = 'RpgMakerSaveEdit',
    [string]$Shot = 'E:\VibeCoding\rpgse\shots\shot.png',
    [int]$DelayMs = 300,
    [int]$Index = 0
)

Add-Type -AssemblyName System.Drawing

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Cap33 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern int GetWindowTextW(IntPtr hWnd, System.Text.StringBuilder text, int count);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Cap33' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Cap33]::SetProcessDPIAware()

$procs = @(Get-Process -Name $ProcessName -ErrorAction SilentlyContinue | Where-Object { $_.MainWindowHandle -ne 0 })
if ($procs.Count -eq 0) { Write-Host "no window for $ProcessName"; exit 1 }
$proc = $procs[[Math]::Min($Index, $procs.Count - 1)]
$hwnd = $proc.MainWindowHandle
Start-Sleep -Milliseconds $DelayMs

$sb = New-Object System.Text.StringBuilder 512
[void][Cap33]::GetWindowTextW($hwnd, $sb, 512)
Write-Host ("pid={0} title='{1}' visible={2}" -f $proc.Id, $sb.ToString(), [Cap33]::IsWindowVisible($hwnd))

$rect = New-Object Cap33+RECT
[void][Cap33]::GetWindowRect($hwnd, [ref]$rect)
$w = $rect.Right - $rect.Left
$h = $rect.Bottom - $rect.Top
Write-Host "window ${w}x${h} at $($rect.Left),$($rect.Top)"

New-Item -ItemType Directory -Force -Path (Split-Path $Shot) | Out-Null
$bmp = New-Object System.Drawing.Bitmap($w, $h)
$gfx = [System.Drawing.Graphics]::FromImage($bmp)
$hdc = $gfx.GetHdc()
$ok = [Cap33]::PrintWindow($hwnd, $hdc, 2)
$gfx.ReleaseHdc($hdc)
$gfx.Dispose()
Write-Host "PrintWindow=$ok"
$bmp.Save($Shot, [System.Drawing.Imaging.ImageFormat]::Png)
$bmp.Dispose()
Write-Host "saved $Shot"

