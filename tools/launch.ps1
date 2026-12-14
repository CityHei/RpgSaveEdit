param(
    [string]$Exe = 'E:\VibeCoding\rpgse\dist\console\RpgMakerSaveEdit.exe',
    [string]$Save = 'E:\VibeCoding\rpgse\test\mv\www\Save\file1.rpgsave'
)
Get-Process RpgMakerSaveEdit -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$p = Start-Process -FilePath $Exe -ArgumentList @("`"$Save`"") -PassThru
Write-Host "started pid=$($p.Id)"
$p.WaitForExit()
Write-Host "exited code=$($p.ExitCode)"

