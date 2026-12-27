# ARCHITECTURE: Bakeshop Production Management System

## 1. Overview

A Windows desktop app that talks straight to MySQL. The login and dashboard are web pages shown inside the app; all other screens are Windows Forms. Reads use views. Every change to production or stock goes through a stored procedure.

```mermaid
flowchart TD
  WB["Web pages: login, dashboard"] <-->|"JSON messages"| UI["Forms and pages"]
  UI --> SV["Services: input checks, roles"]
  SV --> RP["Repositories: SQL only"]
  RP -->|"SELECT"| VW["Views"]
  RP -->|"CALL"| SP["Stored procedures"]
  VW --> TB["Tables"]
  SP --> TB
  TB --> TR["Triggers keep stock_lots correct"]
```

**Why the stock rules sit in the database:** they hold no matter who writes. That covers another module, a second computer, or someone in phpMyAdmin.

## 2. Tools

| Tool | Choice | Why |
|---|---|---|
| Framework | .NET Framework 4.8, Windows Forms | Runs on Windows 10 and 11 with nothing extra to install |
| IDE | Visual Studio with ".NET desktop development" | Form designer |
| Database | XAMPP. Its "MySQL" is really MariaDB | Scripts are written for MariaDB 10.4 or later |
| Database library | `MySqlConnector` (NuGet) | Supports MariaDB. Newer `MySql.Data` versions have a reported problem with it |
| Web pages in the app | `Microsoft.Web.WebView2` (NuGet) | Modern HTML and CSS inside Windows Forms. Needs the WebView2 Runtime, which Windows 11 includes and most Windows 10 computers have |
| JSON | `System.Text.Json` (NuGet) | Messages between the app and its web pages |
| Passwords | `BCrypt.Net-Next` (NuGet) | Never stores the real password |

Check the server with `SELECT VERSION();`. If it is below 10.4, update XAMPP first.

## 3. Folders

```text
BakeshopProductionSystem/
  CLAUDE.md            Rules for Claude Code
  PLAN.md  DESIGN.md  ARCHITECTURE.md  PROMPTS.md
  database/            01 to 04, import in order. 05 and run_tests.ps1 are for testing. SOURCES.md
  design/              Blueberry prototype and pictures
  src/
    BakeshopProduction.sln
    BakeshopProduction/
      App.config       Connection string
      Theme/           Theme.vb
      Controls/        AppButton, AppGrid, AppPanel, StatusPill, StatusSteps, Toast, WebPageView
      Web/             shared/theme.css, login/, dashboard/
      Images/          Product photos
      Forms/           LoginForm, MainForm, RecordOutputDialog, CompleteDialog, CancelDialog, WriteOffDialog
      Pages/           DashboardPage, ProductionsPage, NewProductionPage, BomPage, StockMovementsPage, StockPage
      Services/        AuthService, DashboardService, ProductionService, BomService, StockService
      Data/            UserRepository, ProductionRepository, BomRepository, StockRepository
      Models/          Plain classes, one per view
```

| Layer | Does | Never does |
|---|---|---|
| Web pages | Show data, send what the user did | Decide anything, keep passwords |
| Forms, Pages | Show data, collect input, show messages | SQL, stock calculations |
| Services | Check input and role, call the repository | Touch controls |
| Data | Run SQL with parameters, return models | Decide rules |

## 4. Database

In `database/`, tested on XAMPP's MariaDB 10.4.32.

```mermaid
erDiagram
  roles ||--o{ users : has
  units ||--o{ items : measures
  items ||--o{ stock_lots : "kept in"
  items ||--o{ boms : "made by"
  boms ||--|{ bom_items : lists
  items ||--o{ bom_items : "used in"
  boms ||--o{ production_orders : "followed by"
  production_statuses ||--o{ production_orders : "current state"
  production_orders ||--|{ production_status_history : logs
  production_statuses ||--o{ production_status_history : state
  users ||--o{ production_status_history : "changed by"
  production_orders ||--o{ production_outputs : counts
  users ||--o{ production_outputs : "recorded by"
  production_orders ||--o{ stock_movements : causes
  stock_lots ||--o{ stock_movements : moves
  movement_types ||--o{ stock_movements : classifies
  users ||--o{ stock_movements : "moved by"
```

