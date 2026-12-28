-- 6_client_products.sql, version of 2026-12-28. Made by make_release.ps1 from: 09_client_products

-- ============================================================
-- The client's products: names, prices and photos, from the pictures they sent on 28 Dec 2026, and the name of their shop.
-- Run it ONCE, after 08_stock_management.sql, on a database that has the sample data.
--
--   FROM THE CLIENT:  names, prices, photos, the shop name.
--   SAMPLES ONLY:     recipes, days until it expires, pieces from one batch, low-stock levels.
--                     The client had no answer for these yet. SOURCES.md says where each came from.
--                     The shop must replace them before it bakes with them.
--
-- It adds 30 products and 20 ingredients, all with NO stock: use Stock in for what is really there.
-- Pan de coco (FG-004) stays and gets the client's price. The other five sample products are only
-- taken out of use, not deleted: their orders, productions and stock stay.
-- It changes everything, or nothing if something is wrong.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

-- code, name, unit, low at
CREATE TEMPORARY TABLE in_materials (code VARCHAR(20) PRIMARY KEY, name VARCHAR(100) NOT NULL, unit VARCHAR(10) NOT NULL, reorder_level DECIMAL(14,4) NOT NULL);
INSERT INTO in_materials VALUES
  ('RM-020', 'Condensed milk', 'kg', 2),
  ('RM-021', 'Evaporated milk', 'L', 1),
  ('RM-022', 'All-purpose cream', 'L', 1),
  ('RM-023', 'Cream cheese', 'kg', 0.5),
  ('RM-024', 'Ube halaya', 'kg', 1),
  ('RM-025', 'Cocoa powder', 'kg', 0.5),
  ('RM-026', 'Chocolate', 'kg', 1),
  ('RM-027', 'Banana', 'pc', 12),
  ('RM-028', 'Raisins', 'kg', 0.5),
  ('RM-029', 'Young coconut', 'kg', 1),
  ('RM-030', 'Hotdog', 'pc', 24),
  ('RM-031', 'Ham slice', 'pc', 24),
  ('RM-032', 'Canned tuna', 'kg', 1),
  ('RM-033', 'Mixed vegetables', 'kg', 0.5),
  ('RM-034', 'Mayonnaise', 'kg', 0.5),
  ('RM-035', 'Ketchup', 'kg', 0.5),
  ('RM-036', 'Tomato sauce', 'kg', 0.5),
  ('RM-037', 'Meat floss', 'kg', 0.25),
  ('RM-038', 'Baking soda', 'kg', 0.05),
  ('RM-039', 'Sliced almonds', 'kg', 0.1);

-- code, name, price, days until it expires, pieces from one batch, low at, photo in the Images folder
CREATE TEMPORARY TABLE in_products (code VARCHAR(20) PRIMARY KEY, name VARCHAR(100) NOT NULL, unit_price DECIMAL(12,2) NOT NULL, shelf_life_days SMALLINT UNSIGNED NOT NULL,
  pieces_per_batch DECIMAL(14,4) NOT NULL, reorder_level DECIMAL(14,4) NOT NULL, photo VARCHAR(100) NOT NULL);
