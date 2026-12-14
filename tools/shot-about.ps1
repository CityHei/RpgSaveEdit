param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots'
)
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
$sig = @'
using System;
using System.Runtime.InteropServices;
public class Sh80 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Sh80' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Sh80]::SetProcessDPIAware()

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Sh80+RECT
    [void][Sh80]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Sh80]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose(); Write-Host "shot $path"
}

Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = '"' + $Save + '"'
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
Start-Sleep -Milliseconds 2600
$proc.Refresh()
$hwnd = $proc.MainWindowHandle
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)

$moreCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'MoreMenu')
$more = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $moreCond)
if ($more) {
    $more.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 600
    $itemCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, '快捷键与关于')
    $item = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $itemCond)
    if (-not $item) {
        $desktop = [System.Windows.Automation.AutomationElement]::RootElement
        $item = $desktop.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $itemCond)
    }
    if ($item) {
        $item.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 800
        Capture $hwnd (Join-Path $OutDir 'about.png')
    } else { Write-Host 'about menu item not found' }
} else { Write-Host 'menu button not found' }

[void][Sh80]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 1000
if (-not $proc.HasExited) { $proc.Kill() }


