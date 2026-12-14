param(
    [string]$Exe,
    [string]$Save,
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots',
    [string]$Tab = 'Items',
    [string]$Name = 'cmp'
)
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
$sig = @'
using System;
using System.Runtime.InteropServices;
public class Shot37 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Shot37' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Shot37]::SetProcessDPIAware()

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Shot37+RECT
    [void][Shot37]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Shot37]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose(); Write-Host "shot $path"
}

Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = '"' + $Save + '"'
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
Start-Sleep -Seconds 3
$proc.Refresh()
$hwnd = $proc.MainWindowHandle
[void][Shot37]::SetWindowPos($hwnd, [IntPtr]::Zero, 40, 40, 760, 700, 0x0040)
Start-Sleep -Milliseconds 700
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
$tabCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::TabItem)
$tabElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $tabCond)
for ($i = 0; $i -lt $tabElems.Count; $i++) {
    $t = $tabElems.Item($i)
    if ($t.Current.Name -eq $Tab) { $t.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); break }
}
Start-Sleep -Milliseconds 900
Capture $hwnd (Join-Path $OutDir "$Name-$Tab.png")
[void][Shot37]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 1500
Write-Host "done exited=$($proc.HasExited)"

