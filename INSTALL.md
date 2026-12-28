# INSTALL: put the system on a computer

For Windows 10 or 11, 64-bit. Takes about 30 minutes. Do the steps in order.

## 1. MySQL (XAMPP)

1. Install XAMPP from apachefriends.org into `C:\xampp`. Only MySQL, Apache and phpMyAdmin are needed.
2. Open the XAMPP Control Panel **as administrator**. Tick the red X beside MySQL, so it starts together with Windows. Then press Start.
3. It must be MariaDB 10.4 or newer. The number is on the first page of phpMyAdmin (`http://localhost/phpmyadmin`).

## 2. The database

In phpMyAdmin choose **Import** and load these files, in this order. The newest dated folder is `database\2026-12-28`.

| Order | For practice | For the real shop |
|---|---|---|
| 1 | `2026-12-28\1_schema.sql` | `2026-12-28\1_schema.sql` |
| 2 | `2026-12-28\2_seed.sql` (sample data) | your filled-in copy of `client_data_template.sql` |
| 3 | `04_app_user.sql` | `04_app_user.sql` |

This is for a **new** database. If you have one from version 1.0.0 already, go to "Update the app" at the end.

Import each file once. If one shows a red message, stop and read it. Do not import the next one.

**Never use the sample data in a real shop.** Its users all have the same password, and it is written in the file.

## 3. The app

1. Copy everything in `src\BakeshopProduction\bin\Release\net48` to `C:\Bakeshop`.
   To make that folder from the code: `dotnet build src/BakeshopProduction.sln -c Release`
2. Right-click `BakeshopProduction.exe`, choose **Send to**, **Desktop (create shortcut)**.
3. Start it. If it says that one Windows part is missing, press the button in that window. It opens the Microsoft page for the **WebView2 Runtime** (choose "Evergreen Bootstrapper", x64). Windows 11 has it already.
4. If Windows asks for .NET Framework 4.8, install it from Microsoft. Current Windows 10 and 11 have it already.

## 4. Passwords (before real use)

**The password between the app and the database.** Choose a long one, without `;` and without quotes.

1. In phpMyAdmin, tab **SQL**: `ALTER USER 'bakeshop_app'@'localhost' IDENTIFIED BY 'the-new-password';`
2. In `C:\Bakeshop\BakeshopProduction.exe.config`, put the same password after `Password=`.
3. Start the app and sign in.

**The people.** The first administrator is made here. After that, an administrator adds people in the app: **Settings**, **Users**. Open PowerShell in the `database` folder. The password is asked for on screen.

```text
powershell -ExecutionPolicy Bypass -File set_password.ps1 -Username ana -FullName "Ana Reyes" -Role "Production Staff"
powershell -ExecutionPolicy Bypass -File set_password.ps1 -Username ana
```

The first line adds a new person. The second gives an existing person a new password. Roles: `Administrator`, `Production Staff`, `Viewer`. If the app is in another folder, add `-AppFolder`.

To stop a person from signing in: **Settings**, **Users**, **Switch off**. Do not delete users in phpMyAdmin: their name is in the history.

**The `root` login of MySQL.** XAMPP has no password on it. Set one in phpMyAdmin (User accounts, `root`, `localhost`, Change password). phpMyAdmin then needs the same password in `C:\xampp\phpMyAdmin\config.inc.php`. For the backup, make a file `C:\BakeshopBackup\backup.cnf`:

```text
[client]
user=root
password=the-root-password
```

and add `-Login C:\BakeshopBackup\backup.cnf` to the commands in step 5 and to `set_password.ps1`. For Backup and restore in the app, put the same file in `C:\Bakeshop\BakeshopProduction.exe.config`: `<add key="BackupLoginFile" value="C:\BakeshopBackup\backup.cnf" />`. If XAMPP or the backups are in another folder, change `MySqlBinFolder` and `BackupFolder` there too. These keys go inside `<appSettings>`.

Anybody who can open the file `backup.cnf` can read the root password. Let only the administrator's Windows account open it.

## 5. Daily backup