INSERT INTO in_products VALUES
  ('FG-007', 'Baked Yema Donut', 10, 2, 48, 12, 'baked-yema-donut.jpg'),
  ('FG-008', 'Buttered Cheese Mamon', 20, 2, 48, 12, 'buttered-cheese-mamon.jpg'),
  ('FG-009', 'Creamcheese Ensaymada', 35, 2, 48, 12, 'creamcheese-ensaymada.jpg'),
  ('FG-010', 'Ube Cheesedesal', 5, 2, 120, 12, 'ube-cheesedesal.jpg'),
  ('FG-011', 'Banana Sliced', 10, 4, 30, 12, 'banana-sliced.jpg'),
  ('FG-012', 'Londress', 5, 4, 30, 12, 'londress.jpg'),
  ('FG-013', 'Egg Pie (slice)', 20, 2, 48, 12, 'egg-pie.jpg'),
  ('FG-014', 'Egg Pie (whole)', 200, 2, 6, 2, 'egg-pie.jpg'),
  ('FG-015', 'Custard Cake', 35, 2, 48, 12, 'custard-cake.jpg'),
  ('FG-016', 'Brownies', 5, 3, 48, 12, 'brownies.jpg'),
  ('FG-017', 'Cheesy Hotdog & Ham', 25, 1, 24, 12, 'cheesy-hotdog-ham.jpg'),
  ('FG-018', 'Cheesy Donut', 10, 2, 48, 12, 'cheesy-donut.jpg'),
  ('FG-019', 'Kababayan', 5, 3, 96, 12, 'kababayan.jpg'),
  ('FG-020', 'Cheesy Ensaymada', 10, 3, 96, 12, 'cheesy-ensaymada.jpg'),
  ('FG-021', 'Tuna Bread', 25, 1, 24, 12, 'tuna-bread.jpg'),
  ('FG-022', 'Cheesy Veggies', 25, 1, 24, 12, 'cheesy-veggies.jpg'),
  ('FG-023', 'Classic Ensaymada', 8, 3, 96, 12, 'classic-ensaymada.jpg'),
  ('FG-024', 'Hotdog Bun', 25, 1, 24, 12, 'hotdog-bun.jpg'),
  ('FG-025', 'Pizza Solo', 25, 1, 24, 12, 'pizza-solo.jpg'),
  ('FG-026', 'Spring Rolls', 20, 1, 24, 12, 'spring-rolls.jpg'),
  ('FG-027', 'Half Moon', 45, 2, 48, 12, 'half-moon.jpg'),
  ('FG-028', 'Ham & Egg', 25, 1, 24, 12, 'ham-egg.jpg'),
  ('FG-029', 'Baked Choco Lanay', 10, 2, 48, 12, 'baked-choco-lanay.jpg'),
  ('FG-030', 'Macaroons', 5, 7, 110, 12, 'macaroons.jpg'),
  ('FG-031', 'Ham & Hotdog Bun', 25, 1, 24, 12, 'ham-hotdog-bun.jpg'),
  ('FG-032', 'Star Bread', 5, 3, 100, 12, 'star-bread.jpg'),
  ('FG-033', 'Ham & Cheese', 25, 1, 24, 12, 'ham-cheese.jpg'),
  ('FG-034', 'Buko Roll', 7, 2, 48, 12, 'buko-roll.jpg'),
  ('FG-035', 'Braided Hotdog', 25, 1, 24, 12, 'braided-hotdog.jpg'),
  ('FG-036', 'Choco Crinkles', 5, 5, 88, 12, 'choco-crinkles.jpg');