| Table | One row is | Owner |
|---|---|---|
| `roles`, `users` | A role; a person who signs in | Shared |
| `login_attempts` | One sign-in try: username as typed, right or wrong, time | Shared |
| `units` | A unit and its allowed decimals | Shared |
| `items` | A raw material or a finished product, with its shelf life and photo file | Shared |
| `stock_lots` | One delivery or one bake of an item, with its expiry date and what is left | Shared |
| `movement_types` | A reason stock moves, in or out | Shared |
| `stock_movements` | One stock change of one lot. Never edited or deleted | Shared |
| `boms` | One version of a product's recipe, with its batch yield | Production |
| `bom_items` | One material in a recipe, per batch | Production |
| `production_statuses` | Planned, In progress, Completed, Cancelled | Production |
| `production_orders` | One production | Production |
| `production_status_history` | One status change: who and when | Production |
| `production_outputs` | One count of good and rejected pieces | Production |

### Normalization

The design is in third normal form (3NF): each fact is stored once, in the table it belongs to.

| Form | How it is met |
|---|---|
| 1NF | One value per column. Materials are rows in `bom_items`, not `material1`, `material2` |
| 2NF | In `bom_items`, the quantity depends on both the recipe and the material. The material's name and unit stay in `items` |
| 3NF | An order does not store its product (it comes from the BOM), its totals (from outputs) or its dates (from history). A movement does not store its item (it comes from the lot). `PRD-000006` and `LOT-000006` are built from the ID |

**Two exceptions, on purpose**

| Stored value | Could be worked out from | Why it is kept | What keeps it correct |
|---|---|---|---|
| `stock_lots.qty_on_hand` | Sum of `stock_movements` | A row must exist to lock, so two people cannot use the same flour | Changed only by a trigger; `v_stock_mismatch` must be empty |
| `production_orders.status_id` | Latest history row | Fast filtering, and a row to lock | Changed only by the stored procedures |

`boms.active_product_id` is a generated column. It lets the database allow only one active recipe per product.

An item's stock is the sum of its lots. There is no stored total per item.

`login_attempts.username` has no link to `users` on purpose: it keeps what was typed, even if no such user exists.

## 5. Stock by lot, sign-in tries and sample data

### Expiry by lot

A lot is one delivery or one bake of an item, with its own expiry date. No date means it does not expire.

| # | Rule | Enforced by |
|---|---|---|
| E1 | Use the lot that expires first. Lots with no expiry date go last | `sp_complete_production` |
| E2 | A lot is expired when `expiry_date` is before today. It can still be used on the date itself | Views and procedures |
| E3 | Available = unexpired stock minus materials set aside. Never below zero | `v_item_stock`, `sp_start_production` |
| E4 | When completing, a lot counts as usable if it was not expired on the day the production started, so work past midnight is not blocked | `sp_complete_production` |
| E5 | Finished goods lot: expiry = completion date + `shelf_life_days` | `sp_complete_production` |
| E6 | "Expiring soon" = within 7 days for materials, within 1 day for finished products | `v_stock_lots` |
| E7 | One material may come from several lots, giving several movement rows | `sp_complete_production` |
| E8 | Stock that is already expired cannot be received. Finished goods received with no date get one from their shelf life | `sp_receive_stock` |
| E9 | Spoiled or expired stock can be written off even if a production has set it aside. A reason is required | `sp_write_off_stock` |

**Keep in mind when changing the procedures**

1. `INSERT INTO stock_movements SELECT ... FROM stock_lots` is refused (error 1442), because the trigger updates `stock_lots`. `sp_complete_production` chooses the lots into a temporary table first.
2. Lock the lots with `SELECT ... FOR UPDATE` before any normal read in the transaction. A normal read first would fix an old view of the stock.
3. Start and complete lock the lots in the same order (`STRAIGHT_JOIN`, by material), to avoid deadlocks.
4. `uq_history_once` on `production_status_history` proves that a production completed only once. The unique key on `stock_movements` includes the lot, so it does not prove that. Keep both.
5. `fn_material_needed` is the only formula for materials.
6. Every script starts with `SET NAMES utf8mb4` and a strict `sql_mode`. Procedures remember both. Without them, a procedure can fail when the script is imported from the command line, and MariaDB can cut values that are too long without a warning.

### Sign-in protection

`login_attempts` gets one row for each try, through `sp_record_login`. The app login cannot write to tables directly.

