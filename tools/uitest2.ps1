param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\console\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mv\www\Save\file1.rpgsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots',
    [string]$Tab = 'Items',
    [string]$Value = '77',
    [string]$Filter = '',
    [switch]$SelectAll,
    [switch]$Shot
)

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Ui35 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Ui35' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Ui35]::SetProcessDPIAware()

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Ui35+RECT
    [void][Ui35]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Ui35]::PrintWindow($h, $hdc, 2)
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
Write-Host "pid=$($proc.Id) hwnd=$hwnd"
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)

if ($Tab) {
    $tabCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::TabItem)
    $tabElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $tabCond)
    for ($i = 0; $i -lt $tabElems.Count; $i++) {
        $t = $tabElems.Item($i)
        if ($t.Current.Name -eq $Tab) {
            $t.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
            break
        }
    }
    Start-Sleep -Milliseconds 900
    Write-Host "tab=$Tab"
}

if ($Filter -ne '') {
    # the filter box is the first Edit control in the tab content
    $editCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Edit)
    $edits = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $editCond)
    Write-Host "edit controls: $($edits.Count)"
    $filterBox = $edits.Item(0)
    $filterBox.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Filter)
    Start-Sleep -Milliseconds 900
    Write-Host "filter=$Filter"
}

if ($SelectAll) {
    $selectAllBtn = Find-ById $root 'BatchSelectAllButton'
    $selectAllBtn.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Milliseconds 700
    $applyBtn = Find-ById $root 'BatchApplyButton'
    Write-Host "after select all -> $($applyBtn.Current.Name)"
}

Start-Sleep -Milliseconds 300
if ($Shot) { Capture $hwnd (Join-Path $OutDir ("state-" + [DateTime]::Now.ToString('HHmmss') + '.png')) }

$box = Find-ById $root 'BatchValueBox'
$box.GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue($Value)
Start-Sleep -Milliseconds 300
$apply = Find-ById $root 'BatchApplyButton'
Write-Host "apply enabled=$($apply.Current.IsEnabled) name=$($apply.Current.Name)"
$apply.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
Start-Sleep -Milliseconds 800
$status = Find-ById $root 'BatchStatus'
Write-Host "status='$($status.Current.Name)'"

[void][Ui35]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 2500
$proc.Refresh()
Write-Host "exited=$($proc.HasExited)"

