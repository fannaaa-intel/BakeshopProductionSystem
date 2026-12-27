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
  TB --> TR["Triggers keep item_stock correct"]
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
  database/            01 to 05, import in order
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

## 4. Database today

This is version 1, in `database/`. It works and was tested on MariaDB 10.11. Phase 1 upgrades it as described in section 5, then updates this section to match.

```mermaid
erDiagram
  roles ||--o{ users : has
  units ||--o{ items : measures
  items ||--|| item_stock : "balance of"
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
  items ||--o{ stock_movements : moves
  movement_types ||--o{ stock_movements : classifies
  users ||--o{ stock_movements : "moved by"
```

| Table | One row is | Owner |
|---|---|---|
| `roles`, `users` | A role; a person who signs in | Shared |
| `units` | A unit and its allowed decimals | Shared |
| `items` | A raw material or a finished product | Shared |
| `item_stock` | The current balance of one item | Shared |
| `movement_types` | A reason stock moves, in or out | Shared |
| `stock_movements` | One stock change. Never edited or deleted | Shared |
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
| 3NF | An order does not store its product (it comes from the BOM), its totals (from outputs) or its dates (from history). `PRD-000006` is built from the ID |

**Two exceptions, on purpose**

| Stored value | Could be worked out from | Why it is kept | What keeps it correct |
|---|---|---|---|
| `item_stock.qty_on_hand` | Sum of `stock_movements` | A row must exist to lock, so two people cannot use the same flour | Changed only by a trigger; `v_stock_mismatch` must be empty |
| `production_orders.status_id` | Latest history row | Fast filtering, and a row to lock | Changed only by the stored procedures |

`boms.active_product_id` is a generated column. It lets the database allow only one active recipe per product.

## 5. Database upgrade (Phase 1)

Edit the existing scripts. There is no live data yet, so no migration script is needed.

### Expiry by lot

A lot is one delivery or one bake of an item, with its own expiry date.

| Change | Detail |
|---|---|
| `items` | Add `shelf_life_days` (days from baking to expiry; required for finished products) and `image_file` |
| New `stock_lots` | `lot_id`, `item_id`, `received_date`, `expiry_date` (NULL = does not expire), `qty_on_hand` with CHECK not below zero |
| `item_stock` | Remove. An item's stock is the sum of its lots |
| `stock_movements` | Replace `item_id` with `lot_id`. The item is known through the lot, which keeps 3NF |
| Trigger on `stock_movements` | Updates `stock_lots.qty_on_hand` instead of `item_stock` |

`stock_lots.qty_on_hand` takes the place of `item_stock` as the stored balance: it exists so a row can be locked, only the trigger changes it, and `v_stock_mismatch` checks it.

**Rules**

| # | Rule |
|---|---|
| E1 | Use the lot that expires first. Lots with no expiry date go last |
| E2 | A lot is expired when `expiry_date` is before today. It can still be used on the date itself |
| E3 | Available = unexpired stock minus materials set aside. Never below zero |
| E4 | When completing, a lot counts as usable if it was not expired on the day the production started, so work past midnight is not blocked |
| E5 | Finished goods lot: expiry = completion date + `shelf_life_days` |
| E6 | "Expiring soon" = within 7 days for materials, within 1 day for finished products |
| E7 | One material may come from several lots, giving several movement rows |

**New and changed procedures**

| Procedure | Does |
|---|---|
| `sp_receive_stock` | Creates a lot and its movement. For opening stock, purchases and adjustments in. Used by sample data and by other modules |
| `sp_write_off_stock` | Takes a quantity out of one lot as spoiled or expired. Reason required |
| `sp_complete_production` | Uses lots by rules E1, E4, E7 and creates the finished goods lot |
| `sp_start_production` | Checks availability by rule E3 |

**New view:** `v_stock_lots` with lot number, item, on hand, expiry date, days left and state (OK, Expiring soon, Expired). Add lot and expiry to `v_stock_movements`.

**Watch out for**

1. MySQL refuses `INSERT INTO stock_movements SELECT ... FROM stock_lots`, because the trigger updates `stock_lots` (error 1442). Choose the lots into a temporary table first, then insert from that.
2. Lock the lots with `SELECT ... FOR UPDATE` before any normal read in the transaction. A normal read first would fix an old view of the stock.
3. The unique key that blocked double deduction must now include the lot, so it no longer proves a production ran once. `uq_history_once` on `production_status_history` does. Keep it.
4. Window functions work in MariaDB 10.4 and make the "expires first" split simple: compare a running total of the lots with the quantity needed.
5. Keep `fn_material_needed` as the only formula.

### Sign-in protection

| Change | Detail |
|---|---|
| New `login_attempts` | Username typed, success or not, time |
| New `sp_record_login` | Adds one row. The app login cannot write to tables directly |
| Rule | 5 failures in a row within 15 minutes lock that username until 15 minutes after the last one. A success clears it |

### Sample data

- 6 to 8 products a Philippine neighbourhood bakery really sells, such as pandesal, ensaymada, Spanish bread, pan de coco and mamon.
- Recipes per batch, based on published recipes and scaled to bakery size. Write quantities only, never copied instructions.
- Shelf life from food-safety or baking sources.
- One photo per product, only public domain or Creative Commons, about 600 px, saved in `src/BakeshopProduction/Images/`.
- `database/SOURCES.md` lists the source of every recipe, shelf life and photo, with photographer and licence.
- Dates are relative to the day of import, so there is always something in progress, something expiring soon and something expired.
- Enough variety to fill every row of PLAN.md section 5.

## 6. Rules

Rules in version 1. Phase 1 adds E1 to E7 above.

| # | Rule | Enforced by |
|---|---|---|
| B1 | Completing deducts, adds and closes together, or does nothing | Transaction in `sp_complete_production` |
| B2 | A production is completed once | Row lock, status check, unique key on `stock_movements` |
| B3 | Stock never goes below zero | CHECK on `item_stock` |
| B4 | Material needed = pieces x per batch / batch yield, rounded up to the unit | `fn_material_needed` |
| B5 | Good and rejected pieces both use materials; only good pieces go to stock | `sp_complete_production` |
| B6 | Available = on hand minus materials set aside for productions in progress | `v_item_stock` |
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
| `v_item_stock` | Complete production, stock checks |
| `v_stock_movements` | Stock movements |
| `v_stock_lots` (Phase 1) | Stock and expiry, Dashboard |
| `v_stock_mismatch` | Testing |

**Write**

| Procedure | Parameters |
|---|---|
| `sp_create_production` | product_id, planned_qty, scheduled_date, remarks, user_id, OUT production_id |
| `sp_start_production` | production_id, user_id |
| `sp_record_output` | production_id, good_qty, rejected_qty, user_id |
| `sp_complete_production` | production_id, user_id |
| `sp_cancel_production` | production_id, reason, user_id |
| `sp_write_off_stock` (Phase 1) | lot_id, quantity, reason, user_id |
| `sp_record_login` (Phase 1) | username, success |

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

**Set up:** start MySQL in XAMPP, open phpMyAdmin, choose Import, and run `01_schema.sql` to `04_app_user.sql` in order. On a test computer, also run `05_check.sql`.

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

- Other modules never write to stock tables. After Phase 1 they call `sp_receive_stock` to add stock. Stock going out also needs a procedure, agreed with that team when it is needed.
- They may read any view.
- Until they connect, stock comes in through the sample data.
- Agree on the shared tables in section 4 before anyone makes their own copy.
