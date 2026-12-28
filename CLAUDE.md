# Bakeshop Production Management System

VB.NET Windows Forms (.NET Framework 4.8), WebView2 for the login and dashboard, MySQL from XAMPP (MariaDB 10.4+).

Read before coding: `PLAN.md` (what is next), `DESIGN.md` (looks and wording), `ARCHITECTURE.md` (layers, database, rules). For the look of the main screens, see `design/screens/` and `design/prototype.html`.

The system is called BakeSync, the shop is CJTEN'S Bakeshop. Where each logo goes: `DESIGN.md` section 3.

## How to work
- One phase of `PLAN.md` at a time. Stop at the end of the phase. Do not start the next one.
- Before coding a phase, show a short plan and wait for my OK.
- At the end of a phase: build, test, tick the boxes, update the status table in `PLAN.md`, commit to Git, then tell me exactly what to click to see the demo.
- Say plainly what you could not test. Never report a test as passed if you did not run it.
- Something not in PLAN.md section 2 or 4 is out of scope. Ask first.
- Use simple words with me.

## Code rules
- The theme is Blueberry. Colours live only in `Theme.vb` and `Web/shared/theme.css`.
- No sample or made-up data in the code. Everything on screen comes from the database.
- Never show a database or connection status on the login page.
- SQL lives only in the `Data` folder, always with parameters.
- Change production and stock only through the stored procedures. Never write to those tables from VB.
- Never calculate material needs in VB. Use `fn_material_needed` or the views.
- `Option Strict On`. Database calls are `Async`. No empty `Catch`.
- Show the message of a `BusinessException` as it is. Log everything else.
- Web pages: plain HTML, CSS and JavaScript, nothing loaded from the internet.

## Database rules
- Change the scripts in `database/`, never only the live database.
- After a change, run `database/run_tests.ps1`. It rebuilds `bakeshop_test` only and runs `05_check.sql`. Every row must say PASS.
- The numbered scripts are the source. After changing them, run `database/make_release.ps1`. Never edit the files in a dated folder (`database/2026-12-28/`) by hand.
- A change to a database that is in use is a new migration script that only adds. Make a backup before it.
- Never drop or reset a database without asking me first.

## Not yet proven on this computer
- The controls at a real 125% or 150% display setting. In Phase 2 this was only imitated inside a test program.

## Commands
- Build: `dotnet build src/BakeshopProduction.sln` (SDK-style project targeting `net48`)
- Control gallery: `src\BakeshopProduction\bin\Debug\net48\BakeshopProduction.exe --gallery`
- Database shell: `C:\xampp\mysql\bin\mysql.exe -u root bakeshop_db`
- Test the database: `powershell -ExecutionPolicy Bypass -File database\run_tests.ps1` (makes `bakeshop_test` again; `-Folder 2026-12-28` tests a dated folder)
- Make the dated folder: `powershell -ExecutionPolicy Bypass -File database\make_release.ps1`
- Check stock: `SELECT * FROM v_stock_mismatch;` must return no rows
