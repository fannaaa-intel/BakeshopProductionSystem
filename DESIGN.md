# DESIGN: Bakeshop Production Management System

**Theme:** Blueberry, chosen by the client.

**Reference:** open `design/prototype.html` in a browser and click through. Pictures are in `design/screens/`. They set the content of the main screens. Where this file says more, this file wins: the app has softer shapes, thinner lines, and no Windows title bar. The prototype's sign-in screen is replaced by section 5. It does not have the screens of the client revision (version 1.1.0): those follow the picture that the client's adviser approved, in this theme.

## 1. Principles

1. **Easy on day one.** A new staff member finds the next step without training. One filled button per area, and it is the next step.
2. **Show stock before it changes.** Nobody completes a production without seeing before, deduct and after.
3. **Say what is wrong and what to do.** "Cocoa powder is short" and not "Error".
4. **Same place, every screen.** Menu left, title top, main button top right.
5. **Alive, not busy.** Things move when something happens: a bar fills, a number counts up, a row lights up after a change, the arrows turn while a page is read. Nothing blinks or loops for decoration, except the pattern on the login.
6. **Like a modern web page.** White cards with a thin soft edge and a soft shadow on a light page, a soft band behind table headers, a thin line under each row. The strong border is only for a box to type in, and it turns blue while in use.
7. **Real data only.** No sample numbers or names in the code.

## 2. Blueberry colours

| Token | Use | Colour |
|---|---|---|
| Side | Side menu, at the top | `#252C55` |
| SideDeep | Side menu, at the bottom | `#1A1F42` |
| SideText | Menu text | `#C9CEE6` |
| SideOn | Current menu item | `#3A4480` |
| SideOnText | Current menu text | `#FFFFFF` |
| Mark | 3 px marker, note edge | `#9DB0FF` |
| Bar | Top bar | `#FFFFFF` |
| BarText | Page title | `#20233A` |
| BarMuted | Role under the name | `#585D78` |
| AccentLight | Top of a main button and of the chosen filter: it runs into Accent | `#5468D4` |
| Accent | Main button, progress | `#3B4DAE` |
| AccentHover | Main button, mouse over | `#303F91` |
| AccentPressed | Main button, mouse down | `#283580` |
| OnAccent | Text on main button | `#FFFFFF` |
| AccentText | Selected filter text | `#34459C` |
| Back | Page background | `#F3F4FA` |
| Surface | Tables, panels | `#FFFFFF` |
| Line | Border of a white button, empty step, scroll thumb | `#D6D9E8` |
| InputLine | Border of a text box, scroll bar under the mouse | `#9AA3AC` |
| ScrollThumb | Scroll bar | `#BFC4DA` |
| Head | Empty bun, loading rows, button under the mouse | `#E9EBF6` |
| TableHead | Band behind table headers | `#F7F8FD` |
| Selected | Selected row | `#DFE3F7` |
| Track | Empty part of a progress bar | `#DDE1E5` |
| Text | Main text | `#20233A` |
| Muted | Second-level text | `#585D78` |
| DisabledText | Text on a disabled button | `#8B9097` |

The same values go in `Theme.vb` and in `Web/shared/theme.css`. No other file holds a colour.

The dashboard chart has two colours: planned is Accent, order-based is OrderBased `#2E9E6B` (`--order-based`, only in `theme.css`). The pair was checked for colour blindness. OrderBased is only for the chart.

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

A status label has a dot in the colour of its text in front of the word.

Every text and background pair above has a contrast of at least 4.5 to 1, except disabled text. Colour never carries meaning alone: there is always a word, a plus or a minus.

There is no dark theme. The Windows calendar and other small Windows parts stay light, so it would look unfinished.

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
| Top bar | 56 px high: page title, and one line below it that says what the page is for |
| Menu item | 44 px high; inside a group 36 px |
| Buttons and inputs | 36 px high |
| Table rows, header | 41 px, 36 px |
| Page padding, gap between parts | 24 px, 16 px |
| Corners | Panels 10 px, buttons and inputs 8 px, status labels fully round |
| Scroll bars | Never the Windows ones. A round thumb of 4 px without arrows, only if there is something to scroll. Under the mouse 8 px and darker, blue while it is dragged |
| Icons | Segoe MDL2 Assets, 16 px in buttons, 18 px in the menu |