-- One batch: product, ingredient, quantity in the unit of the ingredient
CREATE TEMPORARY TABLE in_recipes (product VARCHAR(20) NOT NULL, material VARCHAR(20) NOT NULL, quantity DECIMAL(14,4) NOT NULL, PRIMARY KEY (product, material));
INSERT INTO in_recipes VALUES
  -- Baked Yema Donut
  ('FG-007','RM-001',1.2), ('FG-007','RM-003',0.264), ('FG-007','RM-005',0.113), ('FG-007','RM-006',0.056), ('FG-007','RM-009',0.592), ('FG-007','RM-012',12), ('FG-007','RM-013',0.018), ('FG-007','RM-014',0.012), ('FG-007','RM-020',0.794),
  -- Buttered Cheese Mamon
  ('FG-008','RM-002',0.6), ('FG-008','RM-003',0.528), ('FG-008','RM-006',0.226), ('FG-008','RM-008',0.264), ('FG-008','RM-009',0.316), ('FG-008','RM-012',20), ('FG-008','RM-014',0.006), ('FG-008','RM-015',0.016), ('FG-008','RM-016',0.006), ('FG-008','RM-019',0.24),
  -- Creamcheese Ensaymada
  ('FG-009','RM-001',1.26), ('FG-009','RM-003',0.198), ('FG-009','RM-005',0.17), ('FG-009','RM-006',0.509), ('FG-009','RM-007',0.276), ('FG-009','RM-009',0.711), ('FG-009','RM-012',9), ('FG-009','RM-013',0.024), ('FG-009','RM-014',0.014), ('FG-009','RM-019',0.339), ('FG-009','RM-023',0.72),
  -- Ube Cheesedesal
  ('FG-010','RM-001',2.808), ('FG-010','RM-003',0.546), ('FG-010','RM-006',0.336), ('FG-010','RM-009',1.422), ('FG-010','RM-012',6), ('FG-010','RM-013',0.042), ('FG-010','RM-014',0.027), ('FG-010','RM-018',0.15), ('FG-010','RM-019',0.6), ('FG-010','RM-024',1.698),
  -- Banana Sliced
  ('FG-011','RM-001',0.81), ('FG-011','RM-004',0.639), ('FG-011','RM-005',0.339), ('FG-011','RM-006',0.24), ('FG-011','RM-008',0.198), ('FG-011','RM-012',9), ('FG-011','RM-014',0.009), ('FG-011','RM-022',0.237), ('FG-011','RM-027',12), ('FG-011','RM-038',0.018), ('FG-011','RM-039',0.09),
  -- Londress
  ('FG-012','RM-001',0.81), ('FG-012','RM-004',0.639), ('FG-012','RM-006',0.24), ('FG-012','RM-008',0.198), ('FG-012','RM-009',0.474), ('FG-012','RM-012',9), ('FG-012','RM-014',0.009), ('FG-012','RM-015',0.018), ('FG-012','RM-028',0.3),
  -- Egg Pie (slice)
  ('FG-013','RM-001',0.9), ('FG-013','RM-003',0.025), ('FG-013','RM-006',0.342), ('FG-013','RM-012',24), ('FG-013','RM-014',0.036), ('FG-013','RM-020',1.836), ('FG-013','RM-021',1.062), ('FG-013','RM-022',1.062),
  -- Egg Pie (whole)
  ('FG-014','RM-001',0.9), ('FG-014','RM-003',0.025), ('FG-014','RM-006',0.342), ('FG-014','RM-012',24), ('FG-014','RM-014',0.036), ('FG-014','RM-020',1.836), ('FG-014','RM-021',1.062), ('FG-014','RM-022',1.062),
  -- Custard Cake
  ('FG-015','RM-002',0.72), ('FG-015','RM-003',1.782), ('FG-015','RM-009',1.184), ('FG-015','RM-012',48), ('FG-015','RM-015',0.016), ('FG-015','RM-016',0.006), ('FG-015','RM-020',1.588),
  -- Brownies
  ('FG-016','RM-001',0.27), ('FG-016','RM-003',0.594), ('FG-016','RM-006',0.452), ('FG-016','RM-012',6), ('FG-016','RM-014',0.005), ('FG-016','RM-015',0.006), ('FG-016','RM-025',0.168),
  -- Cheesy Hotdog & Ham
  ('FG-017','RM-001',0.66), ('FG-017','RM-003',0.099), ('FG-017','RM-006',0.17), ('FG-017','RM-009',0.356), ('FG-017','RM-012',3), ('FG-017','RM-013',0.014), ('FG-017','RM-014',0.002), ('FG-017','RM-019',0.24), ('FG-017','RM-030',24), ('FG-017','RM-031',24), ('FG-017','RM-034',0.12),
  -- Cheesy Donut
  ('FG-018','RM-001',1.2), ('FG-018','RM-003',0.264), ('FG-018','RM-005',0.113), ('FG-018','RM-006',0.056), ('FG-018','RM-009',0.592), ('FG-018','RM-012',4), ('FG-018','RM-013',0.018), ('FG-018','RM-014',0.012), ('FG-018','RM-019',0.24),
  -- Kababayan
  ('FG-019','RM-001',1.44), ('FG-019','RM-003',0.99), ('FG-019','RM-008',0.528), ('FG-019','RM-012',8), ('FG-019','RM-014',0.006), ('FG-019','RM-015',0.048), ('FG-019','RM-021',1.48),
  -- Cheesy Ensaymada
  ('FG-020','RM-001',1.26), ('FG-020','RM-003',0.198), ('FG-020','RM-005',0.17), ('FG-020','RM-006',0.509), ('FG-020','RM-007',0.276), ('FG-020','RM-009',0.711), ('FG-020','RM-012',9), ('FG-020','RM-013',0.024), ('FG-020','RM-014',0.014), ('FG-020','RM-019',0.339),
  -- Tuna Bread
  ('FG-021','RM-001',0.66), ('FG-021','RM-003',0.099), ('FG-021','RM-006',0.17), ('FG-021','RM-009',0.356), ('FG-021','RM-012',3), ('FG-021','RM-013',0.014), ('FG-021','RM-014',0.002), ('FG-021','RM-019',0.12), ('FG-021','RM-032',0.48), ('FG-021','RM-034',0.24),
  -- Cheesy Veggies
  ('FG-022','RM-001',0.66), ('FG-022','RM-003',0.099), ('FG-022','RM-006',0.17), ('FG-022','RM-009',0.356), ('FG-022','RM-012',3), ('FG-022','RM-013',0.014), ('FG-022','RM-014',0.002), ('FG-022','RM-019',0.24), ('FG-022','RM-033',0.48), ('FG-022','RM-034',0.12),
  -- Classic Ensaymada
  ('FG-023','RM-001',1.26), ('FG-023','RM-003',0.198), ('FG-023','RM-005',0.17), ('FG-023','RM-006',0.509), ('FG-023','RM-007',0.276), ('FG-023','RM-009',0.711), ('FG-023','RM-012',9), ('FG-023','RM-013',0.024), ('FG-023','RM-014',0.014),
  -- Hotdog Bun
  ('FG-024','RM-001',0.66), ('FG-024','RM-003',0.099), ('FG-024','RM-006',0.17), ('FG-024','RM-009',0.356), ('FG-024','RM-012',3), ('FG-024','RM-013',0.014), ('FG-024','RM-014',0.002), ('FG-024','RM-019',0.24), ('FG-024','RM-030',24), ('FG-024','RM-035',0.24),
  -- Pizza Solo
  ('FG-025','RM-001',0.66), ('FG-025','RM-003',0.099), ('FG-025','RM-006',0.17), ('FG-025','RM-009',0.356), ('FG-025','RM-012',3), ('FG-025','RM-013',0.014), ('FG-025','RM-014',0.002), ('FG-025','RM-019',0.36), ('FG-025','RM-031',24), ('FG-025','RM-034',0.12), ('FG-025','RM-036',0.36),
  -- Spring Rolls
  ('FG-026','RM-001',0.66), ('FG-026','RM-003',0.099), ('FG-026','RM-006',0.17), ('FG-026','RM-009',0.356), ('FG-026','RM-012',3), ('FG-026','RM-013',0.014), ('FG-026','RM-014',0.002), ('FG-026','RM-033',0.12), ('FG-026','RM-034',0.24), ('FG-026','RM-037',0.24),
  -- Half Moon
  ('FG-027','RM-002',0.6), ('FG-027','RM-003',0.528), ('FG-027','RM-008',0.264), ('FG-027','RM-009',0.316), ('FG-027','RM-012',20), ('FG-027','RM-014',0.006), ('FG-027','RM-015',0.016), ('FG-027','RM-016',0.006),
  -- Ham & Egg
  ('FG-028','RM-001',0.66), ('FG-028','RM-003',0.099), ('FG-028','RM-006',0.17), ('FG-028','RM-009',0.356), ('FG-028','RM-012',15), ('FG-028','RM-013',0.014), ('FG-028','RM-014',0.002), ('FG-028','RM-019',0.12), ('FG-028','RM-031',24),
  -- Baked Choco Lanay
  ('FG-029','RM-001',1.2), ('FG-029','RM-003',0.264), ('FG-029','RM-006',0.056), ('FG-029','RM-009',0.592), ('FG-029','RM-012',4), ('FG-029','RM-013',0.018), ('FG-029','RM-014',0.012), ('FG-029','RM-022',0.24), ('FG-029','RM-025',0.084), ('FG-029','RM-026',0.48),
  -- Macaroons
  ('FG-030','RM-001',0.12), ('FG-030','RM-003',0.198), ('FG-030','RM-006',0.226), ('FG-030','RM-012',4), ('FG-030','RM-015',0.004), ('FG-030','RM-017',0.51), ('FG-030','RM-020',0.794),
  -- Ham & Hotdog Bun
  ('FG-031','RM-001',0.66), ('FG-031','RM-003',0.099), ('FG-031','RM-006',0.17), ('FG-031','RM-009',0.356), ('FG-031','RM-012',3), ('FG-031','RM-013',0.014), ('FG-031','RM-014',0.002), ('FG-031','RM-019',0.12), ('FG-031','RM-030',24), ('FG-031','RM-031',24), ('FG-031','RM-034',0.12),
  -- Star Bread
  ('FG-032','RM-001',2.4), ('FG-032','RM-003',0.743), ('FG-032','RM-006',0.283), ('FG-032','RM-009',0.074), ('FG-032','RM-010',0.28), ('FG-032','RM-012',5), ('FG-032','RM-013',0.015), ('FG-032','RM-014',0.03),
  -- Ham & Cheese
  ('FG-033','RM-001',0.66), ('FG-033','RM-003',0.099), ('FG-033','RM-006',0.17), ('FG-033','RM-009',0.356), ('FG-033','RM-012',3), ('FG-033','RM-013',0.014), ('FG-033','RM-014',0.002), ('FG-033','RM-019',0.36), ('FG-033','RM-031',24),
  -- Buko Roll
  ('FG-034','RM-001',1.32), ('FG-034','RM-003',0.198), ('FG-034','RM-006',0.339), ('FG-034','RM-009',0.711), ('FG-034','RM-012',6), ('FG-034','RM-013',0.027), ('FG-034','RM-014',0.005), ('FG-034','RM-020',0.306), ('FG-034','RM-029',0.72),
  -- Braided Hotdog
  ('FG-035','RM-001',0.66), ('FG-035','RM-003',0.099), ('FG-035','RM-006',0.17), ('FG-035','RM-009',0.356), ('FG-035','RM-012',3), ('FG-035','RM-013',0.014), ('FG-035','RM-014',0.002), ('FG-035','RM-019',0.24), ('FG-035','RM-030',24), ('FG-035','RM-034',0.12),
  -- Choco Crinkles
  ('FG-036','RM-001',0.48), ('FG-036','RM-003',0.396), ('FG-036','RM-004',0.213), ('FG-036','RM-005',0.339), ('FG-036','RM-006',0.24), ('FG-036','RM-012',8), ('FG-036','RM-014',0.003), ('FG-036','RM-015',0.024), ('FG-036','RM-025',0.084), ('FG-036','RM-026',0.8);

