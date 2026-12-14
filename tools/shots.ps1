param(
    [string]$Save = 'E:\VibeCoding\rpgse\test\mz\save\file1.rmmzsave',
    [string]$OutDir = 'E:\VibeCoding\rpgse\shots\variants',
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe'
)

Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Sh60 {
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hWnd, IntPtr hdcBlt, uint nFlags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Sh60' -as [type])) { Add-Type -TypeDefinition $sig }
[void][Sh60]::SetProcessDPIAware()
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

function Capture([IntPtr]$h, [string]$path) {
    $r = New-Object Sh60+RECT
    [void][Sh60]::GetWindowRect($h, [ref]$r)
    $w = $r.Right - $r.Left; $hh = $r.Bottom - $r.Top
    $bmp = New-Object System.Drawing.Bitmap($w, $hh)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $hdc = $g.GetHdc()
    [void][Sh60]::PrintWindow($h, $hdc, 2)
    $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    Write-Host "shot $path (${w}x${hh})"
}

function Run-Variant([string]$name, [hashtable]$envs, [int]$rows) {
    Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
    Start-Sleep -Milliseconds 350
    $psi = New-Object System.Diagnostics.ProcessStartInfo
    $psi.FileName = $Exe
    $psi.Arguments = '"' + $Save + '"'
    $psi.UseShellExecute = $false
    foreach ($k in $envs.Keys) { $psi.EnvironmentVariables[$k] = $envs[$k] }
    $proc = [System.Diagnostics.Process]::Start($psi)
    Start-Sleep -Milliseconds 2600
    $proc.Refresh()
    if ($proc.HasExited) { Write-Host "$name exited: $($proc.ExitCode)"; return }
    $hwnd = $proc.MainWindowHandle
    $root = [System.Windows.Automation.AutomationElement]::FromHandle($hwnd)
    if ($rows -gt 0) {
        $rowCond = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::ControlTypeProperty, [System.Windows.Automation.ControlType]::DataItem)
        $rowElems = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, $rowCond)
        $picked = 0
        for ($i = 0; $i -lt $rowElems.Count -and $picked -lt $rows; $i++) {
            try { $rowElems.Item($i).GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).AddToSelection(); $picked++ } catch {}
        }
        Start-Sleep -Milliseconds 500
    }
    Capture $hwnd (Join-Path $OutDir ($name + '.png'))
    [void][Sh60]::PostMessage($hwnd, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
    Start-Sleep -Milliseconds 1200
    if (-not $proc.HasExited) { $proc.Kill() }
}

Run-Variant 'A-top-tabs' @{ RPGSE_LAYOUT = 'A' } 0
Run-Variant 'B-bottom-sheets' @{ RPGSE_LAYOUT = 'B' } 0
Run-Variant 'C-cards' @{ RPGSE_LAYOUT = 'C' } 0
Run-Variant 'D-command' @{ RPGSE_LAYOUT = 'D'; RPGSE_PALETTE = '1' } 0
Run-Variant 'E-inspector' @{ RPGSE_LAYOUT = 'A'; RPGSE_INSPECTOR = '1' } 6