## 4. Screens

| Screen | Must show | Main button |
|---|---|---|
| Sign in | See section 5 | Sign in |
| Dashboard | See section 6 | New production |
| Productions | Status filters with counts, search; second row: type (All types, Planned production, Order-based), From, To. List with photos and type. Details of the selected row: tray of buns, figures, the order it is for, steps, recorded pieces | New production; in details, the next step |
| Orders | Filters with counts, search, order no., customer, product, quantity, total, due date, status. Details: figures, steps, its production, and if there is enough stock | New order; in details, the next step |
| Stock management | Filters: All, Products, Ingredients, Low stock (also what is out), Out of stock. Item with photo, kind, on hand, unit, status. Details: on hand, set aside, available. What is not in use shows while something is left of it | In details: Stock in, Stock out, Correct count, History. Grey when there is nothing on hand |
| Ingredients | Filters: All ingredients, Low stock (also what is out), Out of stock. Available, unit, low at, status. Details: on hand, set aside, available | Add ingredient; in details, Receive stock |
| Products | Photo, code, price, stock, status. Details: price, stock, days it stays good, a warning if it has no recipe or price | Add product; in details, Edit |
| Bill of materials | Products, recipe, batch size, stock, how many can be made | New production |
| New production | Choice: Planned or For an order. Products or open orders with photos, pieces (− and + change one batch), batches, date, remarks, material check, View recipe | Start production; second, Save as planned |
| Record output | Good so far, good pieces, rejected pieces, the new total and a tray that fills while typing | Record output |
| Complete production | Each material: on hand, deduct, after. Product: added, after | Complete production |
| Stock movements | Date, production no., item, lot, expiry, movement, signed quantity, person, reason; filters: kind, days, search | None |
| Stock and expiry | Item, lot, on hand, expiry date, days left; filters: All, Expiring soon, Expired. Details: this lot, and all lots of the item | Write off, for the selected lot |
| Reports | Production, Product, Order or Inventory report; From, To; table; summary below | Export to Excel |
| Users | Name, username, role, last sign-in, status | Add user |
| Company information | Shop name, address, contact number, email | Save |
| System logs | When, who, what, details; filters: kind, days, search | None |
| Backup and restore | Backup files with time and size. Restore asks to type RESTORE | Back up now |

**Buttons in the details panel**

| Status | Main | Second |
|---|---|---|
| Planned | Start production | Cancel production |
| In progress, no pieces recorded | Record output | Cancel production |
| In progress, some good recorded | Complete production | Record output |
| In progress, only rejected recorded | Record output | None |
| Completed or Cancelled | None | None |

**Buttons in the details of an order**

| Status | Buttons |
|---|---|
| Pending | Confirm order, Plan production if stock is short, Cancel order |
| Confirmed, enough stock | Complete order, View production if there was one, Cancel order |
| Confirmed, stock is short | Plan production, Cancel order |
| Its production is planned or in progress | View production |
| Completed or Cancelled | View production, if there was one |

Viewers see no buttons that change data. Only administrators see Settings and the buttons that add, edit or remove ingredients and products.

**Empty, waiting and failed**

| When | Show |
|---|---|
| No productions yet | "No productions yet. Create the first one." with New production |
| No match | "Nothing matches your search." with Clear search |
| Saving | Button disabled until the answer comes back, so it cannot be clicked twice |
| Cannot save | "This did not work. Nothing was changed. Try again, or ask your administrator." Details go to the log |
| Cannot load a page | "This page could not load. Try again, or ask your administrator." with Try again |
| Cannot refresh an open page | The page stays, with "Could not refresh. Showing figures from 23:38." in the top bar. The app tries again every 5 seconds |
| A rule is broken | The message from the database, as it is |

## 5. Web login

A web page inside the app. It must feel alive and be the first sign that this is a modern system.

**Layout:** two columns. The left 55% is deep blueberry (`Side`) with the pattern and the quote. The right side is `Back` with a soft light at the bottom, and date and time on top. In the middle floats one white card, 408 px wide with 20 px corners and a deep shadow: the BakeSync logo, the greeting and the form. There is only one logo here. In a window narrower than 1080 px only the time shows, without the date. The boxes are 44 px high and the button 46 px, with a person, a lock and an eye icon. The top stays plain `Back`, because the app draws the window buttons there.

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
| Signed in | A white page opens out of the card and covers everything, then the main window opens (about 2 seconds) |