Copy the `database` folder to `C:\Bakeshop\database` first, so the task keeps working. Then, in PowerShell **as administrator**:

```text
powershell -ExecutionPolicy Bypass -File C:\Bakeshop\database\backup.ps1
powershell -ExecutionPolicy Bypass -File C:\Bakeshop\database\test_restore.ps1
powershell -ExecutionPolicy Bypass -File C:\Bakeshop\database\backup.ps1 -InstallDaily -At 21:00
```

1. The first makes one backup now, in `C:\BakeshopBackup`.
2. The second proves that it can be used. It loads it into a separate test database, compares every table, and removes the test database.
3. The third makes a backup every day at 21:00. If the computer was off, it runs when the computer is on again. Backups older than 30 days are removed.

Look in `C:\BakeshopBackup\backup.log` once a week: the last line must say OK. Copy the newest file to a USB drive or another computer, because a broken disk takes the backups with it.

**To go back to an older backup** while the system works: **Settings**, **Backup and restore**, choose the file, **Restore this backup**. Nobody else may be working in the app. The data of now is saved in a new backup first. This works only with backups made since version 1.1.0, and only on the computer where MySQL is.

**To bring a backup back by hand** (the database is broken or lost):

1. Close the app on every computer.
2. In phpMyAdmin, rename or export the broken database first, so nothing is lost for good.
3. Make a new, empty database `bakeshop_db`, choose it, and import the backup file.
4. Import `04_app_user.sql` if this is a new computer, and do step 4 again.
5. Check: `SELECT * FROM v_stock_mismatch;` must return no rows.

## 6. Check the installation

1. Sign in. The dashboard opens within a few seconds.
2. Open every page in the menu.
3. In phpMyAdmin: `SELECT * FROM v_stock_mismatch;` returns no rows.
4. **Settings**, **Backup and restore**, **Back up now**: a new file appears in the list.
5. Leave the computer alone for 15 minutes. The app asks to sign in again.

## A second computer

MySQL stays on one computer. On the other one, do only step 3, and in its config file replace `127.0.0.1` with the address of the first computer. On the first computer: allow port 3306 in Windows Firewall for the shop network only, and make the login for that network, for example:

```text
CREATE USER 'bakeshop_app'@'192.168.1.%' IDENTIFIED BY 'the-new-password';
GRANT SELECT, EXECUTE ON bakeshop_db.* TO 'bakeshop_app'@'192.168.1.%';
```

This was not tried yet: the system was tested on one computer.

## If something is wrong

| You see | Do this |
|---|---|
| "Cannot sign in right now. Ask your administrator." | Is MySQL started in XAMPP? Is the password in the config file right? |
| The same message, and MySQL runs | Try `Server=localhost` instead of `127.0.0.1` in the config file |
| "Too many tries." | Wait for the countdown. It is 15 minutes, for that username only |
| "Could not refresh. Showing figures from ..." | MySQL stopped. Start it. The app goes on by itself |
| "This did not work. Nothing was changed." | Open the newest file in `%LocalAppData%\Bakeshop\Logs`. The reason is at the end |

## Update the app

1. Close the app on every computer and make a backup.
2. **From version 1.0.0 to 1.1.0 only:** in phpMyAdmin choose `bakeshop_db` and import `database\2026-12-28\3_migration.sql`, once. It adds the new parts and keeps all your data. If you use the sample data, import `4_migration_seed.sql` after it. Never import that one in a real shop.
   **From version 1.1.0 to 1.2.0:** import `database\2026-12-28\5_migration_1.2.sql`, once. It adds stock management and keeps all your data. `6_client_products.sql` adds the client's products with their prices and photos. It works only on a database with the sample data, and its recipes are samples.
   **From version 1.2.0 to 1.3.0:** nothing to import. Type the shop name in **Settings**, **Company information** if it still says "Bakeshop".
3. Copy the new files over `C:\Bakeshop`. **Keep your own** `BakeshopProduction.exe.config`: it has your password.
4. In a real shop, an administrator now sets the prices in **Products**. Without a price, a product cannot be ordered.
5. Do step 6, "Check the installation".
