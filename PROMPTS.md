# PROMPTS: one for each phase

## How to use this file

1. Unzip the folder and open **`BakeshopProductionSystem`** in Claude Code.
2. Start XAMPP and turn on **MySQL** (and Apache, if you want phpMyAdmin).
3. Copy the prompt of the next phase and paste it.
4. Claude Code shows a short plan. Read it, then reply **OK**.
5. When it finishes, do the demo yourself. If something is wrong, use a helper prompt at the end of this file.
6. When you are happy, type `/clear`, then paste the next prompt.

Do the phases in order. Each one needs the one before it.

---

## Before Phase 1: check the computer

```text
Read CLAUDE.md and PLAN.md. Do not write any code yet.

Check that this computer is ready and show me a simple table of what is OK and what is missing:
- Git
- .NET SDK, able to build .NET Framework 4.8
- Visual Studio with ".NET desktop development"
- XAMPP MySQL running, and the result of SELECT VERSION() (we need MariaDB 10.4 or later)
- WebView2 Runtime
- Internet access to NuGet

For anything missing, tell me the exact steps to install it. If this folder is not a Git repository yet, set it up and make the first commit.
```

---

## Phase 1: Database upgrade

```text
Do Phase 1 of PLAN.md: the database upgrade. Read CLAUDE.md, PLAN.md and ARCHITECTURE.md sections 4 to 7 first.

Step 1. Before changing anything, import the current scripts 01 to 05 into a separate test database on this computer. Show me the check result. If it fails on this MariaDB version, tell me why and fix that first.

Step 2. Follow ARCHITECTURE.md section 5:
- Stock by lot with expiry dates, rules E1 to E7
- sp_receive_stock, sp_write_off_stock, and the changes to start and complete
- login_attempts and sp_record_login
- Read the "Watch out for" list before you write the procedures

Step 3. Research the sample data on the web: 6 to 8 real Philippine bakery products, batch recipes, shelf life, and one free-to-use photo each (public domain or Creative Commons only). Record every source and licence in database/SOURCES.md. If you cannot confirm a photo's licence, do not use it.

Step 4. Extend 05_check.sql with tests for: the lot that expires first is used first, one material taken from two lots, expired lots skipped, finished goods get an expiry date, write-off, and completing twice is refused. Also test two connections completing the same production at the same moment.

Step 5. Update ARCHITECTURE.md so it describes the new database, and fill in PLAN.md section 5 with real numbers from the new sample data.

Do not build any screens. Show me your plan first and wait for my OK.
```

---

## Phase 2: Foundation

```text
Do Phase 2 of PLAN.md: the foundation. Read CLAUDE.md, PLAN.md, DESIGN.md and ARCHITECTURE.md first. Look at the pictures in design/screens so you know the look.

Build:
- The solution and folders from ARCHITECTURE.md section 3, SDK-style, .NET Framework 4.8, Option Strict On
- NuGet: MySqlConnector, BCrypt.Net-Next, Microsoft.Web.WebView2, System.Text.Json
- App.config with the connection string for bakeshop_app
- Theme.vb with the Blueberry colours from DESIGN.md section 2
- The shared controls from DESIGN.md section 8, plus toast message and status steps. Modern look: 8 px panels, 6 px buttons, hover, disabled and working states
- Data access following the example in ARCHITECTURE.md section 8. That example was never run, so prove it works here: call one view and one stored procedure as bakeshop_app
- One place that turns errors into friendly messages, and a log file in the user's local app data folder that never contains passwords
- A control gallery page for test builds only, showing every control in every state

Do not build the login or any real page yet. Show me your plan first and wait for my OK.
```

---

## Phase 3: Web login

