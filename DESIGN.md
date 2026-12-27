# DESIGN: Bakeshop Production Management System

**Theme:** Blueberry, chosen by the client.

**Reference:** open `design/prototype.html` in a browser and click through. Pictures are in `design/screens/`. They set the content of the main screens. Where this file says more, this file wins: the app has softer shapes, no lines, and no Windows title bar. The prototype's sign-in screen is replaced by section 5.

## 1. Principles

1. **Easy on day one.** A new staff member finds the next step without training. One filled button per area, and it is the next step.
2. **Show stock before it changes.** Nobody completes a production without seeing before, deduct and after.
3. **Say what is wrong and what to do.** "Cocoa powder is short" and not "Error".
4. **Same place, every screen.** Menu left, title top, main button top right.
5. **Alive, not busy.** Things move when something happens: a bar fills, a number counts up, a row lights up after a change. Nothing blinks or loops for decoration, except the pattern on the login.
6. **No lines.** Space and soft colour separate things: no table lines, no borders around panels, no time lines. Only a box to type in has a border.
7. **Real data only.** No sample numbers or names in the code.

## 2. Blueberry colours

| Token | Use | Colour |
|---|---|---|
| Side | Side menu | `#252C55` |
| SideText | Menu text | `#C9CEE6` |
| SideOn | Current menu item | `#3A4480` |
| SideOnText | Current menu text | `#FFFFFF` |
| Mark | 4 px marker, note edge | `#9DB0FF` |
| Bar | Top bar | `#FFFFFF` |
| BarText | Page title | `#20233A` |
| BarMuted | Role under the name | `#585D78` |
| Accent | Main button, progress | `#3B4DAE` |
| AccentHover | Main button, mouse over | `#303F91` |
| AccentPressed | Main button, mouse down | `#283580` |
| OnAccent | Text on main button | `#FFFFFF` |
| AccentText | Selected filter text | `#34459C` |
| Back | Page background | `#F3F4FA` |
| Surface | Tables, panels | `#FFFFFF` |
| Line | Border of a white button, empty step, scroll thumb | `#D6D9E8` |
| InputLine | Border of a text box | `#9AA3AC` |
| Head | Empty bun, loading rows, button under the mouse | `#E9EBF6` |
| Selected | Selected row | `#DFE3F7` |
| Track | Empty part of a progress bar | `#DDE1E5` |
| Text | Main text | `#20233A` |
| Muted | Second-level text | `#585D78` |
| DisabledText | Text on a disabled button | `#8B9097` |

The same values go in `Theme.vb` and in `Web/shared/theme.css`. No other file holds a colour.

Two bread colours are only for bread shapes: the login pattern and the tray of buns. Crust `#F2AE49` and CrustLight `#FFD893`.

**Meaning**

| Meaning | Background | Text |
|---|---|---|
| Planned | `#E6E8EB` | `#444C55` |
| In progress | `#DCE8F8` | `#1D4F8C` |
| Completed | `#DDF0E2` | `#1D6135` |
| Cancelled, Expired | `#F6E1DF` | `#8F2A22` |
| Expiring soon | `#FFF0C9` | `#7A4E12` |
| Short, deducted, error | `#FDF3F2` | `#B3261E` |
| Enough, added | none | `#1D6B38` |

Every text and background pair above has a contrast of at least 4.5 to 1, except disabled text. Colour never carries meaning alone: there is always a word, a plus or a minus.

There is no dark theme. Standard Windows Forms scroll bars, drop-downs and date pickers stay light, so it would look unfinished.

## 3. Type, size and spacing

**Font:** Segoe UI, already on Windows.

| Use | Size | Style |
|---|---|---|
| Large number | 30 pt | Semibold |
| Page title | 15 pt | Semibold |
| Window or panel title | 14 pt | Semibold |
| Body, tables, buttons | 10.5 pt | Regular; buttons semibold |
| Labels, hints, table headers | 9.75 pt | Labels and headers semibold |

