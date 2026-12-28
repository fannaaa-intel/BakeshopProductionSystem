-- ============================================================
-- The shop's own data. Use this INSTEAD of the sample data (2_seed.sql in the dated folder).
-- 1. Copy this file, for example to client_data.sql.
-- 2. Replace every line between "FILL IN" and "END" with the shop's own.
--    The lines there only show the form. They are not real data.
-- 3. Import order: 1_schema (in the newest dated folder), client_data, 04_app_user.
-- 4. Add the first administrator with set_password.ps1. The others can be added in the app.
-- 5. Set the prices in the app: Products, Edit. Without a price, a product cannot be ordered.
-- ============================================================
SET NAMES utf8mb4;
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

INSERT INTO roles (role_id, role_name) VALUES (1,'Administrator'), (2,'Production Staff'), (3,'Viewer');
-- Cannot sign in: '-' is not a password. It only stands for "loaded at the start" in the stock movements.
INSERT INTO users (user_id, role_id, username, password_hash, full_name, is_active) VALUES (1, 1, 'setup', '-', 'Opening stock', 0);
-- decimal_places: 0 = whole numbers only
INSERT INTO units (unit_code, unit_name, decimal_places) VALUES ('pc','Piece',0), ('kg','Kilogram',3), ('L','Liter',3);

-- ---------- FILL IN: raw materials ----------
-- code, name, unit, reorder level (the app warns at or below this)
CREATE TEMPORARY TABLE in_materials (code VARCHAR(20) PRIMARY KEY, name VARCHAR(100) NOT NULL, unit VARCHAR(10) NOT NULL, reorder_level DECIMAL(14,4) NOT NULL);
INSERT INTO in_materials VALUES
  ('RM-001', 'First material',  'kg', 10),
  ('RM-002', 'Second material', 'pc', 30);
-- ---------- END ----------

-- ---------- FILL IN: finished products ----------
-- code, name, reorder level, days until it expires, photo file in the Images folder (or NULL), pieces from one batch
CREATE TEMPORARY TABLE in_products (code VARCHAR(20) PRIMARY KEY, name VARCHAR(100) NOT NULL, reorder_level DECIMAL(14,4) NOT NULL,
  shelf_life_days SMALLINT UNSIGNED NOT NULL, photo VARCHAR(100) NULL, pieces_per_batch DECIMAL(14,4) NOT NULL);
INSERT INTO in_products VALUES
  ('FG-001', 'First product', 20, 3, NULL, 48);
-- ---------- END ----------

-- ---------- FILL IN: recipes, for one batch ----------
-- product code, material code, quantity in the unit of the material
CREATE TEMPORARY TABLE in_recipes (product VARCHAR(20) NOT NULL, material VARCHAR(20) NOT NULL, quantity DECIMAL(14,4) NOT NULL, PRIMARY KEY (product, material));
INSERT INTO in_recipes VALUES
  ('FG-001', 'RM-001', 1.250),
  ('FG-001', 'RM-002', 6);
-- ---------- END ----------

-- ---------- FILL IN: stock counted on the first day ----------
-- One line for each lot: line number, item code, quantity, expiry date (NULL = does not expire)
CREATE TEMPORARY TABLE in_stock (line INT PRIMARY KEY, code VARCHAR(20) NOT NULL, quantity DECIMAL(14,4) NOT NULL, expiry_date DATE NULL);
INSERT INTO in_stock VALUES
  (1, 'RM-001', 25.000, NULL),
  (2, 'RM-002', 60,     CURDATE() + INTERVAL 14 DAY);
-- ---------- END ----------

-- Nothing to change below. It stops with a message if a code or unit is wrong.
DELIMITER $$
CREATE PROCEDURE load_client_data()
BEGIN
  DECLARE v_wrong TEXT;
  DECLARE v_text VARCHAR(480);
  DECLARE v_line, v_item INT;
  DECLARE v_quantity DECIMAL(14,4);
  DECLARE v_expiry DATE;

  SELECT GROUP_CONCAT(x.problem SEPARATOR '; ') INTO v_wrong FROM (
    SELECT CONCAT('unit ', m.unit, ' of ', m.code) AS problem FROM in_materials m LEFT JOIN units u ON u.unit_code = m.unit WHERE u.unit_id IS NULL
    UNION ALL SELECT CONCAT('product ', r.product, ' in the recipes') FROM in_recipes r WHERE r.product NOT IN (SELECT code FROM in_products)
    UNION ALL SELECT CONCAT('material ', r.material, ' in the recipes') FROM in_recipes r WHERE r.material NOT IN (SELECT code FROM in_materials)
    UNION ALL SELECT CONCAT('no recipe for ', p.code) FROM in_products p WHERE p.code NOT IN (SELECT product FROM in_recipes)) x;
  IF v_wrong IS NOT NULL THEN
    SET v_text = LEFT(CONCAT('Check these: ', v_wrong), 480);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_text;
  END IF;

  INSERT INTO items (item_code, item_name, item_type, unit_id, reorder_level)
  SELECT m.code, m.name, 'RAW', u.unit_id, m.reorder_level FROM in_materials m JOIN units u ON u.unit_code = m.unit ORDER BY m.code;
  INSERT INTO items (item_code, item_name, item_type, unit_id, reorder_level, shelf_life_days, image_file)
  SELECT p.code, p.name, 'FINISHED', u.unit_id, p.reorder_level, p.shelf_life_days, p.photo FROM in_products p JOIN units u ON u.unit_code = 'pc' ORDER BY p.code;
  INSERT INTO boms (product_id, version_no, yield_qty)
  SELECT i.item_id, 1, p.pieces_per_batch FROM in_products p JOIN items i ON i.item_code = p.code ORDER BY p.code;
  INSERT INTO bom_items (bom_id, material_id, qty_per_batch)
  SELECT b.bom_id, m.item_id, r.quantity FROM in_recipes r JOIN items i ON i.item_code = r.product JOIN boms b ON b.product_id = i.item_id JOIN items m ON m.item_code = r.material;

  SELECT MIN(line) INTO v_line FROM in_stock;
  WHILE v_line IS NOT NULL DO
    SELECT MAX(i.item_id), MAX(s.quantity), MAX(s.expiry_date) INTO v_item, v_quantity, v_expiry
      FROM in_stock s LEFT JOIN items i ON i.item_code = s.code WHERE s.line = v_line;
    IF v_item IS NULL THEN
      SET v_text = CONCAT('Stock line ', v_line, ' has a code that is not in the lists above.');
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_text;
    END IF;
    CALL sp_receive_stock(v_item, 'OPENING', v_quantity, v_expiry, 'Opening stock', 1, @lot);
    SELECT MIN(line) INTO v_line FROM in_stock WHERE line > v_line;
  END WHILE;
END$$
DELIMITER ;
CALL load_client_data();
DROP PROCEDURE load_client_data;

-- Check: these must match the shop's lists
SELECT item_type, COUNT(*) AS items FROM items GROUP BY item_type;
SELECT item_code, item_name, qty_on_hand, unit_code FROM v_item_stock ORDER BY item_code;
