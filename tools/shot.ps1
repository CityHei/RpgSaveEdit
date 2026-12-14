param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\bin\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mv\www\Save\file1.rpgsave',
    [string]$Shot = 'E:\VibeCoding\rpgse\shots\shot.png',
    [int]$WaitMs = 4000,
    [string[]]$Keys = @()
)

Add-Type -AssemblyName System.Windows.Forms, System.Drawing

$sig = @'
using System;
using System.Runtime.InteropServices;
public class Win32Helper {
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
if (-not ('Win32Helper' -as [type])) { Add-Type -TypeDefinition $sig }

[void][Win32Helper]::SetProcessDPIAware()

$proc = Start-Process -FilePath $Exe -ArgumentList @("`"$Save`"") -PassThru
Start-Sleep -Milliseconds $WaitMs
$proc.Refresh()
$hwnd = $proc.MainWindowHandle
if ($hwnd -eq [IntPtr]::Zero) {
    # try to find any top-level window of this process
    Start-Sleep -Milliseconds 2000
    $proc.Refresh()
    $hwnd = $proc.MainWindowHandle
}
Write-Host "pid=$($proc.Id) hwnd=$hwnd exited=$($proc.HasExited)"
if ($proc.HasExited) { Write-Host "process exited with $($proc.ExitCode)"; exit 1 }

[void][Win32Helper]::ShowWindow($hwnd, 5)
[void][Win32Helper]::SetForegroundWindow($hwnd)
Start-Sleep -Milliseconds 800

if ($Keys.Count -gt 0) {
    foreach ($k in $Keys) {
        $parts = $k.Split(':')
        $mods = $parts[0]
        $key = $parts[1]
        [System.Windows.Forms.SendKeys]::SendWait($k)
        Start-Sleep -Milliseconds 400
    }
    Start-Sleep -Milliseconds 600
}

$rect = New-Object Win32Helper+RECT
[void][Win32Helper]::GetWindowRect($hwnd, [ref]$rect)
$w = $rect.Right - $rect.Left
$h = $rect.Bottom - $rect.Top
Write-Host "rect=$($rect.Left),$($rect.Top) ${w}x${h}"

New-Item -ItemType Directory -Force -Path (Split-Path $Shot) | Out-Null
$bmp = New-Object System.Drawing.Bitmap($w, $h)
$gfx = [System.Drawing.Graphics]::FromImage($bmp)
$gfx.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bmp.Size)
$bmp.Save($Shot, [System.Drawing.Imaging.ImageFormat]::Png)
$gfx.Dispose(); $bmp.Dispose()
Write-Host "saved $Shot"