```text
Do Phase 3 of PLAN.md: the web login. Read CLAUDE.md, DESIGN.md section 5 and ARCHITECTURE.md sections 9 and 10 first.

Build a modern, animated login page in HTML, CSS and JavaScript, shown inside the VB.NET app with WebView2.

It must be dynamic, not static:
- The baking tray reacts to the user exactly as the table in DESIGN.md section 5 says: rolls rise when the page opens, puff near the mouse, warm up as the fields are filled, and turn golden when the sign-in works
- Greeting by time of day, live date and time
- Show or hide password, Caps Lock notice, remember username
- Working, wrong, locked with live countdown, and welcome states

Rules:
- Do not show any database status, connection status, server name or technical error
- Nothing loaded from the internet
- The password is checked in VB with BCrypt, never in the page, and never logged
- Every try is recorded with sp_record_login. 5 wrong tries lock the user for 15 minutes
- Works with the keyboard only, and respects the Windows setting for reduced motion
- If WebView2 is missing, show a normal window that explains it

After a successful sign-in, open a simple empty main window for now. Test every state and every sample user. Show me your plan first and wait for my OK.
```

---

## Phase 4: Main window and dashboard

```text
Do Phase 4 of PLAN.md: the main window and dashboard. Read CLAUDE.md, DESIGN.md sections 3, 4 and 6, and ARCHITECTURE.md section 9 first. Match design/screens for the side menu and top bar.

Build:
- Main window: side menu with icons and live counts, top bar with page title and user menu (name, role, About, Sign out), and a page area that switches without flicker
- Menu and actions follow the user's role
- Dashboard as a web page using the same WebPageView control: today's bakes on a time line, four figures in one strip, good pieces for the last 7 days, materials to watch, latest activity
- Toast messages, idle lock after 15 minutes, F5, Ctrl+N and Ctrl+F

It must be dynamic:
- Every number comes from the database. No sample values in the code
- Refresh after every action and every 30 seconds, without flicker or losing the user's place
- Numbers count up, bars fill to the new value, and changed items light up for a moment
- Clicking a bake, material or activity opens the right page

Also show good empty states for a day with no production. The other pages can be simple placeholders for now. Show me your plan first and wait for my OK.
```

---

## Phase 5: Bill of materials

```text
Do Phase 5 of PLAN.md: the Bill of materials page (requirement R1). Read CLAUDE.md and DESIGN.md section 4 first. Match design/screens/3-bill-of-materials.png, in the look we built in Phase 2.

Build:
- Product list with photo, name, code and search
- The recipe: material, quantity per batch, unit, on hand, available, and how many pieces it is enough for
- The batch size, and the line that says how many pieces can be made and which material runs out first
- Materials that are low or expiring soon are marked with words, not only colour
- New production button that opens the New production page with this product already picked

Viewing only. Do not add recipe editing. Test with sample D1 from PLAN.md section 5, and compare every number with the database. Show me your plan first and wait for my OK.
```

---

## Phase 6: Create and monitor productions

```text
Do Phase 6 of PLAN.md: create and monitor productions (requirements R2 and R4). Read CLAUDE.md, DESIGN.md sections 4 and 6, and ARCHITECTURE.md sections 6 and 7 first. Match design/screens/2-productions.png and 4-new-production.png.

Build:
- Productions list: filters with live counts, search, progress bar, status, scheduled date
- Details panel: figures, status steps with who and when, history, and only the buttons allowed for that status and role
- New production: product with photo, pieces, batches worked out for me, date, remarks, and a material check that updates while I type
- Start production and Cancel production with a required reason
- Automatic refresh that keeps my selected row, filter and scroll position

Use sp_create_production, sp_start_production and sp_cancel_production. Use fn_material_needed for the check. Do not repeat the formula in VB.

Test with sample D2 and tests T2, T3, T4 and T10. Also test two open windows starting the same production. Show me your plan first and wait for my OK.
```

---

## Phase 7: Record output

