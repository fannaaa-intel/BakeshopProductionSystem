# ============================================================
# Rebuilds the TEST database and runs every check.
#   powershell -ExecutionPolicy Bypass -File database\run_tests.ps1
# It deletes and rebuilds bakeshop_test only. It never touches bakeshop_db.
# Results: printed here, and kept in bakeshop_test.check_results.
# ============================================================
#   ... -Folder 2026-12-28    tests the schema and seed of a dated folder instead of the scripts here
param([string]$MySql = 'C:\xampp\mysql\bin\mysql.exe', [string]$Folder = '')
$ErrorActionPreference = 'Stop'
$testDb = 'bakeshop_test'
$work = Join-Path ([IO.Path]::GetTempPath()) ('bakeshop_tests_' + $PID)
New-Item -ItemType Directory -Path $work | Out-Null

# Starts one mysql client with its own connection. Returns the running process.
function Start-Sql([string]$name, [string]$sql, [string]$database = $testDb) {
    $in = Join-Path $work "$name.sql"
    [IO.File]::WriteAllText($in, $sql, (New-Object Text.UTF8Encoding $false))
    $a = @('-u', 'root', '-N', '--connect-timeout=5', '--default-character-set=utf8mb4')
    if ($database) { $a += $database }
    $p = Start-Process $MySql -ArgumentList $a -RedirectStandardInput $in -PassThru -WindowStyle Hidden `
        -RedirectStandardOutput (Join-Path $work "$name.out") -RedirectStandardError (Join-Path $work "$name.err")
    $null = $p.Handle   # keeps the exit code readable
    $p
}

function Get-SqlResult($process, [string]$name) {
    if (-not $process.WaitForExit(60000)) { $process.Kill(); throw "$name did not finish in 60 seconds." }
    [pscustomobject]@{
        Ok     = ($process.ExitCode -eq 0)
        Output = ([IO.File]::ReadAllText((Join-Path $work "$name.out"))).Trim()
        Error  = ([IO.File]::ReadAllText((Join-Path $work "$name.err"))).Trim()
    }
}

function Invoke-Sql([string]$sql, [string]$database = $testDb) {
    $script:n++
    $r = Get-SqlResult (Start-Sql "step$script:n" $sql $database) "step$script:n"
    if (-not $r.Ok) { throw $r.Error }
    $r.Output
}

function Add-Result([string]$test, [bool]$ok) {
    $null = Invoke-Sql "INSERT INTO check_results (test, result) VALUES ('$test', '$(if ($ok) { 'PASS' } else { 'FAIL' })');"
}

# Runs two calls at the same moment. A third connection holds the row that both
# need. When both are really waiting for it, it lets go and they race.
function Invoke-Race([string]$holdSql, [string]$callA, [string]$callB) {
    $hold = Start-Sql 'hold' "START TRANSACTION; $holdSql SELECT SLEEP(3); ROLLBACK;"
    $sleeping = "SELECT COUNT(*) FROM information_schema.PROCESSLIST WHERE DB = '$testDb' AND INFO LIKE 'SELECT SLEEP(3)%';"
    for ($i = 0; $i -lt 20 -and (Invoke-Sql $sleeping) -ne '1'; $i++) { Start-Sleep -Milliseconds 50 }
    $a = Start-Sql 'raceA' $callA
    $b = Start-Sql 'raceB' $callB
    $waiting = '0'
    # InnoDB refreshes INNODB_TRX only when it was not read for 0.1 second
    for ($i = 0; $i -lt 12 -and $waiting -ne '2'; $i++) {
        Start-Sleep -Milliseconds 150
        $waiting = Invoke-Sql "SELECT COUNT(*) FROM information_schema.INNODB_TRX t JOIN information_schema.PROCESSLIST p ON p.ID = t.trx_mysql_thread_id WHERE t.trx_state = 'LOCK WAIT' AND p.DB = '$testDb';"
    }
    $results = @((Get-SqlResult $a 'raceA'), (Get-SqlResult $b 'raceB'))
    $null = Get-SqlResult $hold 'hold'
    [pscustomobject]@{
        BothWaited = ($waiting -eq '2')
        Succeeded  = @($results | Where-Object { $_.Ok }).Count
        Refused    = @($results | Where-Object { $_.Error -match '\(45000\)' }).Count
        Errors     = ($results | ForEach-Object { $_.Error }) -join ' '
    }
}

try {
    if ($testDb -ne 'bakeshop_test') { throw 'This script may only rebuild bakeshop_test.' }

    Write-Host 'Rebuilding bakeshop_test ...'
    $null = Invoke-Sql 'DROP DATABASE IF EXISTS bakeshop_test;' ''
    $files = '01_schema', '02_routines', '03_seed', '04_app_user', '06_client_revision', '07_client_revision_seed', '08_stock_management', '09_client_products'
    if ($Folder) { $files = "$Folder\1_schema", "$Folder\2_seed", '04_app_user', "$Folder\6_client_products" }
    foreach ($file in $files) {
        $sql = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "$file.sql")).Replace('bakeshop_db', $testDb)
        try { $null = Invoke-Sql $sql '' } catch { throw "$file.sql failed: $_" }
    }
    $null = Invoke-Sql ([IO.File]::ReadAllText((Join-Path $PSScriptRoot '05_check.sql'))) ''

    Write-Host 'Testing two connections at the same moment ...'
    # --- 1. Two people complete the same production ---
    $id = Invoke-Sql @"
CALL sp_create_production(911, 10, CURDATE(), 'Two connections', 1, @id); CALL sp_start_production(@id, 1);
CALL sp_record_output(@id, 10, 0, 1); SELECT @id;
"@
    $before = Invoke-Sql "SELECT CONCAT(SUM(IF(item_id=901,qty_on_hand,0)),' ',SUM(IF(item_id=911,qty_on_hand,0))) FROM v_item_stock;"
    $race = Invoke-Race "SELECT status_id FROM production_orders WHERE production_id = $id FOR UPDATE;" `
        "CALL sp_complete_production($id, 1);" "CALL sp_complete_production($id, 2);"
    $after = Invoke-Sql "SELECT CONCAT(SUM(IF(item_id=901,qty_on_hand,0)),' ',SUM(IF(item_id=911,qty_on_hand,0))) FROM v_item_stock;"
    $b = $before.Split(' ') | ForEach-Object { [decimal]$_ }
    $a = $after.Split(' ') | ForEach-Object { [decimal]$_ }
    Add-Result 'Two connections complete the same production: both were waiting at once' $race.BothWaited
    Add-Result 'Two connections complete the same production: one works, one is refused' ($race.Succeeded -eq 1 -and $race.Refused -eq 1)
    Add-Result 'Two connections complete the same production: stock changed once' (($b[0] - $a[0]) -eq 2 -and ($a[1] - $b[1]) -eq 10)
    if ($race.Refused -ne 1) { Write-Host $race.Errors }

    # --- 2. Two productions start, with enough material for only one ---
    $ids = (Invoke-Sql @"
CALL sp_create_production(915, 10, CURDATE(), 'Two connections', 1, @a); CALL sp_create_production(916, 10, CURDATE(), 'Two connections', 1, @b);
SELECT CONCAT(@a, ' ', @b);
"@).Split(' ')
    $race = Invoke-Race 'SELECT lot_id FROM stock_lots WHERE item_id = 906 FOR UPDATE;' `
        "CALL sp_start_production($($ids[0]), 1);" "CALL sp_start_production($($ids[1]), 2);"
    $started = Invoke-Sql "SELECT COUNT(*) FROM production_orders WHERE production_id IN ($($ids -join ',')) AND status_id = 2;"
    Add-Result 'Two productions start, material for one: both were waiting at once' $race.BothWaited
    Add-Result 'Two productions start, material for one: one works, one is refused' ($race.Succeeded -eq 1 -and $race.Refused -eq 1 -and $started -eq '1')
    if ($race.Refused -ne 1) { Write-Host $race.Errors }

    # --- 3. Two people give out the same order ---
    $id = Invoke-Sql @"
CALL sp_receive_stock(911, 'ADJUST_IN', 100, NULL, NULL, 1, @lot);
CALL sp_create_order('Two connections', '', 911, 10, CURDATE(), NULL, 1, @id); CALL sp_confirm_order(@id, 1); SELECT @id;
"@
    $before = [decimal](Invoke-Sql 'SELECT qty_on_hand FROM v_item_stock WHERE item_id = 911;')
    $race = Invoke-Race "SELECT status_id FROM customer_orders WHERE order_id = $id FOR UPDATE;" `
        "CALL sp_complete_order($id, 1);" "CALL sp_complete_order($id, 2);"
    $after = [decimal](Invoke-Sql 'SELECT qty_on_hand FROM v_item_stock WHERE item_id = 911;')
    Add-Result 'Two connections complete the same order: both were waiting at once' $race.BothWaited
    Add-Result 'Two connections complete the same order: one works, one is refused, stock out once' ($race.Succeeded -eq 1 -and $race.Refused -eq 1 -and ($before - $after) -eq 10)
    if ($race.Refused -ne 1) { Write-Host $race.Errors }

    # --- 4. Two different orders, with enough products for only one ---
    $ids = (Invoke-Sql @"
UPDATE items SET unit_price = 1 WHERE item_id = 915;
CALL sp_receive_stock(915, 'ADJUST_IN', 10, NULL, NULL, 1, @lot);
SET @q = (SELECT qty_available FROM v_item_stock WHERE item_id = 915);
CALL sp_create_order('Two connections', '', 915, @q, CURDATE(), NULL, 1, @a); CALL sp_confirm_order(@a, 1);
CALL sp_create_order('Two connections', '', 915, @q, CURDATE(), NULL, 1, @b); CALL sp_confirm_order(@b, 1);
SELECT CONCAT(@a, ' ', @b);
"@).Split(' ')
    $race = Invoke-Race 'SELECT lot_id FROM stock_lots WHERE item_id = 915 FOR UPDATE;' `
        "CALL sp_complete_order($($ids[0]), 1);" "CALL sp_complete_order($($ids[1]), 2);"
    $done = Invoke-Sql "SELECT COUNT(*) FROM customer_orders WHERE order_id IN ($($ids -join ',')) AND status_id = 3;"
    Add-Result 'Two orders, products for one: both were waiting at once' $race.BothWaited
    Add-Result 'Two orders, products for one: one works, one is refused' ($race.Succeeded -eq 1 -and $race.Refused -eq 1 -and $done -eq '1')
    if ($race.Refused -ne 1) { Write-Host $race.Errors }

    # --- 5. Two people take out the last pieces of one item ---
    $null = Invoke-Sql "CALL sp_receive_stock(915, 'ADJUST_IN', 10, NULL, NULL, 1, @lot);"
    $q = Invoke-Sql 'SELECT qty_on_hand FROM v_item_stock WHERE item_id = 915;'
    $race = Invoke-Race 'SELECT lot_id FROM stock_lots WHERE item_id = 915 FOR UPDATE;' `
        "CALL sp_stock_out(915, $q, 'Two connections', 1);" "CALL sp_stock_out(915, $q, 'Two connections', 2);"
    Add-Result 'Two people take out the last pieces: both were waiting at once' $race.BothWaited
    Add-Result 'Two people take out the last pieces: one works, one is refused, nothing left' ($race.Succeeded -eq 1 -and $race.Refused -eq 1 -and [decimal](Invoke-Sql 'SELECT qty_on_hand FROM v_item_stock WHERE item_id = 915;') -eq 0)
    if ($race.Refused -ne 1) { Write-Host $race.Errors }

    Add-Result 'After all tests, stock still matches the movement history' ((Invoke-Sql 'SELECT COUNT(*) FROM v_stock_mismatch;') -eq '0')

    $rows = (Invoke-Sql 'SELECT CONCAT(result, ''  '', test) FROM check_results ORDER BY no;') -split "`r?`n"
    $rows | ForEach-Object { Write-Host $_ }
    $failed = @($rows | Where-Object { $_ -notlike 'PASS*' }).Count
    Write-Host ''
    if ($failed -eq 0) { Write-Host "All $($rows.Count) checks PASS." } else { Write-Host "$failed of $($rows.Count) checks FAILED."; exit 1 }
}
finally {
    Remove-Item -Recurse -Force $work
}
