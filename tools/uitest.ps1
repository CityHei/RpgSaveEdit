param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\console\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mv\www\Save\file1.rpgsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots',
    [int]$RowCount = 5,
    [string]$Value = '99',
    [string]$Tab = 'Items',
    [switch]$CloseAtEnd
)

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Ui34 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, IntPtr dwExtraInfo);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
}
'@
if (-not ('Ui34' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Ui34]::SetProcessDPIAware()

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Ui34+RECT
    [void][Ui34]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Ui34]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "shot $path (${w}x${hh})"
}

function Find-ById($root, [string]$id) {
    $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
}

function Find-ByName($root, [string]$name) {
    $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
}

function Click-Element($el) {
    $pt = $el.GetClickablePoint()
    [void][Ui34]::SetCursorPos([int]$pt.X, [int]$pt.Y)
    Start-Sleep -Milliseconds 120
    [Ui34]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [Ui34]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 400
}

Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 400
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = '"' + $Save + '"'
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
Write-Host "pid=$($proc.Id)"
Start-Sleep -Seconds 3
$proc.Refresh()
$hwnd = $proc.MainWindowHandle
if ($hwnd -eq [IntPtr]::Zero) { Write-Host 'no window'; exit 1 }

$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
Write-Host "window name: $($root.Current.Name)"

# switch tab
$tabCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::TabItem)
$tabs = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $tabCond)
Write-Host "tab count: $($tabs.Count)"
$target = $null
for ($i = 0; $i -lt $tabs.Count; $i++) {
    $t = $tabs.Item($i)
    $isSel = $t.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
    Write-Host ("  tab[{0}] = '{1}' selected={2}" -f $i, $t.Current.Name, $isSel)
    if ($t.Current.Name -eq $Tab) { $target = $t }
}
if ($target) {
    try { $target.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select() } catch { Write-Host "select err: $($_.Exception.Message)" }
    Start-Sleep -Milliseconds 500
    $isSel = $target.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Current.IsSelected
    Write-Host "target selected now: $isSel"
    if (-not $isSel) { Write-Host 'falling back to click'; Click-Element $target }
}
Start-Sleep -Milliseconds 800
Capture $hwnd (Join-Path $OutDir 'step1-tab.png')

# rows
$rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
$rowElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
Write-Host "data rows: $($rowElems.Count)"
$picked = @()
for ($i = 0; $i -lt $rowElems.Count -and $picked.Count -lt $RowCount; $i++) {
    $r = $rowElems.Item($i)
    try {
        $sp = $r.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern)
        $sp.AddToSelection()
        $picked += $r.Current.Name
    } catch { Write-Host "row $i not selectable: $($_.Exception.Message)" }
}
Write-Host ("picked {0}: {1}" -f $picked.Count, ($picked -join ' | '))
Start-Sleep -Milliseconds 500
Capture $hwnd (Join-Path $OutDir 'step2-selected.png')

$box = Find-ById $root 'BatchValueBox'
$apply = Find-ById $root 'BatchApplyButton'
if (-not $box -or -not $apply) { Write-Host 'batch controls not found'; }
else {
    $box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Value)
    Write-Host "apply: '$($apply.Current.Name)' enabled=$($apply.Current.IsEnabled)"
    try { $apply.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() } catch { Write-Host "invoke err: $($_.Exception.Message)" }
}
Start-Sleep -Milliseconds 900
Capture $hwnd (Join-Path $OutDir 'step3-applied.png')
$status = Find-ById $root 'BatchStatus'
if ($status) { Write-Host "status: '$($status.Current.Name)'" }

if ($CloseAtEnd) {
    [void][Ui34]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 2500
    $proc.Refresh()
    Write-Host "exited=$($proc.HasExited)"
} else {
    Write-Host 'app left running'
}