```text
Do Phase 7 of PLAN.md: record output (requirement R3). Read CLAUDE.md and DESIGN.md section 4 first. Match design/screens/5-record-output.png.

Build:
- Record output window: good so far, good pieces, rejected pieces, and the new total before I save
- Whole numbers only for items counted in pieces
- A clear reminder that stock changes only when the production is completed
- After saving: toast message, the progress bar fills to the new value, and the list, details and dashboard all update

Use sp_record_output. Show its messages as they are.

Test with sample D3 and tests T5 and T6. Prove that stock did not change. Show me your plan first and wait for my OK.
```

---

## Phase 8: Complete production and check stock

```text
Do Phase 8 of PLAN.md: complete production and check stock (requirements R5, R6 and R7). This is the most important phase. Read CLAUDE.md, DESIGN.md section 4 and ARCHITECTURE.md sections 5, 6 and 7 first. Match design/screens/6-complete-production.png and 7-stock-movements.png.

Build:
- Complete production window: for each material on hand, deduct and after; for the product, added and after; rejected pieces shown but not added; a note if good pieces are below the plan
- One click completes. The button turns off while working
- Stock movements: filters, search, dates, lot, expiry date, plus and minus quantities, who
- Stock and expiry page: lots with days left, filters for All, Expiring soon and Expired
- Write off for an expired or spoiled lot, with quantity and reason

Use sp_complete_production and sp_write_off_stock. Never change stock from VB.

Test with samples D4 and D5 and tests T7 to T9 and T11 to T14. Compare every number with the database before and after. Prove that:
1. Completing from two windows at the same time deducts stock once
2. If the database stops in the middle, nothing is half-saved
3. v_stock_mismatch returns no rows

Show me your plan first and wait for my OK.
```

---

## Phase 9: Test, harden and hand over

```text
Do Phase 9 of PLAN.md: test, harden and hand over. Read CLAUDE.md and PLAN.md sections 3, 4 and 6 first.

1. Reset to fresh sample data (ask me first). Run tests T1 to T18 and write each result in PLAN.md. For tests that need my hands, give me the exact steps and wait for my answer.
2. Review the whole code against PLAN.md section 3 and the rules in CLAUDE.md. List problems by importance, then fix the important ones. Check for made-up data, colours outside the theme, SQL outside the Data folder, passwords in logs, and missing role checks.
3. Check the screens at 1366 x 768 and 1920 x 1080, at 100% and 125% scaling, and with the keyboard only.
4. Make a daily backup script, and prove it by restoring into a separate test database.
5. Make a Release build, INSTALL.md for a new computer (XAMPP, database scripts, WebView2 Runtime, the app), and USER_GUIDE.md for staff in simple words. Tell me which screenshots to add.
6. Give me a list of what I must still get from the client: real products, recipes, opening stock, shop name and logo, and how to load them.

Do not change any password or delete any data without asking me. Show me your plan first and wait for my OK.
```

---

## Helper prompts

**Continue after a break**

```text
Read CLAUDE.md and PLAN.md. Look at the Git history and the ticked boxes. Tell me in simple words what is done, what is not, and what you will do next in the current phase. Wait for my OK.
```

**Something is wrong**

```text
There is a problem.
What I did:
What I expected:
What happened:

Find the real cause first and explain it to me in simple words. Then fix it, test it, and check that nothing else broke. Do not hide the error.
```

**The screen does not look right**

```text
This screen does not match the design: [screen name]. I attached a screenshot.
Compare it with DESIGN.md and design/screens. List the differences, fix them, and tell me what to check. Do not change how it works.
```

**The client wants a change**

```text
The client wants this change:

Do not code yet. Tell me what it affects: screens, database, and phases already done. Tell me if it is small or big and what could break. If I say OK, update PLAN.md, DESIGN.md or ARCHITECTURE.md first, then build it.
```

**Check a phase before moving on**

```text
Check the phase we just finished as if someone else built it. Go through its boxes in PLAN.md one by one. For each, show how you confirmed it, or say it is not done. Do not add new features.
```