Rule for Phase 3: 5 failures in a row within 15 minutes lock that username until 15 minutes after the last one. A success clears it.

### Sample data

- Six products: pandesal, ensaymada, Spanish bread, pan de coco, monay and mamon. Recipes, shelf life and photos are listed with their sources in `database/SOURCES.md`.
- Photos are 600 x 600 px in `src/BakeshopProduction/Images/`. `items.image_file` holds the file name.
- Dates count from the day of import, so there is always something in progress, expiring soon and expired. Import again to freshen them.
- "Sold" movements are written directly by the seed, because there is no sales module yet.

## 6. Rules

Production rules. The rules for lots and expiry, E1 to E9, are in section 5.

| # | Rule | Enforced by |
|---|---|---|
| B1 | Completing deducts, adds and closes together, or does nothing | Transaction in `sp_complete_production` |
| B2 | A production is completed once | Row lock, status check, unique key `uq_history_once` |
| B3 | Stock never goes below zero | CHECK on `stock_lots` |
| B4 | Material needed = pieces x per batch / batch yield, rounded up to the unit | `fn_material_needed` |
| B5 | Good and rejected pieces both use materials; only good pieces go to stock | `sp_complete_production` |
| B6 | Available = unexpired stock minus materials set aside for productions in progress | `v_item_stock` |
| B7 | A production starts only if enough is available | `sp_start_production` |
| B8 | Good pieces cannot be more than planned | `sp_record_output` |
| B9 | A production with recorded pieces cannot be cancelled | `sp_cancel_production` |
| B10 | A recipe already used cannot be edited; make a new version | Triggers on `bom_items` |
| B11 | A recipe makes a finished product and lists raw materials only | Triggers |
| B12 | Stock movements are never edited or deleted; add an adjustment | Triggers |

```mermaid
stateDiagram-v2
  [*] --> Planned: create
  Planned --> InProgress: start, materials available
  Planned --> Cancelled: cancel with a reason
  InProgress --> InProgress: record output
  InProgress --> Completed: complete, stock updated
  InProgress --> Cancelled: only if nothing was recorded
```

## 7. What the app calls

**Read**

| View | Used by |
|---|---|
| `v_production_orders` | Productions list and details |
| `v_bom_details` | Bill of materials, New production |
| `v_item_stock` | Complete production, stock checks. On hand includes expired stock, shown in `qty_expired` |
| `v_stock_movements` | Stock movements |
| `v_stock_lots` | Stock and expiry, Dashboard. Lots with nothing left are hidden. `state_code`: `OK`, `EXPIRING_SOON`, `EXPIRED` |
| `v_stock_mismatch` | Testing |

**Write**

| Procedure | Parameters |
|---|---|
| `sp_create_production` | product_id, planned_qty, scheduled_date, remarks, user_id, OUT production_id |
| `sp_start_production` | production_id, user_id |
| `sp_record_output` | production_id, good_qty, rejected_qty, user_id |
| `sp_complete_production` | production_id, user_id |
| `sp_cancel_production` | production_id, reason, user_id |
| `sp_write_off_stock` | lot_id, quantity, reason, user_id |
| `sp_receive_stock` | item_id, type_code (`OPENING`, `PURCHASE_IN`, `ADJUST_IN`), quantity, expiry_date, remarks, user_id, OUT lot_id |
| `sp_record_login` | username, success (1 or 0) |

- Each procedure has its own transaction. Do not call one inside another transaction.
- For the live preview, call `fn_material_needed(per_batch, yield, pieces, decimals)`. Do not repeat the formula in VB.

**Errors**

| From the database | App does |
|---|---|
| SQLSTATE `45000` | Shows the message as it is. It was written for the user |
| Error 1213 or 1205 (lock) | Tries once more, then asks the user to try again |
| Cannot connect, or anything else | Writes details to a log file, shows the "Cannot save or load" message from DESIGN.md |

## 8. Data access example

Follow this pattern in every repository. Turn on `Option Strict`.