| Part | Size |
|---|---|
| Smallest supported screen | 1366 x 768 |
| Main windows | Open maximized, with the taskbar visible. No Windows title bar: the app draws its own minimize, restore and close in its top bar, and the bar can be dragged |
| Side menu | 216 px wide. On a window narrower than 1200 px (a small screen at 125%) it shows only icons, 64 px wide, with the words when the mouse is on them |
| Top bar | 56 px high |
| Menu item | 44 px high |
| Buttons and inputs | 36 px high |
| Table rows, header | 41 px, 36 px |
| Page padding, gap between parts | 24 px, 16 px |
| Corners | Panels 8 px, buttons and inputs 6 px, status labels fully round |
| Icons | Segoe MDL2 Assets, 16 px in buttons, 18 px in the menu |

## 4. Screens

| Screen | Must show | Main button |
|---|---|---|
| Sign in | See section 5 | Sign in |
| Dashboard | See section 6 | New production |
| Productions | Filters with counts, search, list with photos. Details of the selected row: tray of buns, figures, steps, recorded pieces | New production; in details, the next step |
| Bill of materials | Products, recipe, batch size, stock, how many can be made | New production |
| New production | Products with photos, pieces (− and + change one batch), batches, date, remarks, material check | Save as planned |
| Record output | Good so far, good pieces, rejected pieces, the new total and a tray that fills while typing | Record output |
| Complete production | Each material: on hand, deduct, after. Product: added, after | Complete production |
| Stock movements | Date, production no., item, lot, expiry, movement, signed quantity, person, reason; filters: kind, days, search | None |
| Stock and expiry | Item, lot, on hand, expiry date, days left; filters: All, Expiring soon, Expired. Details: this lot, and all lots of the item | Write off, for the selected lot |

**Buttons in the details panel**

| Status | Main | Second |
|---|---|---|
| Planned | Start production | Cancel production |
| In progress, no pieces recorded | Record output | Cancel production |
| In progress, some good recorded | Complete production | Record output |
| In progress, only rejected recorded | Record output | None |
| Completed or Cancelled | None | None |

Viewers see no buttons that change data.

**Empty, waiting and failed**

| When | Show |
|---|---|
| No productions yet | "No productions yet. Create the first one." with New production |
| No match | "Nothing matches your search." with Clear search |
| Saving | Button disabled until the answer comes back, so it cannot be clicked twice |
| Cannot save | "This did not work. Nothing was changed. Try again, or ask your administrator." Details go to the log |
| Cannot load a page | "This page could not load. Try again, or ask your administrator." with Try again |
| Cannot refresh an open page | The page stays, with "Could not refresh. Showing figures from 23:38." in the top bar |
| A rule is broken | The message from the database, as it is |

## 5. Web login

A web page inside the app. It must feel alive and be the first sign that this is a modern system.

**Layout:** two columns. The left 55% is deep blueberry (`Side`) with the pattern and the quote. The right side is `Surface`: name, date and time on top, the form in the middle, 336 px wide. Boxes and button are 44 px high here, with a person, a lock and an eye icon.

**The pattern:** five by five squares of simple flat shapes taken from bread: bun, loaf, Spanish bread, wheat leaf, seeds, swirl. Mostly blueberry tones, with a few in crust gold. The quote takes the place of eight squares: "Good bread starts with a good plan." Only the last word changes, every 5 seconds: plan, count, team, morning.

| When | The pattern |
|---|---|
| Page opens | The squares appear in a wave from the top left |
| Nothing happens | Now and then one shape makes a quarter turn. When the word changes, a wave runs through all of them |
| Mouse moves over it | The shape under the pointer turns |
| Username filled in | One wave |
| Password filled in | One wave. It must not react to each letter, because that would show the password length |
| Signing in | Waves, one after the other |
| Locked | The shapes go dim |
| Signed in | The left column opens over the form with "Welcome, Maria Santos", then the main window opens (about 1 second) |

**The form**

| Part | Behaviour |
|---|---|
| Greeting | Good morning, afternoon or evening, from the computer's clock |
| Date and time | Live |
| Username | Focused on open. Filled in if remembered; then the password is focused |
| Password | Button to show or hide it. Notice when Caps Lock is on |
| Remember my username | Saves the username only, never the password |
| Sign in button | Shows it is working and cannot be clicked twice. Enter does the same |
| Wrong details | "The username or password is not correct." Same text for both. A short shake |
| Locked | "Too many tries. Try again in 14:32", counting down. The button is off until it ends. The lock is for that username only |
| Success | "Welcome, Maria Santos". The full name, because a first name alone is wrong for names like "System Administrator" |
| Cannot sign in for another reason | "Cannot sign in right now. Ask your administrator." |

