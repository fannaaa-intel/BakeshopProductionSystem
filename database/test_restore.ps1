# Proves that a backup can be used: loads it into the separate database bakeshop_restore_test,
# compares every table with the running database, and removes that test database again.
# The running database is only read.
#   powershell -ExecutionPolicy Bypass -File test_restore.ps1                    newest backup
#   ... -File test_restore.ps1 -File C:\BakeshopBackup\bakeshop_db_2026-12-27_210000.sql
param(
    [string]$File = '',
    [string]$Folder = "$env:SystemDrive\BakeshopBackup",
    [string]$MySqlBin = 'C:\xampp\mysql\bin',
    [string]$Database = 'bakeshop_db',
    [int]$Port = 3306,
    [string]$Login = '',
    [switch]$Keep
)
$ErrorActionPreference = 'Stop'
$test = 'bakeshop_restore_test'
if (-not $File) {
    $newest = Get-ChildItem -LiteralPath $Folder -Filter "${Database}_*.sql" | Sort-Object Name | Select-Object -Last 1
    if (-not $newest) { throw "There is no backup in $Folder" }
    $File = $newest.FullName
}
$options = @()
if ($Login) { $options += "--defaults-extra-file=$Login" } else { $options += '--user=root' }
$options += '--host=127.0.0.1', "--port=$Port", '--default-character-set=utf8mb4', '--skip-column-names', '--batch'
function Invoke-Sql([string]$sql, [string]$in = '') {
    $all = $options + @('--execute', $sql)
    if ($in) { $all += $in }
    $answer = & (Join-Path $MySqlBin 'mysql.exe') @all
    if ($LASTEXITCODE -ne 0) { throw "MySQL refused: $sql" }
    $answer
}

"Backup: $File"
[void](Invoke-Sql "DROP DATABASE IF EXISTS $test; CREATE DATABASE $test CHARACTER SET utf8mb4")
Invoke-Sql ('source ' + $File.Replace('\', '/')) $test

$failed = 0
$rows = foreach ($table in Invoke-Sql "SELECT table_name FROM information_schema.tables WHERE table_schema='$test' AND table_type='BASE TABLE' ORDER BY table_name") {
    $sums = foreach ($place in $Database, $test) { (Invoke-Sql "SELECT COUNT(*) FROM $table; CHECKSUM TABLE $table" $place) -replace '^.*\t', '' }
    $isSame = ($sums[0] -eq $sums[2]) -and ($sums[1] -eq $sums[3])
    if (-not $isSame) { $failed++ }
    [pscustomobject]@{ Table = $table; Now = $sums[0]; InBackup = $sums[2]; Result = $(if ($isSame) { 'same' } else { 'different' }) }
}
$rows | Format-Table -AutoSize
foreach ($kind in @(@('Tables and views', 'information_schema.tables WHERE table_schema'), @('Procedures and functions', 'information_schema.routines WHERE routine_schema'), @('Triggers', 'information_schema.triggers WHERE trigger_schema'))) {
    $now, $then = foreach ($place in $Database, $test) { Invoke-Sql "SELECT COUNT(*) FROM $($kind[1])='$place'" }
    if ($now -ne $then) { $failed++ }
    '{0}: {1} now, {2} in the backup' -f $kind[0], $now, $then
}
$mismatch = Invoke-Sql 'SELECT COUNT(*) FROM v_stock_mismatch' $test
"Stock mismatches in the restored database: $mismatch"
if ($mismatch -ne '0') { $failed++ }
if (-not $Keep) { [void](Invoke-Sql "DROP DATABASE $test") }
if ($failed) { "$failed DIFFERENCES. This is normal if people worked after the backup was made."; exit 1 }
'ALL THE SAME: this backup can be used.'