```vbnet
Imports System
Imports System.Data
Imports System.Threading.Tasks
Imports MySqlConnector

''' <summary>A rule was broken. The message is safe to show to the user.</summary>
Public Class BusinessException
    Inherits Exception
    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
End Class

Public Class ProductionRepository
    Private ReadOnly _connectionString As String

    Public Sub New(connectionString As String)
        _connectionString = connectionString
    End Sub

    Public Function CreateAsync(productId As Integer, qty As Decimal, scheduled As Date,
                                remarks As String, userId As Integer) As Task(Of Integer)
        Return RunAsync("sp_create_production",
            Sub(p)
                p.AddWithValue("p_product_id", productId)
                p.AddWithValue("p_planned_qty", qty)
                p.AddWithValue("p_scheduled_date", scheduled.Date)
                p.AddWithValue("p_remarks", remarks)
                p.AddWithValue("p_user_id", userId)
                p.Add(New MySqlParameter("p_production_id", MySqlDbType.Int32) With {.Direction = ParameterDirection.Output})
            End Sub)
    End Function

    Public Function StartAsync(productionId As Integer, userId As Integer) As Task
        Return RunAsync("sp_start_production",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    Public Function CompleteAsync(productionId As Integer, userId As Integer) As Task
        Return RunAsync("sp_complete_production",
            Sub(p)
                p.AddWithValue("p_production_id", productionId)
                p.AddWithValue("p_user_id", userId)
            End Sub)
    End Function

    ''' <summary>Runs one stored procedure. Returns the new id, or 0 if there is none.</summary>
    Private Async Function RunAsync(procedureName As String, addParameters As Action(Of MySqlParameterCollection)) As Task(Of Integer)
        Try
            Using connection As New MySqlConnection(_connectionString)
                Await connection.OpenAsync()
                Using command As New MySqlCommand(procedureName, connection) With {.CommandType = CommandType.StoredProcedure}
                    addParameters(command.Parameters)
                    Await command.ExecuteNonQueryAsync()
                    If Not command.Parameters.Contains("p_production_id") Then Return 0
                    Return Convert.ToInt32(command.Parameters("p_production_id").Value)
                End Using
            End Using
        Catch ex As MySqlException When ex.SqlState = "45000"
            Throw New BusinessException(ex.Message)
        End Try
    End Function
End Class
```

In a page: `Await` the service, disable the button while waiting, and catch `BusinessException` to show its message.

## 9. Web pages in the app

One control, `WebPageView`, hosts both pages. This is its core:

```vbnet
Imports System
Imports System.IO
Imports System.Threading.Tasks
Imports System.Windows.Forms
Imports Microsoft.Web.WebView2.Core
Imports Microsoft.Web.WebView2.WinForms

''' <summary>Shows one local web page and passes JSON messages both ways.</summary>
Public Class WebPageView
    Inherits UserControl

    Private Const HostName As String = "bakeshop.example"
    Private ReadOnly _browser As New WebView2 With {.Dock = DockStyle.Fill}

    ''' <summary>A JSON message from the page.</summary>
    Public Event MessageReceived(json As String)

    Public Sub New()
        Controls.Add(_browser)
    End Sub

    Public Async Function OpenAsync(page As String) As Task
        Dim userData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Bakeshop", "WebView2")
        Dim webFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Web")

        ' Throws WebView2RuntimeNotFoundException if the runtime is not installed.
        Dim environmentInfo = Await CoreWebView2Environment.CreateAsync(Nothing, userData)
        Await _browser.EnsureCoreWebView2Async(environmentInfo)

        With _browser.CoreWebView2
            .Settings.AreDefaultContextMenusEnabled = False
            .Settings.AreDevToolsEnabled = False
            .Settings.AreBrowserAcceleratorKeysEnabled = False
            .Settings.IsStatusBarEnabled = False
            .Settings.IsZoomControlEnabled = False
            .Settings.IsPasswordAutosaveEnabled = False
            .Settings.IsGeneralAutofillEnabled = False
            .SetVirtualHostNameToFolderMapping(HostName, webFolder, CoreWebView2HostResourceAccessKind.Deny)
        End With

        AddHandler _browser.CoreWebView2.NavigationStarting, Sub(s, e) e.Cancel = Not IsOwnPage(e.Uri)
        AddHandler _browser.CoreWebView2.NewWindowRequested, Sub(s, e) e.Handled = True
        AddHandler _browser.CoreWebView2.WebMessageReceived,
            Sub(s, e)
                If IsOwnPage(e.Source) Then RaiseEvent MessageReceived(e.WebMessageAsJson)
            End Sub

        _browser.CoreWebView2.Navigate($"https://{HostName}/{page}")
    End Function

    Public Sub Send(json As String)
        _browser.CoreWebView2.PostWebMessageAsJson(json)
    End Sub

    Private Shared Function IsOwnPage(address As String) As Boolean
        Dim uri As Uri = Nothing
        Return Uri.TryCreate(address, UriKind.Absolute, uri) AndAlso uri.Scheme = "https" AndAlso uri.Host = HostName
    End Function
End Class
```