**The form**

| Part | Behaviour |
|---|---|
| Greeting | Good morning, afternoon or evening, from the computer's clock |
| Date and time | Live |
| Username | Focused on open. Filled in if remembered; then the password is focused |
| Password | Button to show or hide it. Notice when Caps Lock is on |
| Remember my username | Saves the username only, never the password |
| Sign in button | An arrow, which becomes a turning ring while it is working. Cannot be clicked twice. Enter does the same |
| Wrong details | "The username or password is not correct." Same text for both. A short shake |
| Locked | "Too many tries. Try again in 14:32", counting down. The button is off until it ends. The lock is for that username only |
| Success | A white page (`Surface`). In the middle: the initials in a blue circle, a crust ring that closes around it, a green tick, "Welcome," (for the same person after the lock screen "Welcome back,"), the name in large letters, the role, and a bar that fills over "Opening BakeSync". Bread shapes stand in steps at the top left and the bottom right. The full name, because a first name alone is wrong for names like "System Administrator" |
| Cannot sign in for another reason | "Cannot sign in right now. Ask your administrator." |

**Must not appear:** database status, "connected" or "online" labels, server names, or technical errors.

**Rules:** no internet needed, so no web fonts or outside files. Works by keyboard. If Windows is set to reduce motion, nothing moves and the quote stays the same. Smooth at 60 frames a second on an ordinary computer: animate only position, scale and opacity. The ring and the tick of the welcome are small lines that are drawn.

## 6. Dashboard and added elements

**Dashboard.** Also a web page, using the same setup as the login. Every number is live.

From top to bottom: greeting, date and New production; the four figures in one strip; then on the left today's bakes and the last 7 days, on the right materials to watch and recent production.

- "Today's bakes" is the main element. Each bake is a card with its photo and a tray of 24 buns that fills as good pieces are recorded. One or two bakes fill the room with larger buns. Three or more have one row of small buns each.
- The four figures sit in one strip, not in four separate cards. They count up when they change.

| Figure | Note beside it |
|---|---|
| Produced today, in good pieces | Rejected pieces |
| Pending orders | When the next one is due |
| Low stock items, also what is out of stock | How many are out of stock |
| Today's revenue, in ₱, from orders completed today | How many orders |

- The chart "Good pieces, last 7 days" has two bars a day: planned and order-based. It has a legend, starts at zero, and shows the numbers on hover.
- "Recent production" lists the newest productions with type and status. "View all" opens the Productions list. Who did what is in Settings, System logs.
- Clicking a figure, bake, material or production opens it.
- First day, no data: say what will appear and offer New production.

**Elements across the system**

| Element | Where | Behaviour |
|---|---|---|
| Menu groups | Side menu | See below. A click on a group opens its first page and closes the other groups |
| Menu icons and counts | Side menu | Counts for productions in progress, pending orders, low ingredients, and lots expired or expiring soon. A closed group shows the count of its pages |
| User menu | Top right | Name, role, About, Sign out |
| Refresh sign | Top bar of every page, left of the name | Two arrows in a circle. They turn, at least one whole turn, while the page is read, with "Refreshing". Then "Updated 14:32". Amber when it failed. It is not a button. If Windows is set to show no animations, only the words change. Not on the sign-in page and in small windows: those do not refresh |
| Sorting | Table headers | First click up, second down, third back to the order of the page. An arrow shows it. What is empty stays last. The file for Excel keeps the order of the page |
| Tray of 24 buns | Dashboard, production details, Record output | Fills bun by bun. Only a full plan fills the tray |
| Status steps | Production details | Planned, In progress, Completed, with who and when |
| Progress bar | Lists | Fills to the new value after output is recorded |
| Toast message | Bottom right | "Production PRD-000012 completed". Closes after 4 seconds |
| Changed row | Lists | Lights up for 2 seconds after a change |
| Dim background | Behind every small window | The main window goes dim |
| Slim scroll thumb | Tables | Thin and rounded instead of the Windows scroll bar |
| Fade at the bottom | Lists on the dashboard | While there is more below, the last row fades out instead of being cut. At the end of the list nothing fades |
| Loading rows | Lists | Grey placeholder rows, only if loading takes more than 0.3 seconds |
| Product photo | Every list and panel with a product | Small square photo; first letter of the name if there is none |
| Days left | Stock and expiry, movements | "3 days left", "Expires today", "Expired" |
| Lock screen | Whole app | After 15 minutes idle, back to the login with the username kept |

