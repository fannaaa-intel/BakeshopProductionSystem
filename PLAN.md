# PLAN: Bakeshop Production Management System

**Goal:** record the production of finished goods from available raw materials, and keep stock correct on both sides.

**Level:** a modern, enterprise-level desktop system that a new staff member can use on day one.

**Stack:** VB.NET Windows Forms, WebView2 for the web login and dashboard, MySQL through XAMPP

**Read with:** [DESIGN.md](DESIGN.md) for how it looks, [ARCHITECTURE.md](ARCHITECTURE.md) for how it works, [PROMPTS.md](PROMPTS.md) for the prompt of each phase

---

## 1. Status

| Phase | Name | State |
|---|---|---|
| 0 | Client decisions | **Done.** Theme: Blueberry |
| 1 | Database upgrade | **Done** |
| 2 | Foundation | **Done** |
| 3 | Web login | **Done** |
| 4 | Main window and dashboard | **Done** |
| 5 | Bill of materials | **Done** |
| 6 | Create and monitor | **Done** |
| 7 | Record output | **Done** |
| 8 | Complete and check stock | **Done** |
| 9 | Test, harden, hand over | **Built and tested.** Waits for: new passwords, the client's own data, client's signature |
| 10 | Client revision: orders, products, reports, settings, modern look | **Done**, version 1.1.0. Waits for: the client's look at it |
| 11 | Stock management and the client's products | **Done**, version 1.2.0. Waits for: the client's own recipes, shelf life and low-stock levels |
| 12 | Logos of the shop and the system | **Done**, version 1.3.0 |
| 13 | Automatic refresh with a sign, and a finer look | **Done**, version 1.4.4. Waits for: your look at it |

**Already in the folder:** the database with stock by lot, expiry dates and sample data (`database/`), the product photos, the newest database in one dated folder (`database/2026-12-28/`), and a clickable reference for the main screens (`design/prototype.html`). The app itself is in `src/`, with every screen of R1 to R8. R9 to R13 are added in Phase 10.

## 2. Requirements

| # | Requirement | Screen | Phase | Done when |
|---|---|---|---|---|
| R1 | View the Bill of Materials (BOM) | Bill of materials | 5 | Staff pick a product and see each material, quantity per batch, stock and how many pieces they can make |
| R2 | Create production records | New production | 6 | A saved record appears as Planned with its own number |
| R3 | Record finished products and quantities | Record output | 7 | Good and rejected pieces are saved, more than once per production if needed |
| R4 | Monitor production status | Dashboard, Productions | 4, 6 | Staff see what is planned, in progress, completed and cancelled, and it updates by itself |
| R5 | Complete production | Complete production | 8 | Staff see what will change, confirm, and the status becomes Completed |
| R6 | Check material deductions and finished goods stock-in | Stock movements | 8 | Each completion shows every material out and the product in |
| R7 | Track expiry dates | Stock and expiry | 1, 8 | Stock that expires first is used first. Expired stock is never used in production |
| R8 | Modern web login | Sign in | 3 | Animated page inside the app, no database status shown |
| R9 | Customer orders and order-based production | Orders, New production, Productions | 10 | An order goes from Pending to Completed. A production can be planned for it. Completing the order takes the products out of stock |
| R10 | Ingredients list | Ingredients | 10 | Staff see what is good, low or out of stock and receive deliveries. An administrator adds, edits and removes ingredients |
| R11 | Products and prices | Products | 10 | Each product shows price, stock and status. An administrator adds, edits and deletes products |
| R12 | Reports | Reports | 10 | Production, product, order and inventory reports for any days, with a summary and a file for Excel |
| R13 | Settings, for administrators | Users, Company information, System logs, Backup and restore | 10 | Users, shop name, records of who did what, and backups are handled inside the app |

