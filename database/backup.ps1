# Saves the whole Bakeshop database into one file, with its stored procedures and triggers.
#   powershell -ExecutionPolicy Bypass -File backup.ps1              make one backup now
#   ... -File backup.ps1 -Folder D:\BakeshopBackup                   save it on another drive
#   ... -File backup.ps1 -InstallDaily -At 21:00                     run every day at 9 in the evening
# If the root login has a password, put it in a file and add -Login C:\path\backup.cnf (see INSTALL.md).
param(
    [string]$Folder = "$env:SystemDrive\BakeshopBackup",
    [string]$MySqlBin = 'C:\xampp\mysql\bin',
    [string]$Database = 'bakeshop_db',
    [int]$Port = 3306,
    [string]$Login = '',
    [int]$KeepDays = 30,
    [switch]$InstallDaily,
    [string]$At = '21:00'
)
$ErrorActionPreference = 'Stop'

if ($InstallDaily) {
    $words = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Folder `"$Folder`" -MySqlBin `"$MySqlBin`" -Database $Database -Port $Port -KeepDays $KeepDays"
    if ($Login) { $words += " -Login `"$Login`"" }
    $action = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument $words
    $trigger = New-ScheduledTaskTrigger -Daily -At $At
    # If the computer was off at that time, it runs as soon as the computer is on again
    $settings = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    [void](Register-ScheduledTask -TaskName 'Bakeshop backup' -Action $action -Trigger $trigger -Settings $settings -Force)
    "Daily backup is on: every day at $At, into $Folder"
    return
}

[void](New-Item -ItemType Directory -Force -Path $Folder)
$log = Join-Path $Folder 'backup.log'
$file = Join-Path $Folder ("{0}_{1:yyyy-MM-dd_HHmmss}.sql" -f $Database, (Get-Date))
try {
    $options = @()
    if ($Login) { $options += "--defaults-extra-file=$Login" } else { $options += '--user=root' }
    $options += '--host=127.0.0.1', "--port=$Port", '--single-transaction', '--routines', '--triggers', '--hex-blob',
        '--default-character-set=utf8mb4', "--result-file=$file", $Database
    & (Join-Path $MySqlBin 'mysqldump.exe') @options
    if ($LASTEXITCODE -ne 0) { throw "mysqldump stopped with code $LASTEXITCODE. Is MySQL started?" }
    # A finished file ends with this line. Without it, the file was cut off.
    if ((Get-Content -LiteralPath $file -Tail 1) -notlike '-- Dump completed*') { throw 'The file is not complete.' }

    # Old backups go only after a new one is safe, and only files this script made
    Get-ChildItem -LiteralPath $Folder -Filter "${Database}_????-??-??_??????.sql" |
        Where-Object { $_.LastWriteTime -lt (Get-Date).AddDays(-$KeepDays) } | Remove-Item
    $line = "{0:yyyy-MM-dd HH:mm}  OK      {1}  {2:N0} KB" -f (Get-Date), $file, ((Get-Item -LiteralPath $file).Length / 1KB)
    Add-Content -LiteralPath $log -Value $line -Encoding utf8
    $line
}
catch {
    if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    Add-Content -LiteralPath $log -Value ("{0:yyyy-MM-dd HH:mm}  FAILED  {1}" -f (Get-Date), $_.Exception.Message) -Encoding utf8
    Write-Error $_.Exception.Message -ErrorAction Continue
    exit 1
}