Copy the pages next to the program by adding this to the project file:

```xml
<ItemGroup>
  <None Update="Web\**" CopyToOutputDirectory="PreserveNewest" />
</ItemGroup>
```

**Messages**

| From | Message | When |
|---|---|---|
| Page | `{ "type": "ready" }` | The page has loaded |
| App | `{ "type": "init", "username": "maria" }` | Answer to ready. Username only if remembered |
| Page | `{ "type": "login", "username": "", "password": "", "remember": true }` | Sign in pressed |
| App | `{ "type": "loginResult", "ok": true, "name": "Maria" }` | Signed in |
| App | `{ "type": "loginResult", "ok": false, "reason": "wrong" }` | Reasons: `wrong`, `locked` with `secondsLeft`, `error` |
| Page | `{ "type": "loginDone" }` | The welcome animation ended; open the main window |
| App | `{ "type": "dashboard", "data": { } }` | On open and on every refresh |
| Page | `{ "type": "open", "page": "productions", "id": 12 }` | User clicked something |
| Page | `{ "type": "refresh" }` | F5 pressed while the page has focus |

**Rules**
- Each page is plain HTML, CSS and JavaScript. No framework, no build step, nothing loaded from the internet.
- Add a Content-Security-Policy that allows only the page's own files.
- Put text from the database into the page with `textContent`, never `innerHTML`.
- Never log the message of type `login`. Clear the password box after every try.
- If the WebView2 Runtime is missing, show a normal window that says so, with a button to get it from Microsoft.

## 10. Sign-in and security

- Look up the user by username with a parameter, check `is_active`, then `BCrypt.Net.BCrypt.Verify(password, hash)`.
- Wrong username and wrong password show the same message and take about the same time.
- Check the lock before checking the password. Record every try with `sp_record_login`.
- The app signs in to MySQL as `bakeshop_app`. That login can read and call procedures. It cannot change a table directly.
- Never join user input into SQL text. Always use parameters.
- Do not commit real passwords. Keep `App.config` with real values out of Git.

| Role | View | Create, start, record, complete, cancel |
|---|---|---|
| Administrator | Yes | Yes |
| Production Staff | Yes | Yes |
| Viewer | Yes | No |

Roles are checked in the service, not only by hiding buttons. The database does not check roles.

## 11. Set up, reset, back up

**Set up:** start MySQL in XAMPP, open phpMyAdmin, choose Import, and run `01_schema.sql` to `04_app_user.sql` in order.

**Test the database:** this deletes and rebuilds `bakeshop_test`, runs `05_check.sql`, then makes two connections complete the same production at the same moment. It never touches `bakeshop_db`. The results stay in `bakeshop_test.check_results`.

```text
powershell -ExecutionPolicy Bypass -File database\run_tests.ps1
```

**Connection string**

```text
Server=127.0.0.1;Port=3306;Database=bakeshop_db;User ID=bakeshop_app;Password=change_this_password;
```

If sign-in fails with `127.0.0.1`, use `Server=localhost`, because the login is created for `localhost`.

**Reset to fresh sample data (test computers only, deletes everything):** `DROP DATABASE bakeshop_db;` then import `01` to `03`.

**Back up:** `--routines` is needed, or the stored procedures are left out.

```text
C:\xampp\mysql\bin\mysqldump.exe -u root --routines --triggers bakeshop_db > backup.sql
```

**More than one computer:** keep MySQL on one computer, open port 3306 to the shop network only, and create `bakeshop_app` for that network's addresses with a strong password.

## 12. Working with other modules

The other modules belong to other teams. This project only prepares the connection.

- Other modules never write to stock tables. They call `sp_receive_stock` to add stock. Stock going out also needs a procedure, agreed with that team when it is needed.
- They may read any view.
- Until they connect, stock comes in through the sample data.
- Agree on the shared tables in section 4 before anyone makes their own copy.