| R14 | Stock management | Stock management | 11 | Staff put stock in, take it out with a reason, correct a wrong count, and see the history of one item, for products and ingredients on one page |
| R15 | Logos and shop name | Sign in, side menu, About | 12 | People see at once whose shop it is (CJTEN'S Bakeshop) and which system it is (BakeSync) |
| R16 | Automatic refresh that can be seen | Every page after sign-in | 13 | Turning arrows show that the page is being read, and the time of the last update stands beside them. Nobody has to click anything |

R9 to R13 come from the client's picture that their adviser approved, received on 28 December 2026. The features follow the picture. The theme stays Blueberry. R14, the product names, the prices and the photos came from the client later on the same day.

**The main rule:** completing a production deducts the materials, adds the finished goods and closes the record together. If any part fails, nothing changes.

## 3. Enterprise standards

These apply to every phase.

| Standard | What it means here |
|---|---|
| Live data | Nothing on screen is typed into the code. Every number, name and list comes from the database |
| Stays fresh | Every page refreshes by itself: after each action, every 30 seconds, and when the window comes back from the taskbar. After a failure it tries again every 5 seconds. F5 still works |
| Roles | Administrator, Production Staff, Viewer. Checked in the service, not only by hiding buttons |
| Audit trail | Every status change, count and stock movement keeps who and when |
| Safe sign-in | Hashed passwords, 5 wrong tries lock the user for 15 minutes, the app locks after 15 minutes idle |
| No silent failure | Clear message for the user, full details in a log file |
| Fast | A page shows its first content within 1 second on the shop's computer |
| Usable by keyboard | F5 refresh, Ctrl+N new, Ctrl+S save, Ctrl+F search, Esc close, Enter next box and save |
| Recoverable | Daily backup, and a restore that was tested |
| Traceable work | One Git commit or more per phase, with a version number shown in About |

## 4. Phases

One phase is one sprint. Paste its prompt from [PROMPTS.md](PROMPTS.md), check the demo yourself, then move on.

### Phase 0: Client decisions (done)
- [x] Theme chosen: Blueberry
- [x] Main questions answered (section 7)

### Phase 1: Database upgrade
*Build notes: ARCHITECTURE.md sections 4 to 6.*

- [x] Stock is kept by lot, each with an expiry date
- [x] Completing uses the lot that expires first and skips expired lots
- [x] Finished goods get an expiry date from the product's shelf life
- [x] Expired or spoiled stock can be written off
- [x] Sign-in attempts are recorded, for the lock after 5 wrong tries
- [x] Researched sample data: 6 to 8 real bakery products, their materials and batch recipes
- [x] One free-to-use photo per product, with source and licence in `database/SOURCES.md`
- [x] `05_check.sql` extended for expiry, and every row says PASS
- [x] Section 5 below filled in with the new sample numbers

**Demo:** the check result, all PASS, in phpMyAdmin: database `bakeshop_test`, table `check_results`.

### Phase 2: Foundation
- [x] Solution builds with no errors or warnings
- [x] Folders and layers as in ARCHITECTURE.md
- [x] App connects as `bakeshop_app` and calls one procedure
- [x] `Theme.vb` with the Blueberry colours
- [x] Shared controls: button, table, panel, status pill, progress bar, toast message, status steps
- [x] Error log and one place that turns errors into friendly messages
- [x] A hidden page that shows every control in every state (test builds only)

**Demo:** the control page next to `design/prototype.html`. They match.

### Phase 3: Web login
*Design: DESIGN.md section 5.*

- [x] Login page in HTML, CSS and JavaScript, shown inside the app with WebView2
- [x] Animated bread pattern that reacts to the user, with a quote (replaces the baking tray)
- [x] Greeting by time of day, live clock
- [x] Show or hide password, Caps Lock notice, remember username
- [x] Working, wrong password, locked and welcome states
- [x] Lock after 5 wrong tries, with a live countdown
- [x] No database or connection status anywhere on the page

**Demo:** sign in as each sample user. Try a wrong password 5 times. Unplug the internet: the page still works.

### Phase 4: Main window and dashboard
*Design: DESIGN.md section 6.*

- [x] Main window: side menu with icons, top bar, user menu, page area
- [x] Pages open without flicker, menu matches the role
- [x] Dashboard with live data: today's bakes, four figures, last 7 days, materials to watch, latest activity
- [x] Clicking a dashboard item opens the right page
- [x] Automatic refresh, idle lock, toast messages

**Demo:** change a production in phpMyAdmin with a stored procedure. The dashboard shows it within 30 seconds.

### Phase 5: Bill of materials (R1)
- [x] Product list with photos and search
- [x] Recipe per batch, on hand, available, enough for
- [x] The line that says how many pieces can be made and what runs out first

**Demo:** sample D1 in section 5.

### Phase 6: Create and monitor (R2, R4)
- [x] Productions list with status filters, counts, search and progress
- [x] Details panel with status steps and history
- [x] New production with a material check that updates while typing
- [x] Start production
- [x] Cancel production, with a reason

**Demo:** sample D2. It saves as Planned, and Start is refused with the reason.

### Phase 7: Record output (R3)
- [x] Record output window for good and rejected pieces
- [x] Shows the new total before saving
- [x] List, details and dashboard update right away

**Demo:** sample D3. Stock has not changed.

### Phase 8: Complete and check stock (R5, R6, R7)
- [x] Complete production window: on hand, deduct, after
- [x] Completing updates stock once, even if two people click together
- [x] Stock movements with filters, search, lot and expiry date
- [x] Stock and expiry page: days left, expiring soon, expired
- [x] Write off expired or spoiled stock, with a reason

**Demo:** sample D4. Before and after numbers match section 5.

### Phase 9: Test, harden, hand over
- [x] Every test in section 6 run, with the result written down
- [x] Checked at 1366 x 768 and 1920 x 1080, at 100% and 125% scaling, and by keyboard only. On this computer: the real app at 1366 x 768, 100%. The other three were imitated in a test program
- [ ] Sample passwords and the `bakeshop_app` password changed
- [x] Backup script made, and one backup restored and compared. The daily task itself is switched on at the shop (`INSTALL.md` step 5)
- [x] Release build, with install steps in `INSTALL.md`
- [x] Short staff guide in `USER_GUIDE.md`. Its pictures are added with the shop's own data
- [ ] Client's own products (form: `database/client_data_template.sql`), recipes and opening stock loaded
- [ ] Client signs off

### Phase 10: Client revision (R9 to R13)
*Build notes: ARCHITECTURE.md sections 4, 6 and 7. Design: DESIGN.md sections 4 and 6.*

- [x] Database: migration `06_client_revision.sql` that keeps the existing data, sample orders and prices in `07`, new checks all PASS
- [x] Dated folder `database/2026-12-28/` with the newest schema, seed and migration
- [x] The new parts added to `bakeshop_db` without a reset. `v_stock_mismatch` is empty
- [x] Side menu in groups. Settings only for administrators
- [x] Dashboard: produced today, pending orders, low stock, revenue today, planned against order-based chart, recent production
- [x] Orders: new, confirm, plan production, complete, cancel
- [x] New production, planned or for an order, with Start production and View recipe
- [x] Productions list with type, from and to
- [x] Ingredients: all, low, out of stock; receive stock; add, edit, remove
- [x] Products: price, stock, status; add, edit, delete
- [x] Reports: production, product, order, inventory, with Export to Excel
- [x] Settings: users, company information, system logs, backup and restore
- [x] Modern look on every screen, like the web pages: page heading, cards, thin scroll bars. Fast typing: Enter, Ctrl+N, Ctrl+S, Save and add another
- [x] Tests T19 to T34 run, version 1.1.0, Release build
- [x] `bakeshop_test` deleted at the end, as the client asked. `run_tests.ps1` makes it again when it is needed

**Demo:** take an order for a product with too little stock, plan and complete its production, complete the order, and see the revenue on the dashboard.

### Phase 11: Stock management and the client's products (R14)
*Build notes: ARCHITECTURE.md sections 5, 7 and 11. Where the sample recipes come from: `database/SOURCES.md`.*

- [x] 30 photos of the client cleaned and added: name, price and the one mark cut away or covered
- [x] Database: `08_stock_management.sql` (stock out, correct count), `09_client_products.sql` (30 new products, 20 new ingredients), 20 new checks, all 111 PASS
- [x] Page Stock management under Inventory: Stock in, Stock out, Correct count, History. Viewers only look
- [x] Pan de coco has the client's photo and price. The other five sample products are out of use, not deleted
- [x] Added to `bakeshop_db` after a backup, without a reset. `v_stock_mismatch` is empty
- [x] Tests T35 to T41 run, T19 to T34 run again, version 1.2.0, Release build
- [ ] Client's own recipes, pieces per batch, shelf life and low-stock levels. The ones in the database are samples

**Demo:** put hotdogs and ketchup in stock, bake Hotdog Bun, take 2 spoiled pieces out, correct the count, and see it all in History.

### Phase 12: Logos of the shop and the system (R15)
*The client sent two logos on 28 December 2026 and wants both. BakeSync is the system, CJTEN'S Bakeshop is the shop. Where each one goes: DESIGN.md section 3.*

- [x] Both logos cleaned: the grey behind BakeSync is white now, and the grey line above CJTEN'S is cut away. The drawings are the same
- [x] Sign-in page: BakeSync above the form, CJTEN'S in the corner
- [x] Side menu: the cake beside the shop name, only the cake in the narrow menu
- [x] About shows both. The app has the cake as its icon. The window title is "BakeSync - " and the shop name
- [x] The shop name in `bakeshop_db` is CJTEN'S Bakeshop, after a backup. All 112 database checks PASS
- [x] Tests T42 to T44 run, version 1.3.0, Release build

**Demo:** open the app and look at the sign-in page, sign in and look at the menu, then open About from your name at the top right.

### Phase 13: Automatic refresh with a sign, and a finer look (R16)
*Asked for on 28 December 2026: refresh by itself on every screen, a turning icon while it does, no button to press, and a more modern look.*

- [x] Turning arrows in the top bar of every page, then "Updated 14:32". It is a sign, not a button
- [x] Company information refreshes too, but never over words that are typed and not saved
- [x] Reads at once when the window comes back from the taskbar. After a failure it tries again every 5 seconds
- [x] A click on a table header sorts: up, down, and back. Not on Stock movements and System logs: they show only the newest lines
- [x] New look: menu, cards, buttons, filters, status labels, table headers, messages, the four figures of the dashboard, sign-in page
- [x] Narrow window: numbers, dates and statuses of orders, productions and lots are not cut off
- [x] Tests T45 to T52 run, version 1.4.0, Release build
- [x] Sign-in page: one logo (BakeSync) instead of two, in a white floating card. Test T53, version 1.4.1
- [x] New welcome after signing in: white, with initials, name, role, a bar and bread shapes. Test T54, version 1.4.2
- [x] Dashboard: the bakes fill their card, lists fade out at the bottom. "Welcome back" only for the same person. Tests T55 and T56, version 1.4.3
- [x] Columns of Orders, Production list, and Stock and expiry have the right width again. A recipe does not light up when it opens. Test T57, version 1.4.4
- [x] The Word manual in `docs/` shows the new look: 21 new pictures and the text about the automatic refresh. Test T58
- [x] Windows and pages grow with the display setting, so filters and titles are not cut off at 125% and 150%. Test T59, version 1.4.5
- [x] The panel at the right scrolls when it does not fit, so its last lines are not cut off. Test T60, version 1.4.6
- [ ] Look at it once at a real 125% display setting

**Demo:** sign in and wait 30 seconds on any page without touching anything: the arrows turn and the time changes. Then click a header in Orders.

### A phase is finished when
1. Its boxes are ticked and its demo works on fresh sample data.
2. The build has no errors or warnings.
3. `SELECT * FROM v_stock_mismatch` returns no rows.
4. The screen matches DESIGN.md.
5. The work is committed to Git.

## 5. Sample numbers for the demos

From the sample data in `database/03_seed.sql`, right after a fresh import. The sample orders in `07_client_revision_seed.sql` do not change these numbers. Do not import `6_client_products.sql` for these demos: it takes five of the sample products out of use. Quantities are the same on any day. Dates count from the day of import.

| # | Sample | Expected result |
|---|---|---|
| D1 | Bill of materials for Pandesal | One batch makes 120. With the available stock: **1,104 pieces**. Breadcrumbs run out first |
| D2 | Mamon, 240 pieces (PRD-000010, planned) | 5 batches. Cake flour is short: needs 3.000 kg, available 2.500 kg, **short 0.500**. Start is refused: "Not enough materials: Cake flour (need 3, available 2.5 kg)". The most that can be made is 200 |
| D3 | Ensaymada, PRD-000009, in progress | 60 of 144 good, 0 rejected. Room for 84 more. Recording output does not change stock |
| D4 | Pandesal, PRD-000008, in progress, ready to complete | 468 good and 12 rejected of 480 planned. See the table below |
| D5 | Lots | Expired: LOT-000009 Fresh milk 0.990 L, LOT-000020 Pandesal 20 pc, LOT-000022 Spanish bread 6 pc, all since yesterday. Expiring within 7 days: LOT-000025 Fresh milk 40.000 L (4 days left), LOT-000006 Butter 0.817 kg (5 days left) |

**D4: completing PRD-000008.** Materials are for all 480 pieces made. On hand includes expired stock.

| Item | On hand before | Change | On hand after | Lot used |
|---|---|---|---|---|
| All-purpose flour, kg | 66.740 | -10.400 | 56.340 | LOT-000023 |
| White sugar, kg | 10.273 | -1.400 | 8.873 | LOT-000003 |
| Butter, kg | 5.817 | -0.300 | 5.517 | LOT-000006, expires first |
| Vegetable oil, kg | 4.125 | -0.500 | 3.625 | LOT-000008 |
| Fresh milk, L | 40.990 | -5.920 | 35.070 | LOT-000025. The expired LOT-000009 is skipped |
| Egg, pc | 215 | -40 | 175 | LOT-000026 |
| Dry yeast, kg | 1.013 | -0.140 | 0.873 | LOT-000013 |
| Salt, kg | 4.630 | -0.080 | 4.550 | LOT-000014 |
| Breadcrumbs, kg | 3.696 | -1.120 | 2.576 | LOT-000018 |
| **Pandesal, pc** | 74 | **+468** | 542 | New lot, expires 3 days after completing |

To see one material taken from two lots, open the movements of PRD-000005: flour 10.300 kg from LOT-000001 and 0.100 kg from LOT-000023.

## 6. Acceptance tests

For the members assigned to test Production. Reset to fresh sample data first. For T35 to T41 import `6_client_products.sql` too.

T1 to T18: the results are from the night of 27 to 28 December 2026, version 1.0.0, run by a test program that clicks and types in the real app on the database `bakeshop_test`. The members still do them once by hand. T19 to T34 are for version 1.1.0, run the same way on 28 December 2026. T35 to T41 are for version 1.2.0, and T42 to T44 for version 1.3.0, also on that day, on a copy of the real data. T45 to T52 are for version 1.4.0, on the same day, on a separate test server with fresh sample data. In T45 the 30 seconds were shortened; T46 waits for the real time. "Database check" means a check in `05_check.sql` or `run_tests.ps1`.

| # | Do this | Expect | Result |
|---|---|---|---|
| T1 | Open Bill of materials, pick each product | Correct materials, quantities and batch size | Passed. All 53 lines of the 6 recipes match the database |
| T2 | Create a production for one batch | Listed as Planned, shows 1 batch | Passed |
| T3 | Enter 0, then 1.5, as the quantity | Both refused with a clear message | Passed |
| T4 | Start a production with too little of one material | Refused; names the material, needed and available | Passed |
| T5 | Start T2, record some good and 2 rejected | Totals update; stock unchanged | Passed |
| T6 | Record more good pieces than planned | Refused | Passed |
| T7 | Complete T2 | Materials for all pieces made are deducted; only good pieces are added | Passed. Every quantity in the window equals the change in stock |
| T8 | Complete T2 again from a second open window | Refused; stock unchanged | Passed with two open windows, and with four connections at the same moment: one completes |
| T9 | Complete a production with no output | Refused | Passed. The app hides the button; the database refuses it too |
| T10 | Cancel a planned production with no reason, then with one | Refused, then Cancelled with the reason shown | Passed |
| T11 | Compare Stock movements with T7 | Every material out and the product in, with lots | Passed |
| T12 | Two lots of one material, different expiry dates, then complete | The lot that expires first is used first | Passed |
| T13 | Start a production when only expired stock is left | Refused | Passed |
| T14 | Write off an expired lot | Stock drops, movement shows who and why | Passed |
| T15 | Sign in as viewer | Can look, cannot change anything | Passed on the screens, and by calling every change directly |
| T16 | 5 wrong passwords | Locked, countdown shown; a correct password is refused until it ends | Passed |
| T17 | Leave the app for 15 minutes | Locks and asks to sign in again | Passed with the time set to 6 seconds. The full 15 minutes is still to be waited once |
| T18 | Stop MySQL, then sign in, then try from an open page | Friendly message, no crash, nothing half-saved | Passed on a separate test server, stopped in the middle of completing: nothing half-saved, and the open app went on by itself after the restart |
| T19 | Take an order with quantity 0, then with a past due date, then right | The first two refused; the third is Pending, with the price of today | Passed. Quantity 0 refused on the screen. The date box does not offer a past day; the database refuses one too (database check) |
| T20 | Confirm an order, plan a production for it, complete both | The production shows type Order-based and the order number. The products leave stock, the order is Completed | Passed |
| T21 | Complete an order with too little stock | Refused; says needed and available. Expired products do not count | Passed. The app shows "Only 41 available" and offers Plan production instead of Complete order. The database refuses it too (database check) |
| T22 | Two people complete the same order at the same moment | One works, one is refused, stock goes out once | Passed (database check, two connections at the same moment) |
| T23 | Cancel an order without a reason, with an open production, then with a reason | The first two refused, then Cancelled with the reason shown | Passed. While the production is open the app hides Cancel order. The database refuses it, and an empty reason, too (database check) |
| T24 | New production: Start production, for Planned and for an order | Saved and started at once. The order becomes Confirmed | Passed for an order on the screen, with Start production. For Planned, saving was tested on the screen and starting from the list |
| T25 | Productions: filter by type and by days | Only the matching ones are shown | Passed |
| T26 | Add an ingredient and receive stock of it | It gets the next code; a new lot; no longer out of stock | Passed. The next code was RM-020 |
| T27 | Change a price; delete a product that was used before | Old orders keep their price. The product is only taken out of use | Passed. The old order kept its price. Deleting a used product: database check |
| T28 | Open the four reports and export one | The totals match the database; Excel opens the file | Passed for the order report. All four open and show data. The Excel file has the right content, but it was not opened in Excel itself |
| T29 | Add a user, sign in with it, switch it off | Works, then sign-in is refused. The last administrator cannot be removed | Passed. The last administrator: database check |
| T30 | Change the shop name | The side menu and the reports show it | Passed |
| T31 | Make a backup, change something, restore the backup | The change is gone, and the data from before the restore is in a new backup | Passed |
| T32 | Sign in as staff, then as viewer | No Settings. Staff cannot change products or ingredients. The viewer cannot change anything | Passed on the screens, and by calling every change directly: 18 refused for the viewer, the 7 for administrators refused for staff |
| T33 | Take two orders with the keyboard only: Ctrl+N, Enter, Ctrl+Enter, Ctrl+S | Both are saved, the cursor goes back to the first box | Passed |
| T34 | Scroll a table, a product list and an open drop-down with the wheel and by dragging the thumb | They scroll, the thin bar shows, the drop-down stays open | Passed |
| T35 | Stock management: Stock out without a number, without a reason, with more than there is, then right | The first three refused, then the stock drops. What expires first goes first | Passed. The order of the lots: database check |
| T36 | Correct count to more, then to less | The stock is the counted number. A reason is required | Passed. To less: database check |
| T37 | Correct a count while somebody else changes the stock | Refused: count again | Passed (database check) |
| T38 | Stock in for a product and then for an ingredient, without a date | The product gets the date of its shelf life; the ingredient does not expire | Passed. The first try found a mistake here (the product got the date of today). It is repaired |
| T39 | Two people take out the last pieces at the same moment | One works, one is refused, nothing goes below zero | Passed (database check, two connections at the same moment) |
| T40 | Sign in as viewer and open Stock management | Only History. Every change is refused | Passed on the screen, and by calling every change directly: 20 refused |
| T41 | With the client's products: stock in, bake Hotdog Bun, sell 10 | The materials go out, 24 come in, 10 go out, 14 are left | Passed |
| T42 | Open the sign-in page from 1000 x 640 up to 2560 x 1400, with an error message | Both logos show, nothing overlaps or is cut off | Passed at 7 sizes, two of them at 125% and 150%. The sizes were imitated inside the page, not on a real display. The first try found the logos touching in the smallest window. It is repaired |
| T43 | Sign in and look at the menu and the window title, wide and narrow | Cake and shop name; only the cake when narrow | Passed |
| T44 | Open About | Both logos, the version and the photo credits | Passed |
| T45 | Open each of the 15 pages and touch nothing | The arrows turn, the page is read, then "Updated" and the time | Passed on all 15 pages |
| T46 | Wait on a page with a watch | The next refresh comes after about 30 seconds | Passed, 29.4 seconds |
| T47 | Somebody else takes an order while Orders is open | The order appears by itself | Passed |
| T48 | The database cannot be reached, then it is back | The rows stay, the top bar says so, it tries every 5 seconds and goes on by itself | Passed. The first try found a mistake here (a slow reading asked for the next one without end). It is repaired |
| T49 | Type in Company information while somebody else changes it | The typed words stay. After saving it refreshes again | Passed |
| T50 | Sort orders, productions, lots and products by number, date and days left | Right order both ways, the third click brings the old order back, the chosen row stays, and a refresh keeps the order | Passed on 8 columns |
| T51 | Bring the window back from the taskbar | It reads at once | Passed |
| T52 | Look at the 15 pages, 7 small windows and the sign-in page. Also 7 pages in a window of 1024 x 700, and the main pages as staff and as viewer | Nothing overlaps, no number is cut off | Passed on pictures, up to 1386 x 788. The first tries found cut-off text on the dashboard and in the narrow tables. It is repaired. Larger screens and a real 125% setting were not tested |
| T53 | Open the new sign-in page at 6 sizes. Sign in with a wrong password, then with the right one | One logo, nothing overlaps or is cut off. Refused with a message, then "Welcome" and the name | Passed. Three of the sizes were imitated inside the page, not on a real display |
| T54 | Sign in and watch the welcome. Look at it at 5 sizes, with a short and a very long name | White page, right name and role, nothing overlaps, then the app opens | Passed. The sign-in was real, on the test server, and took 2.1 seconds to the end of the welcome. Three of the sizes were imitated inside the page |
| T55 | Dashboard with 1, 2 and 4 bakes, in 4 window sizes | Cards fill the room, nothing overlaps or is cut off, the page itself does not scroll | Passed. In a window of 1024 x 700 the list of bakes scrolls |
| T56 | Sign in, lock, come back as the same person. Lock again, come back as somebody else, with animations off | "Welcome back" for the same person, "Welcome" for the other. The app opens each time | Passed on the test server. The lock was started by the test, without waiting 15 minutes. "Animations off" was imitated inside the page |
| T57 | Measure the columns on 10 pages, twice, in 3 window sizes | Each column gets the share that its page asks for, or its smallest width | Passed, 60 of 60. Before the change the three pages failed |
| T58 | Open the manual in Word, look at all 23 pages | New pictures, numbers match the steps, page numbers are right | Passed. Pictures are made with sample data on the test server |
| T59 | Look at 14 pages (all but the dashboard) and 3 small windows at 100%, 125% and 150% | Filters, buttons, boxes and titles are not cut off | Passed for these. Before, everything was cut off at 125% on the laptop of the client. The settings were imitated in a test program, in a window of at most 1386 x 788. In such a low window the last lines of the side panel (remarks, note) do not fit at 125% and 150%. The other small windows, the sign-in page and a real 125% setting were not tested |
| T60 | Choose the rows (up to 14 a page) on the 7 pages with a panel at the right, at 100%, 125% and 150%. Scroll the panel with the wheel and the bar, refresh, choose another row. Check on all 14 pages that filters, dates and search do not lie over each other | Every line of the panel can be reached, a refresh keeps the place, another row starts at the top, nothing overlaps | Passed, 12 of 12 runs. The first runs found two overlaps at 150% in a small window that T59 had missed (Production list, Stock movements). They are repaired. The settings were imitated, in windows of 1366 x 728 and 1386 x 788 |

## 7. Decisions

| Topic | Decision |
|---|---|
| Theme | Blueberry |
| Other modules | Orders, products, ingredients, reports and settings are part of this system since the revision of 28 December 2026. Anything else belongs to other teams; the shared stock tables stay ready for them |
| An order | One customer and one product, with the price of that day |
| Revenue | Counts on the day the order is completed |
| Expiry | Tracked for materials and finished goods |
| Burnt or damaged pieces | They use up materials and are not added to stock |
| Dough and fillings | Not separate items. Each recipe lists all its raw materials |
| Sample data | Researched, for testing only |
| Recipes | Per batch, with a yield |
| Material rounding | Rounded up to what the unit allows, so no 8.3 eggs |
| Login | Web page inside the app, animated, no database status |

**Used until the client says otherwise**

| Topic | For now |
|---|---|
| Fewer good pieces than planned | Allowed |
| More good pieces than planned | Not allowed |
| Who may complete, cancel, write off, take orders, receive stock, take stock out and correct a count | Administrator and Production Staff |
| Who changes ingredients, products, prices and settings | An administrator, in the app |
| Recipes, pieces per batch, shelf life and low-stock levels of the client's products | Samples that were looked up or estimated. The client had no answer yet |
| Egg pie | Two products, whole and slice, each with its own stock. Cutting a whole pie: take 1 whole out, put 8 slices in |
| Who edits recipes | An administrator, directly in the database |
| Computers | One |
| Deadline | Not set |
| Logos | Both logos of the client. BakeSync is the system, CJTEN'S Bakeshop is the shop. The sign-in page shows only BakeSync (asked for on 28 December 2026) |
| Refresh | By itself, with a sign that turns. No button for it |
| Shop name | CJTEN'S Bakeshop. An administrator can change it in Settings, Company information. The logos are pictures and do not change with it |

## 8. Not in this version

Recipe editing screen, costing, purchase orders, payments and receipts, orders with more than one product, changing a product photo in the app, printed reports. Each needs its own agreement first.

A new product has no recipe, so it cannot be produced until an administrator adds its recipe in the database.

## 9. Risks

| Risk | What we do |
|---|---|
| XAMPP may have an older database than the one tested | Phase 1 runs the full check on this computer before anything is built on it |
| WebView2 is missing on an old Windows 10 computer | The app says so and gives the installer; included in the install steps |
| Sample recipes are not the shop's recipes | The client gives their own before the shop bakes with the system. Until then material figures are only examples |
| Another team edits stock directly | Everyone uses the stock procedures; `v_stock_mismatch` shows any that did not |
| Data loss | Daily backup, restored once as a test |
| A restore replaces newer data | The app saves the data of now in a new backup first |