DROP PROCEDURE IF EXISTS load_client_products;
DELIMITER $$
CREATE PROCEDURE load_client_products()
BEGIN
  DECLARE v_wrong TEXT;
  DECLARE v_text VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT GROUP_CONCAT(x.problem SEPARATOR '; ') INTO v_wrong FROM (
    SELECT CONCAT(i.item_code, ' ', i.item_name, ' is there already') AS problem FROM items i
     WHERE EXISTS (SELECT 1 FROM in_products p WHERE p.code = i.item_code OR p.name = i.item_name)
    UNION ALL SELECT CONCAT(i.item_code, ' ', i.item_name, ' is there already') FROM items i
     WHERE EXISTS (SELECT 1 FROM in_materials m WHERE m.code = i.item_code OR m.name = i.item_name)) x;
  IF v_wrong IS NOT NULL THEN
    SET v_text = LEFT(CONCAT('Nothing was added: ', v_wrong), 480);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_text;
  END IF;
  IF (SELECT COUNT(*) FROM items WHERE (item_code = 'RM-001' AND item_name = 'All-purpose flour') OR (item_code = 'RM-019' AND item_name = 'Cheese')
                                    OR (item_code = 'FG-004' AND item_name = 'Pan de coco')) <> 3 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Nothing was added: this needs the sample ingredients RM-001 to RM-019 and Pan de coco (FG-004).';
  END IF;

  INSERT INTO items (item_code, item_name, item_type, unit_id, reorder_level)
  SELECT m.code, m.name, 'RAW', u.unit_id, m.reorder_level FROM in_materials m JOIN units u ON u.unit_code = m.unit ORDER BY m.code;
  INSERT INTO items (item_code, item_name, item_type, unit_id, reorder_level, shelf_life_days, unit_price, image_file)
  SELECT p.code, p.name, 'FINISHED', u.unit_id, p.reorder_level, p.shelf_life_days, p.unit_price, p.photo FROM in_products p JOIN units u ON u.unit_code = 'pc' ORDER BY p.code;
  INSERT INTO boms (product_id, version_no, yield_qty)
  SELECT i.item_id, 1, p.pieces_per_batch FROM in_products p JOIN items i ON i.item_code = p.code ORDER BY p.code;
  INSERT INTO bom_items (bom_id, material_id, qty_per_batch)
  SELECT b.bom_id, m.item_id, r.quantity FROM in_recipes r JOIN items i ON i.item_code = r.product JOIN boms b ON b.product_id = i.item_id JOIN items m ON m.item_code = r.material;
  IF ROW_COUNT() <> (SELECT COUNT(*) FROM in_recipes) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Nothing was added: an ingredient of a recipe is missing.';
  END IF;

  UPDATE items SET unit_price = 5 WHERE item_code = 'FG-004';
  UPDATE items SET is_active = 0
   WHERE (item_code, item_name) IN (('FG-001','Pandesal'), ('FG-002','Ensaymada'), ('FG-003','Spanish bread'), ('FG-005','Monay'), ('FG-006','Mamon'));
  -- Only if nobody typed another name in Settings
  UPDATE company_info SET shop_name = 'CJTEN''S Bakeshop' WHERE company_id = 1 AND shop_name = 'Bakeshop';
  COMMIT;
END$$
DELIMITER ;
CALL load_client_products();
DROP PROCEDURE load_client_products;
DROP TEMPORARY TABLE in_materials, in_products, in_recipes;

