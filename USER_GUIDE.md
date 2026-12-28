# Staff guide

How to take orders, plan a bake, count the pieces, and keep the stock right.

<!-- Pictures: see "Pictures to add" at the end -->

## Sign in

Type your username and password, then press Enter. Tick **Remember my username** if you are the only one on this computer.

Five wrong tries lock your username for 15 minutes. If you leave the computer for 15 minutes, the app locks by itself. Sign in again and you are back where you were.

## The pages

| Menu | Page | What it answers |
|---|---|---|
| **Dashboard** | | How is today going? Click anything to open it |
| **Production** | Production list | What is planned, in progress and done? |
| | New production | What will we bake next? |
| **Orders** | | Who ordered what, and when is it due? |
| **Inventory** | Stock management | How many are left? Put stock in, take it out, or correct a wrong count |
| | Ingredients | What is good, low or out of stock? |
| | Stock and expiry | What do we have, and what expires first? |
| | Stock movements | What went in and out, when, and who did it? |
| **Products** | Products | What do we sell, for how much, and how many are left? |
| | Bill of materials | What goes into one batch, and how many can we make now? |
| **Reports** | | What happened in these days? |
| **Settings** | See "For the administrator" | Only the administrator sees this |

All pages update by themselves, every 30 seconds. You do not have to press anything. At the top right two arrows turn while the page is read, and then you see the time, for example **Updated 14:32**. A row that lights up has just changed.

If it says **Could not refresh**, the app tries again by itself every 5 seconds. Tell your administrator if it stays.

**To sort a table,** click the name of a column. Click again for the other way round, and once more for the usual order. Stock movements and System logs are always newest first.

## One bake, from start to end

### 1. Plan it
1. Press **New production**.
2. Choose **Planned**, or **For an order** if a customer ordered it. Then choose the product or the order on the left.
3. Type the pieces, or use **−** and **+** to go up and down by one batch.
4. Look at the table. **Enough** is good. **Short** means you need more of that material.
5. Press **Save as planned**, or **Start production** to start at once.

**View recipe** shows what goes into one batch.

You can save a plan even if something is short. You cannot start it until there is enough.

### 2. Start it
If you only saved it, choose the production in the list and press **Start production**. The materials are now set aside, so nobody else can plan with them. They are still in stock.

### 3. Count the pieces
Press **Record output** as often as you like, for example after each tray.
- **Good pieces**: can be sold.
- **Rejected pieces**: burnt, broken, too small. They used up materials, so count them too.

The tray fills up as you type. **Stock does not change yet.**

### 4. Complete it
Press **Complete production** when the bake is finished. You see each material: how much there is, how much goes out, and what is left. If it is right, press **Complete production** again.

Now the stock changes: materials out, good pieces in. **This cannot be undone**, so check the pieces first.

### If you do not make it
Press **Cancel production** and type the reason. This works only while no pieces are recorded.

## An order, from start to end

1. **Take it.** Open **Orders** and press **New order**: customer, product, quantity and due date. One order is for one product. It is now **Pending**. For more products or customers, press **Save and add another**.
2. **Confirm it.** When the customer is sure, press **Confirm order**.
3. **Bake it, if needed.** If there is too little stock, press **Plan production**. This also confirms the order. Then bake as above.
4. **Complete it.** When the customer gets the products, press **Complete order**. The products go out of stock, and the total counts as revenue of today. **This cannot be undone.**

If the customer does not want it any more, press **Cancel order** and type the reason. If its production is still open, complete or cancel the production first.

## When a delivery comes

1. Open **Ingredients** and choose the ingredient.
2. Press **Receive stock**.
3. Type the quantity. Tick the expiry date and choose the one on the package. Leave the tick off if it does not expire.
4. More in the same delivery? Press **Receive and add another** and choose the next ingredient.

## Stock management

Open **Inventory**, **Stock management**. Products and ingredients are in one list. Choose one, then:

| Press | When | You type |
|---|---|---|
| **Stock in** | Something came in | The quantity. The expiry date is optional: a product gets one by itself |
| **Stock out** | Something is spoiled, damaged or lost | The quantity and the reason. What expires first goes out first |
| **Correct count** | You counted the shelf and the number is different | The number you counted, and the reason. The app works out the difference |
| **History** | You want to see who changed what, and when | Nothing |

- What you sell goes out by itself when an order is completed, and what you bake with when a production is completed. Do not take it out again here.
- If nothing is on hand, only **Stock in** and **History** can be used.

## Old or spoiled stock

1. Open **Stock and expiry**. What expires first is on top.
2. Choose **Expired** or **Expiring soon**, or click the line.
3. Press **Write off**, check the quantity, and type the reason.

The app uses the stock that expires first, by itself. It never uses expired stock.

## Reports

Open **Reports**, choose the report and the days. The summary is at the bottom. **Export to Excel** saves it as a file that Excel opens.

## For the administrator

| To do | Where |
|---|---|
| Add, change or remove an ingredient | **Ingredients** |
| Add or delete a product, change a price | **Products**. Old orders keep their old price |
| Add a person, change a role or password, switch somebody off | **Settings**, **Users** |
| Change the shop name | **Settings**, **Company information** |
| See who did what | **Settings**, **System logs** |
| Save all data in a file, or go back to an older one | **Settings**, **Backup and restore** |

- Something that was used before is not deleted, only taken out of use. Find it under **Not in use** and press **Use again** to bring it back.
- A new product cannot be produced until its recipe is added. That is done in the database, not in the app.
- You cannot change your own role or switch yourself off. Ask another administrator.
- If you change somebody's role or switch them off, the app asks them to sign in again.
- **Restore** replaces everything entered after that backup. Tell everybody to close the app first.

## Words you will see

| Word | Meaning |
|---|---|
| On hand | Everything on the shelf, also what is expired |
| Set aside | Already promised to a production in progress |
| Available | What you can still plan with |
| Lot | One delivery or one bake, with its own expiry date |
| Low | Time to order more |
| Planned production | Baked for the shop |
| Order-based | Baked for one customer order |
| Pending, Confirmed | The order is new; the customer is sure |

## Messages

| Message | What to do |
|---|---|
| Not enough materials: Cake flour (need 3, available 2.5 kg) | Make fewer pieces, or wait for the delivery |
| Good quantity is more than the planned quantity. | Count again. You cannot record more than planned |
| Only a planned production can be started. Refresh the list. | Somebody else already started it |
| Not enough finished products: need 48, available 12. | Bake more first. Expired products do not count |
| The production for this order is still open. Complete or cancel it first. | Finish the production, then the order |
| Only an administrator can do this. | Ask the administrator |
| Your role can look, but not change anything. | Ask the administrator if you need to change things |
| This did not work. Nothing was changed. | Try again. If it stays, call the administrator |

## Keys

| Key | Does |
|---|---|
| Ctrl + N | New: an order on the Orders page, an ingredient on the Ingredients page, and so on. On other pages, a new production |
| Ctrl + S | Save |
| Ctrl + F | Search |
| F5 | Read everything again |
| Enter | In a small window: the next box. After the last box it saves |
| Ctrl + Enter | Save, and type the next one |
| Esc | Go back |

---

**Pictures to add** (take them with the shop's own data): sign in, dashboard, New production with one material short, a production in progress with its details, Record output, Complete production, an order with its details, Ingredients, a report, Stock and expiry with Write off.
