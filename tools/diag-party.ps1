param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$Nav = 'party'
)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$sig = @'
using System;
using System.Runtime.InteropServices;
public class Diag9 {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
'@
if (-not ('Diag9' -as [type])) { Add-Type -TypeDefinition $sig }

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

$name = switch ($Nav) { 'party' { '队伍' } 'items' { '物品' } }
$cond = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)),
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
$tab = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
if ($tab) { $tab.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 1200 }

$rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
$rows = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
Write-Host "rows: $($rows.Count)"
for ($i = 0; $i -lt [Math]::Min(4, $rows.Count); $i++) {
    $row = $rows.Item($i)
    $texts = $row.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)))
    $parts = @()
    for ($j = 0; $j -lt $texts.Count; $j++) {
        $t = $texts.Item($j)
        $r = $t.Current.BoundingRectangle
        $parts += ("[{0}] '{1}' @{2},{3} {4}x{5}" -f $j, $t.Current.Name, [int]$r.X, [int]$r.Y, [int]$r.Width, [int]$r.Height)
    }
    $rr = $row.Current.BoundingRectangle
    Write-Host ("row {0} @{1},{2} {3}x{4}" -f $i, [int]$rr.X, [int]$rr.Y, [int]$rr.Width, [int]$rr.Height)
    $parts | ForEach-Object { Write-Host "   $_" }
}
[void][Diag9]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 1000
if (-not $proc.HasExited) { $proc.Kill() }
