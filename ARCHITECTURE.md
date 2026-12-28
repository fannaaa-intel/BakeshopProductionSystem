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
  INSTALL.md  USER_GUIDE.md
  database/            The source scripts: 01, 02, 03 (sample), 06, 07 (sample), 04, in this order. 05 and run_tests.ps1 are for testing. SOURCES.md
                       2026-12-28/ (the same, ready to import), made by make_release.ps1
                       client_data_template.sql (instead of 03), set_password.ps1, backup.ps1, test_restore.ps1
  design/              Blueberry prototype and pictures
  src/
    BakeshopProduction.sln
    BakeshopProduction/
      App.config       Connection string, lock time, backup folders
      Theme/           Theme.vb (colours, fonts, sizes), Icons.vb, Draw.vb, Photos.vb
      Controls/        Buttons, tables, panels, text, date and drop-down boxes, filters, side details, tray, steps, side menu, logo, toast, WebPageView
      Web/             shared/theme.css, login/, dashboard/
      Images/          Product photos and the logos (`logo-*.png`). The icon of the app is `app.ico`, beside the project file
      AppSession.vb    Which window is open: login or main
      Forms/           AppForm (window without title bar), LoginForm, MainForm. AppDialog and ActionDialog are the bases of the small windows: RecordOutput, Complete, Cancel, WriteOff, NewOrder, Item, ReceiveStock, User, Ask, Tell, About, WebPageProblem
      Pages/           AppPage and ListPage (bases), DashboardPage, ProductionsPage, NewProductionPage, OrdersPage, IngredientsPage, StockPage, StockMovementsPage, ProductsPage, BomPage, ReportsPage, UsersPage, CompanyPage, SystemLogPage, BackupPage
      Services/        AppServices (all services for the signed-in person), Auth, Dashboard, Production, Bom, Stock, Order, Item, Report, Settings and BackupService, AppErrors, AppLog, AppSettings, UserSettings, Display, IdleWatch
      Data/            Database, BusinessException, one repository per subject, BackupTool (runs mysqldump and mysql)
      Models/          Plain classes, one per view
      Gallery/         Control gallery, only in test (Debug) builds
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
  customers ||--o{ customer_orders : places
  items ||--o{ customer_orders : "ordered as"
  order_statuses ||--o{ customer_orders : "current state"
  customer_orders ||--|{ customer_order_history : logs
  customer_orders |o--o{ production_orders : "made for"
  stock_lots ||--o{ stock_movements : moves
  movement_types ||--o{ stock_movements : classifies
  users ||--o{ stock_movements : "moved by"
```

| Table | One row is | Owner |
|---|---|---|
| `roles`, `users` | A role; a person who signs in | Shared |
| `login_attempts` | One sign-in try: username as typed, right or wrong, time | Shared |
| `units` | A unit and its allowed decimals | Shared |
| `items` | A raw material or a finished product, with its shelf life, price and photo file | Shared |
| `stock_lots` | One delivery or one bake of an item, with its expiry date and what is left | Shared |
| `movement_types` | A reason stock moves, in or out | Shared |
| `stock_movements` | One stock change of one lot. Never edited or deleted | Shared |
| `boms` | One version of a product's recipe, with its batch yield | Production |
| `bom_items` | One material in a recipe, per batch | Production |
| `production_statuses` | Planned, In progress, Completed, Cancelled | Production |
| `production_orders` | One production. `order_id` is empty for planned production, or the customer order it is for | Production |
| `production_status_history` | One status change: who and when | Production |
| `production_outputs` | One count of good and rejected pieces | Production |
| `customers` | One customer: name and contact number | Orders |
| `order_statuses` | Pending, Confirmed, Completed, Cancelled | Orders |
| `customer_orders` | One order of one product, with the price on that day | Orders |
| `customer_order_history` | One status change of an order: who and when | Orders |
| `company_info` | The shop's name and address. Always exactly one row | Settings |
| `activity_log` | One change to lists, users, company or backups: who and when | Settings |

### Normalization

The design is in third normal form (3NF): each fact is stored once, in the table it belongs to.

| Form | How it is met |
|---|---|
| 1NF | One value per column. Materials are rows in `bom_items`, not `material1`, `material2` |
| 2NF | In `bom_items`, the quantity depends on both the recipe and the material. The material's name and unit stay in `items` |
| 3NF | An order does not store its product (it comes from the BOM), its totals (from outputs) or its dates (from history). A movement does not store its item (it comes from the lot). `PRD-000006`, `LOT-000006` and `ORD-000006` are built from the ID. The type of a production comes from `order_id` |

`customer_orders.unit_price` is not a copy of `items.unit_price`: it is the price on the day of the order, and must not change later.

**Three exceptions, on purpose**

| Stored value | Could be worked out from | Why it is kept | What keeps it correct |
|---|---|---|---|
| `stock_lots.qty_on_hand` | Sum of `stock_movements` | A row must exist to lock, so two people cannot use the same flour | Changed only by a trigger; `v_stock_mismatch` must be empty |
| `production_orders.status_id` | Latest history row | Fast filtering, and a row to lock | Changed only by the stored procedures |
| `customer_orders.status_id` | Latest history row | The same | The same |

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
| E9 | Spoiled or expired stock can be written off even if a production has set it aside. A reason is required | `sp_write_off_stock`, `sp_stock_out` |
| E10 | Stock out by item takes the lot that expires first, expired lots before all others | `sp_stock_out` |
| E11 | A corrected count: less goes out like E10, more is added to the good lot that expires first. A new lot is never made, because its date would be a guess. A count that is older than the last change is refused | `sp_correct_count` |

**Keep in mind when changing the procedures**

1. `INSERT INTO stock_movements SELECT ... FROM stock_lots` is refused (error 1442), because the trigger updates `stock_lots`. `sp_complete_production`, `sp_complete_order`, `sp_stock_out` and `sp_correct_count` choose the lots into a temporary table first.
2. Lock the lots with `SELECT ... FOR UPDATE` before any normal read in the transaction. A normal read first would fix an old view of the stock.
3. Start and complete lock the lots in the same order (`STRAIGHT_JOIN`, by material), to avoid deadlocks.
4. `uq_history_once` on `production_status_history` proves that a production completed only once. The unique key on `stock_movements` includes the lot, so it does not prove that. Keep both.
5. `fn_material_needed` is the only formula for materials.
6. Every script starts with `SET NAMES utf8mb4` and a strict `sql_mode`. Procedures remember both. Without them, a procedure can fail when the script is imported from the command line, and MariaDB can cut values that are too long without a warning.

### Sign-in protection

`login_attempts` gets one row for each try, through `sp_record_login`. The app login cannot write to tables directly.

The rule for the lock is in section 10.

### Sample data

- Six products: pandesal, ensaymada, Spanish bread, pan de coco, monay and mamon. Recipes, shelf life and photos are listed with their sources in `database/SOURCES.md`.
- Photos are 600 x 600 px in `src/BakeshopProduction/Images/`. `items.image_file` holds the file name.
- Dates count from the day of import, so there is always something in progress, expiring soon and expired. Import again to freshen them.
- "Sold" movements of the days before are written directly by the seed. Prices and customer orders come from `07_client_revision_seed.sql`.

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

Rules for orders and lists, since version 1.1.0:

| # | Rule | Enforced by |
|---|---|---|
| O1 | An order needs a customer, a product with a price, and a due date that is not in the past | `sp_create_order` |
| O2 | Planning a production for an order also confirms it. One open production per order | `sp_create_order_production` |
| O3 | Completing an order takes the products out of stock and closes the order together, or does nothing. What expires first goes first; expired products are never given out | `sp_complete_order` |
| O4 | An order is completed once | Row lock, status check, unique key `uq_order_history_once` |
| O5 | While its production is planned or in progress, an order cannot be completed or cancelled. Cancelling needs a reason | `sp_complete_order`, `sp_cancel_order` |
| O6 | An item with stock, open work or a place in a recipe in use cannot be removed. One with history is only taken out of use | `sp_remove_item` |
| O7 | The unit of an item that was used cannot change | `sp_save_item` |
| O8 | Nobody can switch off their own account, and one active administrator always stays | `sp_save_user` |

```mermaid
stateDiagram-v2
  [*] --> Planned: create
  Planned --> InProgress: start, materials available
  Planned --> Cancelled: cancel with a reason
  InProgress --> InProgress: record output
  InProgress --> Completed: complete, stock updated
  InProgress --> Cancelled: only if nothing was recorded
```

```mermaid
stateDiagram-v2
  [*] --> Pending: new order
  Pending --> Confirmed: confirm, or plan its production
  Confirmed --> Completed: complete, stock updated
  Pending --> Cancelled: cancel with a reason
  Confirmed --> Cancelled: cancel with a reason, no open production
```

## 7. What the app calls

**Read**

| View | Used by |
|---|---|
| `v_production_orders` | Productions list and details |
| `v_bom_details` | Bill of materials, New production |
| `v_item_stock` | Ingredients, Products, Complete production, stock checks. On hand includes expired stock, shown in `qty_expired` |
| `v_stock_movements` | Stock movements |
| `v_stock_lots` | Stock and expiry, Dashboard. Lots with nothing left are hidden. `state_code`: `OK`, `EXPIRING_SOON`, `EXPIRED` |
| `v_customer_orders` | Orders, New production, Reports. `can_produce` is 1 if the order is open, nothing is being made for it, and stock is short |
| `v_production_types` | Productions list, Dashboard, Reports: planned or order-based, and which order |
| `v_system_log` | System logs: sign-ins, productions, orders, stock and settings together |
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
| `sp_stock_out` | item_id, quantity, reason, user_id |
| `sp_correct_count` | item_id, seen (the stock on the screen while counting), counted, reason, user_id |
| `sp_receive_stock` | item_id, type_code (`OPENING`, `PURCHASE_IN` for ingredients, `ADJUST_IN` for products), quantity, expiry_date, remarks, user_id, OUT lot_id |
| `sp_record_login` | username, success (1 or 0) |
| `sp_create_order` | customer_name, contact_no, product_id, quantity, due_date, remarks, user_id, OUT order_id |
| `sp_confirm_order` | order_id, user_id |
| `sp_create_order_production` | order_id, planned_qty, scheduled_date, remarks, user_id, OUT production_id |
| `sp_complete_order` | order_id, user_id |
| `sp_cancel_order` | order_id, reason, user_id |
| `sp_save_item` | item_id (NULL = new), item_type, item_name, unit_id, reorder_level, shelf_life_days, unit_price, user_id, OUT saved_id |
| `sp_remove_item` | item_id, user_id, OUT was_deleted |
| `sp_use_item_again` | item_id, user_id |
| `sp_save_user` | target_id (NULL = new), username, full_name, role_id, is_active, password_hash (NULL = keep), user_id, OUT saved_id |
| `sp_save_company` | shop_name, address, contact_no, email, user_id |
| `sp_log_activity` | action, detail, user_id |

- Each procedure has its own transaction. Do not call one inside another transaction.
- For the live preview, call `fn_material_needed(per_batch, yield, pieces, decimals)`. Do not repeat the formula in VB.

**Errors**

| From the database | App does |
|---|---|
| SQLSTATE `45000` | Shows the message as it is. It was written for the user |
| Error 1213 or 1205 (lock) | Tries once more, then asks the user to try again |
| Cannot connect, or anything else | Writes details to a log file, shows the "Cannot save or load" message from DESIGN.md |

## 8. Data access

Proven in Phase 2 with the real libraries. The real code is the example: `Data/Database.vb` and `Data/ProductionRepository.vb`.

- `Database.QueryAsync` reads a view and turns each row into a model.
- `Database.CallAsync` runs one stored procedure and returns its OUT value.
- Both open and close their own connection. If the database stops the call because two people locked the same stock (errors 1213 and 1205), they try once more. This is safe because each procedure is all or nothing.
- An error with SQLSTATE 45000 becomes a `BusinessException`.

A new repository looks like this:

```vbnet
Public Function StartAsync(productionId As Integer, userId As Integer) As Task
    Return _database.CallAsync("sp_start_production",
        Sub(p)
            p.AddWithValue("p_production_id", productionId)
            p.AddWithValue("p_user_id", userId)
        End Sub)
End Function
```

In a page: `Await` the service, set `Working = True` on the button while waiting, and pass any error to `AppErrors.Show`.

**Errors and log.** `AppErrors` is the only place that decides what the user reads. A `BusinessException` is shown as it is. Everything else is written to the log, and the user reads "This did not work. Nothing was changed. Try again, or ask your administrator." The log is in `%LocalAppData%\Bakeshop\Logs`, one file a day, kept for 30 days. Passwords are removed before writing.

**Pages.** Every page inherits `AppPage`. `MainForm` calls `RefreshAsync` on the open page when it opens, after a change, every 30 seconds, when the window comes back from the taskbar and with F5. The 30 seconds count from the end of a reading. After a failure it is 5 seconds. The timer never asks while a reading still runs, or a slow server would keep the app reading without end. `RefreshSign` in the top bar shows it. A page only writes `LoadAsync`, and calls `TellDataChanged` after it saved something. `AppGrid.SetRows` keeps the selected row and the scroll place, and lights up what changed. It also sorts by the clicked header: `SortKey` reads numbers and dates back from the finished words. `SortBy` names another property to sort by, and `CanSort = False` is for a table that shows only the newest rows.

## 9. Web pages in the app

One control, `WebPageView`, hosts both pages. Proven in Phase 3 with the real WebView2; the real code is `Controls/WebPageView.vb`.

- `OpenAsync("login/index.html")` opens a page from the `Web` folder, under the made-up address `https://bakeshop.example`. Photos come from the `Images` folder as `https://photos.bakeshop.example`. Any other address, new window or permission is refused.
- The browser stays hidden until the page sends `ready`. Then call `Reveal`. This avoids a white flash.
- `Send` passes a JSON message to the page. `MessageReceived` brings one back.
- The browser keeps its own files in `%LocalAppData%\Bakeshop\WebView2`.

**Messages**

| From | Message | When |
|---|---|---|
| Page | `{ "type": "ready" }` | The page has loaded |
| App | `{ "type": "init", "username": "maria", "remember": true, "locked": false, "capsLock": false }` | Answer to ready, for the login. `locked` after the idle lock |
| App | `{ "type": "init", "name": "Maria Santos", "canEdit": true }` | Answer to ready, for the dashboard |
| Page | `{ "type": "covered" }` | The white welcome has reached the window buttons; they turn white |
| Page | `{ "type": "login", "username": "", "password": "", "remember": true }` | Sign in pressed |
| App | `{ "type": "loginResult", "ok": true, "name": "Maria Santos", "role": "Production Staff" }` | Signed in |
| App | `{ "type": "loginResult", "ok": false, "reason": "wrong" }` | Reasons: `wrong`, `locked` with `secondsLeft`, `error` |
| Page | `{ "type": "loginDone" }` | The welcome animation ended; open the main window |
| App | `{ "type": "dashboard", "data": { } }` | On open and on every refresh |
| Page | `{ "type": "open", "page": "production", "id": 12 }` | User clicked something. `page` is a production, a lot, an item, New production or a list; the names are in `DashboardPage.ReadRequest` |
| Page | `{ "type": "find" }` | Ctrl+F pressed while the page has focus |
| App | `{ "type": "refreshFailed" }` | The numbers could not be read; the page keeps the old ones and says so |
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
- Five wrong tries in a row within 24 hours lock the username for 15 minutes, counted from the fifth. Tries during the lock are recorded, but do not make it longer. A correct sign-in starts the count again. Unknown usernames lock too, so nobody can find out which ones exist.
- The time of the lock comes from the database clock.
- "Remember my username" saves only the username, in `%LocalAppData%\Bakeshop\settings.json`.
- After 15 minutes without mouse or keyboard the app goes back to the login (`LockAfterMinutes` in `App.config`). The same person comes back to the same page; another person starts at the dashboard.
- The app signs in to MySQL as `bakeshop_app`. That login can read and call procedures. It cannot change a table directly.
- Never join user input into SQL text. Always use parameters.
- Do not commit real passwords. Keep `App.config` with real values out of Git.

| Role | View | Productions, orders, receive and write off stock | Ingredients, products, prices | Settings |
|---|---|---|---|---|
| Administrator | Yes | Yes | Yes | Yes |
| Production Staff | Yes | Yes | No | No, also not to look |
| Viewer | Yes | No | No | No, also not to look |

Roles are checked in the service, not only by hiding buttons. The database does not check roles.

## 11. Set up, reset, back up

**Set up:** start MySQL in XAMPP, open phpMyAdmin, choose Import, and run `1_schema.sql` and `2_seed.sql` from the newest dated folder, then `04_app_user.sql`.

**The scripts.** The numbered scripts in `database/` are the source. `make_release.ps1` joins them into a folder with the date as its name. Never edit a dated file by hand.

| File in `database/2026-12-28/` | Made from | For |
|---|---|---|
| `1_schema.sql` | 01, 02, 06, 08 | A new database |
| `2_seed.sql` | 03, 07 | Its sample data |
| `3_migration.sql` | 06 | A database from before version 1.1.0. It only adds; the data stays |
| `4_migration_seed.sql` | 07 | Sample prices and orders for that same older sample database |
| `5_migration_1.2.sql` | 08 | A database from before version 1.2.0. It only adds stock management; the data stays |
| `6_client_products.sql` | 09 | The client's shop name, products, prices and photos, on top of the sample data. The recipes, shelf life and low-stock levels in it are samples |

Import a migration once, after a backup.

```text
powershell -ExecutionPolicy Bypass -File database\make_release.ps1
```

**Test the database:** this deletes and rebuilds `bakeshop_test`, runs `05_check.sql`, then makes two connections complete the same production, complete the same order, and take out the same last pieces, at the same moment. All 112 checks must say PASS. It never touches `bakeshop_db`. The results stay in `bakeshop_test.check_results`. You may delete `bakeshop_test` at any time: the next run makes it again. Add `-Folder 2026-12-28` to test a dated folder instead of the numbered scripts.

```text
powershell -ExecutionPolicy Bypass -File database\run_tests.ps1
```

**Connection string**

```text
Server=127.0.0.1;Port=3306;Database=bakeshop_db;User ID=bakeshop_app;Password=change_this_password;
```

If sign-in fails with `127.0.0.1`, use `Server=localhost`, because the login is created for `localhost`.

**Users and passwords:** Settings, Users in the app. For the first administrator, or a forgotten administrator password, `database/set_password.ps1` adds a user or changes a password. It asks for the password on screen and saves only the BCrypt hash.

**Reset to fresh sample data (test computers only, deletes everything):** `DROP DATABASE bakeshop_db;` then import `1_schema.sql` and `2_seed.sql` from the dated folder.

**Back up:** `database/backup.ps1` writes one file with the tables, stored procedures and triggers, checks that it is complete, and keeps 30 days. `-InstallDaily` runs it every day. `database/test_restore.ps1` proves a file: it loads it into `bakeshop_restore_test`, compares every table, and removes that database. See `INSTALL.md`.

**Backup and restore in the app** (Settings, administrators only): `BackupTool` runs the same `mysqldump`, with the same folder and file names. A restore first loads the file into `bakeshop_db_trial`, checks that it fits this version and that its stock is right, and removes that database. Then it saves the data of now in a new backup, loads the file, and the user signs in again. `bakeshop_app` may not do this, so these programs sign in as `root`, or with the file in `BackupLoginFile`.

| Key in `App.config` | If it is empty |
|---|---|
| `MySqlBinFolder` | `C:\xampp\mysql\bin` |
| `BackupFolder` | `C:\BakeshopBackup` |
| `BackupLoginFile` | `root` without a password |

**The shop's own data:** a filled-in copy of `database/client_data_template.sql` takes the place of the sample data, after `1_schema.sql`. Prices are typed in the app. Opening stock goes in through `sp_receive_stock`. It stops with a message if a code or unit is wrong.

**More than one computer:** keep MySQL on one computer, open port 3306 to the shop network only, and create `bakeshop_app` for that network's addresses with a strong password.

## 12. Working with other modules

The other modules belong to other teams. This project only prepares the connection.

- Other modules never write to stock tables. They call `sp_receive_stock` to add stock. Stock going out also needs a procedure, agreed with that team when it is needed.
- They may read any view.
- Until they connect, stock comes in with Receive stock on the Ingredients page, and finished products go out when an order is completed.
- Agree on the shared tables in section 4 before anyone makes their own copy.
