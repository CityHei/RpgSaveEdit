param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$Nav = 'party'
)
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
$sig = @'
using System;
using System.Runtime.InteropServices;
public class Diag1 {
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
'@
if (-not ('Diag1' -as [type])) { Add-Type -TypeDefinition $sig }

Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 300
$psi = New-Object System.Diagnostics.ProcessStartInfo
$psi.FileName = $Exe
$psi.Arguments = '"' + $Save + '"'
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)
Start-Sleep -Milliseconds 2500
$proc.Refresh()
$hwnd = $proc.MainWindowHandle
$root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)

$name = switch ($Nav) { 'party' { '队伍' } 'items' { '物品' } 'switches' { '开关' } 'variables' { '变量' } }
$cond = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)),
    (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Button)))
$nav = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $cond)
if ($nav) { $nav.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke(); Start-Sleep -Milliseconds 2000 }

$gridCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::AutomationIdProperty, 'ValueGrid')
$grid = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $gridCond)
if ($grid) {
    $r = $grid.Current.BoundingRectangle
    Write-Host ("grid: {0} x {1} at {2},{3}" -f $r.Width, $r.Height, $r.X, $r.Y)
} else { Write-Host 'grid not found' }

$rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
$rows = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
Write-Host "rows: $($rows.Count)"
for ($i = 0; $i -lt [Math]::Min(3, $rows.Count); $i++) {
    $row = $rows.Item($i)
    $texts = $row.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::Text)))
    $names = @()
    for ($j = 0; $j -lt $texts.Count; $j++) { $names += $texts.Item($j).Current.Name }
    Write-Host ("row {0}: '{1}' bounds={2}x{3} texts=[{4}]" -f $i, $row.Current.Name, $row.Current.BoundingRectangle.Width, $row.Current.BoundingRectangle.Height, ($names -join ' | '))
}
[void][Diag1]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 1200
Write-Host "closed=$($proc.HasExited)"


