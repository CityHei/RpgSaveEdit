param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\console\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots',
    [int]$RowCount = 8,
    [string]$Value = '99',
    [string]$Tab = 'Items',
    [int]$Width = 760,
    [int]$Height = 700
)

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Shot36 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Shot36' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Shot36]::SetProcessDPIAware()

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Shot36+RECT
    [void][Shot36]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Shot36]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "shot $path (${w}x${hh})"
}

function Find-ById($root, [string]$id) {
    $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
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
if ($hwnd -eq [IntPtr]::Zero) { Write-Host 'no window'; exit 1 }
Write-Host "pid=$($proc.Id)"

[void][Shot36]::SetWindowPos($hwnd, [IntPtr]::Zero, 40, 40, $Width, $Height, 0x0040)
Start-Sleep -Milliseconds 700

$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
if ($Tab) {
    $tabCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::TabItem)
    $tabElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $tabCond)
    for ($i = 0; $i -lt $tabElems.Count; $i++) {
        $t = $tabElems.Item($i)
        if ($t.Current.Name -eq $Tab) { $t.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); break }
    }
    Start-Sleep -Milliseconds 800
}

$rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
$rowElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
$picked = 0
for ($i = 0; $i -lt $rowElems.Count -and $picked -lt $RowCount; $i++) {
    try { $rowElems.Item($i).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).AddToSelection(); $picked++ } catch {}
}
Write-Host "picked=$picked"
Start-Sleep -Milliseconds 500
Capture $hwnd (Join-Path $OutDir 'final-1-selection.png')

$box = Find-ById $root 'BatchValueBox'
$apply = Find-ById $root 'BatchApplyButton'
$box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Value)
Start-Sleep -Milliseconds 300
$apply.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
Start-Sleep -Milliseconds 900
$status = Find-ById $root 'BatchStatus'
Write-Host "status='$($status.Current.Name)'"
Capture $hwnd (Join-Path $OutDir 'final-2-applied.png')

[void][Shot36]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 2000
$proc.Refresh()
Write-Host "exited=$($proc.HasExited)"

