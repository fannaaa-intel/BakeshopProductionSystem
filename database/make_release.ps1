# Makes a dated folder with the latest database in one place:
#   1_schema.sql           new database: all tables, views, triggers and procedures
#   2_seed.sql             sample data for a new database
#   3_migration.sql        only for a database made BEFORE version 1.1.0: adds the client revision, keeps the data
#   4_migration_seed.sql   sample prices and orders for that same older database
#   5_migration_1.2.sql    only for a database made BEFORE version 1.2.0: adds stock management, keeps the data
#   6_client_products.sql  the client's products with their prices and photos. The recipes in it are samples
# They are joined from the numbered scripts. Change those, then run this again. Never edit the dated files by hand.
#   powershell -ExecutionPolicy Bypass -File database\make_release.ps1
param([string]$Date = (Get-Date -Format 'yyyy-MM-dd'))
$ErrorActionPreference = 'Stop'
$folder = Join-Path $PSScriptRoot $Date
[void](New-Item -ItemType Directory -Force -Path $folder)
$parts = [ordered]@{
    '1_schema.sql'         = '01_schema', '02_routines', '06_client_revision', '08_stock_management'
    '2_seed.sql'           = , '03_seed' + '07_client_revision_seed'
    '3_migration.sql'      = , '06_client_revision'
    '4_migration_seed.sql' = , '07_client_revision_seed'
    '5_migration_1.2.sql'  = , '08_stock_management'
    '6_client_products.sql' = , '09_client_products'
}
$utf8 = New-Object Text.UTF8Encoding $false
foreach ($name in $parts.Keys) {
    $text = "-- $name, version of $Date. Made by make_release.ps1 from: $($parts[$name] -join ', ')`r`n`r`n"
    foreach ($part in $parts[$name]) { $text += [IO.File]::ReadAllText((Join-Path $PSScriptRoot "$part.sql"), $utf8).TrimEnd() + "`r`n`r`n" }
    [IO.File]::WriteAllText((Join-Path $folder $name), ($text -replace "`r?`n", "`r`n"), $utf8)
    "$Date\$name"
}
