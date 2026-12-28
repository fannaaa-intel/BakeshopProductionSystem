# Sources of the sample data

For testing only. The client's own products, recipes and shelf lives replace these before going live. All pages were read on 27 December 2026, and the ones for the client's products on 28 December 2026.

## Photos

Each photo was cropped to a square and resized to 600 x 600 px. Nothing else was changed. Files are in `src/BakeshopProduction/Images/`.

| File | Product | Photographer | Licence | Original |
|---|---|---|---|---|
| `pandesal.jpg` | Pandesal | Obsidian Soul | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Pan de sal (Philippines) 02](https://commons.wikimedia.org/wiki/File:Pan_de_sal_(Philippines)_02.jpg) |
| `ensaymada.jpg` | Ensaymada | Obsidian Soul | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Filipino ensaymada (ensaimada)](https://commons.wikimedia.org/wiki/File:Filipino_ensaymada_(ensaimada).jpg) |
| `spanish-bread.jpg` | Spanish bread | Obsidian Soul | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Spanish bread - Philippines 05](https://commons.wikimedia.org/wiki/File:Spanish_bread_(Se%C3%B1orita_bread)_-_Philippines_05.jpg) |
| `monay.jpg` | Monay | Obsidian Soul | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | [Pan de monja (Monay) Philippines](https://commons.wikimedia.org/wiki/File:Pan_de_monja_(Monay)_Philippines.jpg) |
| `mamon.jpg` | Mamon | BrokenSphere | [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/) | [Mamon](https://commons.wikimedia.org/wiki/File:Mamon.JPG) |

**All other photos** (30 files, also `pan-de-coco.jpg`) come from the client, 28 December 2026. The product name and price were cut away and the picture was resized to 600 x 600 px. Also covered: a small mark of a picture tool on the egg pie, a black spot on the cheesy ensaymada, and a blue patch beside the hotdog bun. Only the client can say if they may use these pictures.

**Logos** (`logo-bakesync.png`, `logo-cjtens.png`, `logo-cake.png`, `app.ico`) come from the client, 28 December 2026. Only the background was cleaned and the edges were cut. The cake is a part of the CJTEN'S logo.

**Credit needed.** CC0 photos need no credit. The CC BY-SA photo (mamon) may be used only with the photographer's name, the licence and a note that it was cropped. The app shows that credit in About. The cropped version stays under the same licence.

## Recipes

Only quantities were used, never the instructions. Home recipes were multiplied up to one bakery batch.

| Product | Source | Source makes | Multiplied by | One batch |
|---|---|---|---|---|
| Pandesal | [The Little Epicurean](https://www.thelittleepicurean.com/pandesal-filipino-bread-rolls/) | 24 | 5 | 120 |
| Ensaymada | [Foxy Folksy](https://www.foxyfolksy.com/ensaymada-recipe/) | 16 | 3 | 48 |
| Spanish bread | [Foxy Folksy](https://www.foxyfolksy.com/filipino-spanish-bread-recipe/) | 16 | 6 | 96 |
| Pan de coco | [The Unlikely Baker](https://theunlikelybaker.com/filipino-pan-de-coco-recipe/) | 12 | 4 | 48 |
| Monay | [Kawaling Pinoy](https://www.kawalingpinoy.com/monay/) | 12 | 4 | 48 |
| Mamon | [The Unlikely Baker](https://theunlikelybaker.com/filipino-mamon-recipe/) | 12 | 4 | 48 |

**From cups to grams:** [King Arthur Baking, Ingredient Weight Chart](https://www.kingarthurbaking.com/learn/ingredient-weight-chart). For example, 1 cup of flour is 120 g and 1 large egg is 1 piece. Milk and coconut milk are in litres, with 1 cup = 0.237 L.

**Our own simplifications**
- Pandesal: the source says breadcrumbs "as needed". The amount is from [Kawaling Pinoy](https://www.kawalingpinoy.com/pandesal/), half a cup for 24.
- Ensaymada: 3 egg yolks are counted as 3 whole eggs. Yeast is 8 g, the middle of the source's 7 to 9 g.
- Mamon: butter and sugar for the top are left out, because the source gives no amount. Cream of tartar is an estimate of 3 g per teaspoon.
- Oil for greasing and vanilla are left out.
- "Active dry" and "instant" yeast are one material, Dry yeast.

## Shelf life

Days at room temperature. Where sources differ, the shorter time was used.

| Product | Days | Source |
|---|---|---|
| Pandesal | 3 | [The Little Epicurean](https://www.thelittleepicurean.com/pandesal-filipino-bread-rolls/): 3 days in an airtight container |
| Ensaymada | 3 | [Simply Bakings](https://simplybakings.com/ensaymada/): up to 3 days in an airtight container |
| Spanish bread | 2 | No source for this bread was found. Used the general rule for buns enriched with butter and sugar: up to 2 days, [America's Test Kitchen](https://www.americastestkitchen.com/articles/7254-how-to-store-homemade-bread) |
| Pan de coco | 2 | Same general rule. [Eat PH](https://eatph.com/pan-de-coco/) says a week, so the shorter time was used |
| Monay | 3 | [Kawaling Pinoy](https://www.kawalingpinoy.com/monay/): about 3 to 4 days in an airtight container |
| Mamon | 2 | [The Unlikely Baker](https://theunlikelybaker.com/filipino-mamon-recipe/): up to 2 days on the counter |

These are home-baking guides, not laboratory tests. The shop must set its own shelf life.

## The client's products (`09_client_products.sql`)

Names, prices and photos are the client's. **Everything below is a sample until the client gives their own**: they had no answer yet.

| Product | Quantities from | One batch |
|---|---|---|
| Egg Pie (slice), Egg Pie (whole) | [Foxy Folksy](https://www.foxyfolksy.com/egg-pie-recipe/), one pie of 8 slices, x 6. Condensed milk: 1 cup, the least the source gives | 48 slices or 6 pies |
| Kababayan | [Foxy Folksy](https://www.foxyfolksy.com/kababayan-bread/), 24, x 4 | 96 |
| Custard Cake | [Panlasang Pinoy](https://panlasangpinoy.com/filipino-asian-dessert-food-leche-flancustard-cake-recipe/), x 4. The source does not say how many it makes: 12 is our estimate | 48 |
| Choco Crinkles | [RecipeTin Eats](https://www.recipetineats.com/chocolate-crinkle-cookies/), 22, x 4 | 88 |
| Star Bread | [Foxy Folksy](https://www.foxyfolksy.com/star-bread-putok/), 20, x 5 | 100 |
| Macaroons | [Foxy Folksy](https://www.foxyfolksy.com/coconut-macaroons-filipino-version/), 55, x 2 | 110 |
| Brownies | [Foxy Folksy](https://www.foxyfolksy.com/easy-brownie-recipe/), 16, x 3, without nuts | 48 |
| Ube Cheesedesal | [Plugra](https://plugra.com/?p=1436), 20, x 6 | 120 |
| Baked Yema Donut, Cheesy Donut, Baked Choco Lanay | Dough: [Foxy Folksy](https://www.foxyfolksy.com/baked-doughnuts-without-using-doughnut-pan/), 12, x 4. **Fillings: our estimate** | 48 |
| Creamcheese, Cheesy and Classic Ensaymada | The Ensaymada above. 96 smaller ones for the two cheaper kinds, and the cream cheese: **our estimate** | 48 or 96 |
| Buttered Cheese Mamon, Half Moon | The Mamon above. Butter and cheese on top: **our estimate** | 48 |
| Banana Sliced | [RecipeTin Eats](https://www.recipetineats.com/banana-bread/), one loaf, x 3, without spices, with all-purpose cream in place of sour cream. 10 slices from a loaf. **Icing and almonds: our estimate, from the photo** | 30 slices |
| Buko Roll | Dough: [Foxy Folksy cheese rolls](https://www.foxyfolksy.com/filipino-cheese-rolls/), 16, x 3. **Filling: our estimate** | 48 |
| Cheesy Hotdog & Ham, Braided Hotdog, Hotdog Bun, Ham & Hotdog Bun, Ham & Cheese, Ham & Egg, Tuna Bread, Cheesy Veggies, Pizza Solo, Spring Rolls | The same dough, x 1.5. **Everything on top or inside: our estimate, from the photo** | 24 |
| Londress | **Our estimate.** No recipe was found under this name. The photo shows a slice of a loaf with raisins, so it is the banana loaf with milk and raisins in place of banana | 30 slices |

| Days | Products | Why |
|---|---|---|
| 1 | Everything with hotdog, ham, tuna, vegetables or meat floss | Our estimate, on the safe side |
| 2 | Donuts, choco lanay, creamcheese ensaymada, ube cheesedesal, buko roll, egg pie, custard cake, buttered mamon, half moon | The general rule for enriched buns above, and the Mamon above. For egg pie and custard cake: our estimate, kept cold |
| 3 | Kababayan, brownies, star bread, cheesy and classic ensaymada | Kababayan: its source, up to 3 days. Ensaymada and star bread: as Ensaymada and Monay above. Brownies: our estimate |
| 4 | Banana Sliced, Londress | Banana bread: its source, 4 to 5 days. Londress: our estimate |
| 5 | Choco Crinkles | Its source |
| 7 | Macaroons | [The Unlikely Baker](https://theunlikelybaker.com/filipino-coconut-macaroons-recipe/): up to a week |

The low-stock levels are made up. All of these products and the 20 new ingredients start with no stock.

## Made up for testing

Stock quantities, reorder levels, the expiry dates of raw materials, the people's names, and the production history are examples. They do not come from a source.
