param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots',
    [int]$Rows = 6,
    [string]$Value = '77',
    [string]$NavClick = '',
    [string]$Prefix = 'ui'
)

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Ui50 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] public static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, IntPtr dwExtraInfo);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Ui50' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Ui50]::SetProcessDPIAware()

function Capture([IntPtr]$h, [string]$name) {
    $r = New-Object Ui50+RECT
    [void][Ui50]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Ui50]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $path = Join-Path $OutDir ($Prefix + '-' + $name + '.png')
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "shot $path"
}

function Find-Id($root, [string]$id) {
    $c = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $c)
}

function Click-At([IntPtr]$hwnd, [int]$x, [int]$y) {
    $r = New-Object Ui50+RECT
    [void][Ui50]::GetWindowRect($hwnd, [ref]$r)
    [void][Ui50]::SetCursorPos($r.Left + $x, $r.Top + $y)
    Start-Sleep -Milliseconds 120
    [Ui50]::mouse_event(0x0002, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 60
    [Ui50]::mouse_event(0x0004, 0, 0, 0, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 500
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
if ($proc.HasExited) { Write-Host "exited: $($proc.ExitCode)"; exit 1 }
$hwnd = $proc.MainWindowHandle
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
Write-Host "title: $($root.Current.Name)"

if ($NavClick -ne '') {
    $name = switch ($NavClick) { 'party' { '队伍' } 'items' { '物品' } 'switches' { '开关' } 'variables' { '变量' } }
    $cond = New-Object System.Windows.Automation.AndCondition(
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)),
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
    $nav = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
    if ($nav) {
        $nav.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 900
        Capture $hwnd ('nav-' + $NavClick)
    } else { Write-Host "nav '$name' not found" }
}

if ($Rows -gt 0) {
    $rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
    $rowElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
    Write-Host "rows: $($rowElems.Count)"
    $picked = 0
    for ($i = 0; $i -lt $rowElems.Count -and $picked -lt $Rows; $i++) {
        try {
            $rowElems.Item($i).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).AddToSelection()
            $picked++
        } catch { Write-Host "row $i : $($_.Exception.Message)" }
    }
    Write-Host "picked $picked"
    Start-Sleep -Milliseconds 400
    Capture $hwnd 'selected'

    $box = Find-Id $root 'BatchValue'
    $apply = Find-Id $root 'BatchApply'
    if ($box -and $apply) {
        $box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Value)
        Start-Sleep -Milliseconds 250
        Write-Host "apply: $($apply.Current.Name) enabled=$($apply.Current.IsEnabled)"
        Start-Sleep -Milliseconds 300
        Capture $hwnd 'typed'
        $apply.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        Start-Sleep -Milliseconds 700
        Capture $hwnd 'applied'
    } else {
        Write-Host "batch controls: box=$($box -ne $null) apply=$($apply -ne $null)"
    }
}

[void][Ui50]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 1500
$proc.Refresh()
Write-Host "closed=$($proc.HasExited)"