**Must not appear:** database status, "connected" or "online" labels, server names, or technical errors.

**Rules:** no internet needed, so no web fonts or outside files. Works by keyboard. If Windows is set to reduce motion, nothing moves and the quote stays the same. Smooth at 60 frames a second on an ordinary computer: animate only position, scale and opacity.

## 6. Dashboard and added elements

**Dashboard.** Also a web page, using the same setup as the login. Every number is live.

From top to bottom: greeting, date and New production; the four figures in one strip; then on the left today's bakes and the last 7 days, on the right materials to watch and the latest activity.

- "Today's bakes" is the main element. Each bake is a card with its photo and a tray of 24 buns that fills as good pieces are recorded.
- The four figures sit in one strip, not in four separate cards. They count up when they change.
- The chart uses one colour, starts at zero, and shows good and rejected on hover.
- Clicking a bake, material or activity opens it.
- First day, no data: say what will appear and offer New production.

**Elements across the system**

| Element | Where | Behaviour |
|---|---|---|
| Menu icons and counts | Side menu | Count beside Productions (in progress) and Stock and expiry (expired or soon) |
| User menu | Top right | Name, role, About, Sign out |
| Tray of 24 buns | Dashboard, production details, Record output | Fills bun by bun. Only a full plan fills the tray |
| Status steps | Production details | Planned, In progress, Completed, with who and when |
| Progress bar | Lists | Fills to the new value after output is recorded |
| Toast message | Bottom right | "Production PRD-000012 completed". Closes after 4 seconds |
| Changed row | Lists | Lights up for 2 seconds after a change |
| Dim background | Behind every small window | The main window goes dim |
| Slim scroll thumb | Tables | Thin and rounded instead of the Windows scroll bar |
| Loading rows | Lists | Grey placeholder rows, only if loading takes more than 0.3 seconds |
| Product photo | Every list and panel with a product | Small square photo; first letter of the name if there is none |
| Days left | Stock and expiry, movements | "3 days left", "Expires today", "Expired" |
| Lock screen | Whole app | After 15 minutes idle, back to the login with the username kept |

## 7. Wording

- Sentence case. Short verbs. The button and the window title use the same words.
- Say "production", "material", "pieces" and "batch". Never "record ID", "null" or "transaction".
- Quantities follow the unit: 10.000 kg, 20 pc. Dates: 27 Dec 2026. Times: 04:42.
- Numbers align right in tables.

## 8. Building it in Windows Forms

| Part | How |
|---|---|
| Theme | One class, `Theme.vb`, one property per token. No colour typed anywhere else |
| Main window | One form: menu panel, top bar panel, page panel. Pages are UserControls placed in the page panel |
| Web pages | Login and dashboard only, through one shared `WebPageView` control (ARCHITECTURE.md section 9) |
| Panels | `AppPanel` class that draws the 8 px corners. `StackPanel` for parts below each other |
| Main button | Small `AppButton` class: flat, 6 px corners, icon, hover, disabled and working states |
| Tables | One `AppGrid` class based on DataGridView: `EnableHeadersVisualStyles = False`, no row headers, no lines, soft tint under the mouse, full-row select, read-only, double-buffered |
| Status and progress | Draw in the grid's `CellPainting` event |
| Small windows | `AppDialog` (title, close button, shadow) and `ActionDialog` (Go back and one action). Esc closes, Enter runs the action |
| Resizing | `Dock` and `TableLayoutPanel`, not fixed positions |
| Display scaling | `AutoScaleMode = Dpi`; check at 100% and 125%. Set heights in code with `Theme.Px` |
| Small screens | Give up the least useful part instead of cutting text: `AppGrid.HideWhenNarrow` leaves out a column, the details panel leaves out the tray, a small window makes its table shorter |
| Keyboard | Tab order follows reading order; every input has a label |

No paid control library is needed.

## 9. Still needed from the client

- Shop name to show on screen (until then: "Bakeshop")
- Logo file (until then: the name in text)