**The side menu**

| Group | Pages |
|---|---|
| Dashboard | |
| Production | Production list, New production |
| Orders | |
| Inventory | Stock management, Ingredients, Stock and expiry, Stock movements |
| Products | Products, Bill of materials |
| Reports | |
| Settings, only for administrators | Users, Company information, System logs, Backup and restore |
| Sign out, at the bottom | |

## 7. Wording

- Sentence case. Short verbs. The button and the window title use the same words.
- Say "production", "material", "pieces" and "batch". Never "record ID", "null" or "transaction".
- Orders: "Confirm order", "Plan production", "Complete order", "Cancel order". A production is "Planned" or "Order-based".
- Money: ₱1,250.00.
- Quantities follow the unit: 10.000 kg, 20 pc. Dates: 27 Dec 2026. Times: 04:42.
- Numbers align right in tables.

## 8. Building it in Windows Forms

| Part | How |
|---|---|
| Theme | One class, `Theme.vb`, one property per token. No colour typed anywhere else |
| Main window | One form: menu panel, top bar panel, page panel. Pages are UserControls placed in the page panel |
| Web pages | Login and dashboard only, through one shared `WebPageView` control (ARCHITECTURE.md section 9) |
| Panels | `AppPanel` class that draws the 10 px corners and the shadow (`Draw.Card`). `StackPanel` for parts below each other |
| Main button | Small `AppButton` class: 8 px corners, the main one a little lighter at the top, icon, hover, disabled and working states |
| Tables | One `AppGrid` class based on DataGridView: `EnableHeadersVisualStyles = False`, no row headers, a header band, a thin line under each row, a blue mark on the chosen row, soft tint under the mouse, full-row select, read-only, double-buffered |
| Status and progress | Draw in the grid's `CellPainting` event |
| List pages | `ListPage`: filters, search, table and `SideDetails` with up to four buttons. Orders, Stock management, Ingredients, Products and Users use it |
| Small windows | `AppDialog` (title, close button, shadow) and `ActionDialog` (Go back and one action). Esc closes. Enter goes to the next box and saves after the last one, Ctrl+S saves at once. Where many are typed after each other there is a second button, Save and add another (Ctrl+Enter) |
| Scroll bars | `Draw.ScrollThumb` draws all of them. `AppGrid` for tables, `SlimListScroll` for product lists and drop-downs, `ScrollHolder` for the details panel, `dashboard.css` for the dashboard |
| Resizing | `Dock` and `TableLayoutPanel`, not fixed positions |
| Display scaling | `Theme.ScaleOnce` makes each window and page larger once, after its last control is added. Not `AutoScaleMode`: it runs too early here. Check at 100%, 125% and 150%. Set heights in code with `Theme.Px` |
| Small screens | Give up the least useful part instead of cutting text: `AppGrid.HideWhenNarrow` leaves out a column, the details panel leaves out the tray, a small window makes its table shorter |
| Keyboard | Tab order follows reading order; every input has a label |

No paid control library is needed.

**The logos.** BakeSync is the system, CJTEN'S Bakeshop is the shop. The logos keep their own colours; the rest of the screen stays Blueberry. They always stand on white.

| Place | Logo |
|---|---|
| Sign in | Only BakeSync, in the card above the form |
| Side menu | Only the cake of CJTEN'S, on a white tile of 36 px, with the shop name beside it |
| About | Both |
| Icon of the app and its windows | The cake. BakeSync has too many small parts to read at that size |
| Window title | "BakeSync - " and the shop name |

## 9. Still needed from the client

- A larger file of the CJTEN'S logo. The one we have is 480 x 483 px: enough for the screens, too small for a poster or a tarpaulin
