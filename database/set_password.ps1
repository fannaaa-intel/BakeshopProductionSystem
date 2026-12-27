# Gives a user a new password, or adds a user. The password is asked for on screen and never shown or saved as text.
#   powershell -ExecutionPolicy Bypass -File set_password.ps1 -Username maria
#   ... -File set_password.ps1 -Username ana -FullName "Ana Reyes" -Role "Production Staff"       new user
# Roles: Administrator, Production Staff, Viewer
param(
    [Parameter(Mandatory = $true)][string]$Username,
    [string]$FullName = '',
    [ValidateSet('', 'Administrator', 'Production Staff', 'Viewer')][string]$Role = '',
    [securestring]$Password,
    [string]$AppFolder = 'C:\Bakeshop',
    [string]$MySqlBin = 'C:\xampp\mysql\bin',
    [string]$Database = 'bakeshop_db',
    [int]$Port = 3306,
    [string]$Login = ''
)
$ErrorActionPreference = 'Stop'
$library = Join-Path $AppFolder 'BCrypt.Net-Next.dll'
if (-not (Test-Path -LiteralPath $library)) { throw "The app is not in $AppFolder. Add -AppFolder with the folder of BakeshopProduction.exe." }
if ($Username -notmatch '^[A-Za-z0-9._-]{1,40}$') { throw 'A username has letters, numbers, dots, dashes and underscores only.' }

function Read-Plain([securestring]$secret) { (New-Object System.Net.NetworkCredential('', $secret)).Password }
if (-not $Password) {
    $Password = Read-Host 'New password' -AsSecureString
    $again = Read-Host 'The same password again' -AsSecureString
    if ((Read-Plain $Password) -cne (Read-Plain $again)) { throw 'The two passwords are not the same. Nothing was changed.' }
}
$plain = Read-Plain $Password
if ($plain.Length -lt 8) { throw 'Use at least 8 characters. Nothing was changed.' }
# The library needs other files from the same folder
$find = [ResolveEventHandler] {
    param($from, $wanted)
    $needed = Join-Path $AppFolder ((New-Object Reflection.AssemblyName $wanted.Name).Name + '.dll')
    if (Test-Path -LiteralPath $needed) { [Reflection.Assembly]::LoadFrom($needed) }
}
[AppDomain]::CurrentDomain.add_AssemblyResolve($find)
[void][Reflection.Assembly]::LoadFrom($library)
$hash = [BCrypt.Net.BCrypt]::HashPassword($plain, 11)

$options = @()
if ($Login) { $options += "--defaults-extra-file=$Login" } else { $options += '--user=root' }
$options += '--host=127.0.0.1', "--port=$Port", '--default-character-set=utf8mb4', '--skip-column-names', '--batch', $Database
function Invoke-Sql([string]$sql) {
    $answer = & (Join-Path $MySqlBin 'mysql.exe') @options --execute $sql
    if ($LASTEXITCODE -ne 0) { throw 'MySQL did not accept this. Nothing was changed.' }
    $answer
}
$exists = (Invoke-Sql "SELECT COUNT(*) FROM users WHERE username='$Username'") -eq '1'
if ($exists) {
    if ($FullName -or $Role) { throw "$Username exists already. Leave out -FullName and -Role to change only the password." }
    [void](Invoke-Sql "UPDATE users SET password_hash='$hash' WHERE username='$Username'")
    "New password saved for $Username."
}
else {
    if (-not $FullName -or -not $Role) { throw "There is no user $Username. To add one, also give -FullName and -Role." }
    $name = $FullName.Replace('\', '\\').Replace("'", "''")
    [void](Invoke-Sql "INSERT INTO users (role_id, username, password_hash, full_name) SELECT role_id, '$Username', '$hash', '$name' FROM roles WHERE role_name='$Role'")
    "$FullName can now sign in as $Username ($Role)."
}
