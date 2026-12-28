-- 1_schema.sql, version of 2026-12-28. Made by make_release.ps1 from: 01_schema, 02_routines, 06_client_revision, 08_stock_management

-- ============================================================
-- Bakeshop Production Management System: tables
-- Run order: 01_schema, 02_routines, 03_seed, 04_app_user
-- Target: MariaDB 10.4+ (the "MySQL" inside XAMPP)
-- Safe to import once. It never drops anything.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
-- Refuse bad values instead of silently changing them (XAMPP has this off)
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';

CREATE DATABASE IF NOT EXISTS bakeshop_db
  CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;
USE bakeshop_db;

-- ---------- Shared with other modules -----------------------

CREATE TABLE roles (
  role_id     TINYINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  role_name   VARCHAR(40) NOT NULL,
  UNIQUE KEY uq_roles_name (role_name)
) ENGINE=InnoDB;

CREATE TABLE users (
  user_id        INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  role_id        TINYINT UNSIGNED NOT NULL,
  username       VARCHAR(40)  NOT NULL,
  password_hash  CHAR(60)     NOT NULL COMMENT 'BCrypt hash, never plain text',
  full_name      VARCHAR(100) NOT NULL,
  is_active      TINYINT(1)   NOT NULL DEFAULT 1,
  created_at     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY uq_users_username (username),
  CONSTRAINT fk_users_role FOREIGN KEY (role_id) REFERENCES roles (role_id)
) ENGINE=InnoDB;

-- One row per sign-in try. The app locks a username after 5 failures in a
-- row. The username is kept as typed, so it may not exist in users.
CREATE TABLE login_attempts (
  attempt_id      BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  username        VARCHAR(40) NOT NULL,
  was_successful  TINYINT(1)  NOT NULL,
  attempted_at    DATETIME    NOT NULL DEFAULT CURRENT_TIMESTAMP,
  KEY ix_attempts_user_time (username, attempted_at)
) ENGINE=InnoDB;

CREATE TABLE units (
  unit_id         TINYINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  unit_code       VARCHAR(10) NOT NULL,
  unit_name       VARCHAR(40) NOT NULL,
  decimal_places  TINYINT UNSIGNED NOT NULL DEFAULT 0 COMMENT '0 = whole numbers only',
  UNIQUE KEY uq_units_code (unit_code),
  CONSTRAINT ck_units_decimals CHECK (decimal_places <= 4)
) ENGINE=InnoDB;

CREATE TABLE items (
  item_id          INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  item_code        VARCHAR(20)  NOT NULL,
  item_name        VARCHAR(100) NOT NULL,
  item_type        ENUM('RAW','FINISHED') NOT NULL,
  unit_id          TINYINT UNSIGNED NOT NULL,
  reorder_level    DECIMAL(14,4) NOT NULL DEFAULT 0,
  shelf_life_days  SMALLINT UNSIGNED NULL COMMENT 'Days from baking to expiry. Required for finished products',
  image_file       VARCHAR(100) NULL COMMENT 'File name in the app Images folder',
  is_active        TINYINT(1) NOT NULL DEFAULT 1,
  UNIQUE KEY uq_items_code (item_code),
  KEY ix_items_type (item_type, is_active),
  CONSTRAINT fk_items_unit FOREIGN KEY (unit_id) REFERENCES units (unit_id),
  CONSTRAINT ck_items_reorder CHECK (reorder_level >= 0),
  CONSTRAINT ck_items_shelf_life CHECK (item_type = 'RAW' OR shelf_life_days IS NOT NULL)
) ENGINE=InnoDB;

-- One row is one delivery or one bake of an item, with its own expiry date.
-- An item's stock is the sum of its lots. qty_on_hand is maintained ONLY by
-- the trigger on stock_movements. Kept so a row can be locked during production.
CREATE TABLE stock_lots (
  lot_id         INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  item_id        INT UNSIGNED NOT NULL,
  received_date  DATE NOT NULL,
  expiry_date    DATE NULL COMMENT 'NULL = does not expire. Still usable on the date itself',
  qty_on_hand    DECIMAL(14,4) NOT NULL DEFAULT 0,
  KEY ix_lots_item_expiry (item_id, expiry_date),
  CONSTRAINT fk_lots_item FOREIGN KEY (item_id) REFERENCES items (item_id),
  CONSTRAINT ck_lots_not_negative CHECK (qty_on_hand >= 0),
  CONSTRAINT ck_lots_dates CHECK (expiry_date IS NULL OR expiry_date >= received_date)
) ENGINE=InnoDB;

CREATE TABLE movement_types (
  movement_type_id  TINYINT UNSIGNED PRIMARY KEY,
  type_code         VARCHAR(20) NOT NULL,
  type_name         VARCHAR(50) NOT NULL,
  direction         TINYINT     NOT NULL COMMENT '+1 stock in, -1 stock out',
  is_production     TINYINT(1)  NOT NULL DEFAULT 0,
  UNIQUE KEY uq_movement_types_code (type_code),
  CONSTRAINT ck_movement_direction CHECK (direction IN (-1, 1))
) ENGINE=InnoDB;

-- ---------- Owned by the Production module ------------------

CREATE TABLE boms (
  bom_id      INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  product_id  INT UNSIGNED NOT NULL,
  version_no  SMALLINT UNSIGNED NOT NULL DEFAULT 1,
  yield_qty   DECIMAL(14,4) NOT NULL COMMENT 'Finished pieces made by ONE batch',
  is_active   TINYINT(1) NOT NULL DEFAULT 1,
  created_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  -- NULL when inactive, so the unique key allows only one active BOM per product
  active_product_id INT UNSIGNED AS (IF(is_active = 1, product_id, NULL)) PERSISTENT,
  UNIQUE KEY uq_boms_version (product_id, version_no),
  UNIQUE KEY uq_boms_one_active (active_product_id),
  CONSTRAINT fk_boms_product FOREIGN KEY (product_id) REFERENCES items (item_id),
  CONSTRAINT ck_boms_yield CHECK (yield_qty > 0)
) ENGINE=InnoDB;

CREATE TABLE bom_items (
  bom_id        INT UNSIGNED NOT NULL,
  material_id   INT UNSIGNED NOT NULL,
  qty_per_batch DECIMAL(14,4) NOT NULL COMMENT 'Material used by ONE batch',
  PRIMARY KEY (bom_id, material_id),
  KEY ix_bom_items_material (material_id),
  CONSTRAINT fk_bom_items_bom      FOREIGN KEY (bom_id)      REFERENCES boms (bom_id),
  CONSTRAINT fk_bom_items_material FOREIGN KEY (material_id) REFERENCES items (item_id),
  CONSTRAINT ck_bom_items_qty CHECK (qty_per_batch > 0)
) ENGINE=InnoDB;

CREATE TABLE production_statuses (
  status_id    TINYINT UNSIGNED PRIMARY KEY,
  status_code  VARCHAR(20) NOT NULL,
  status_name  VARCHAR(40) NOT NULL,
  UNIQUE KEY uq_statuses_code (status_code)
) ENGINE=InnoDB;

-- The product is not stored here: it is known through bom_id.
CREATE TABLE production_orders (
  production_id   INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  bom_id          INT UNSIGNED NOT NULL,
  planned_qty     DECIMAL(14,4) NOT NULL,
  scheduled_date  DATE NOT NULL,
  status_id       TINYINT UNSIGNED NOT NULL,
  remarks         VARCHAR(255) NULL,
  KEY ix_orders_status_date (status_id, scheduled_date),
  CONSTRAINT fk_orders_bom    FOREIGN KEY (bom_id)    REFERENCES boms (bom_id),
  CONSTRAINT fk_orders_status FOREIGN KEY (status_id) REFERENCES production_statuses (status_id),
  CONSTRAINT ck_orders_qty CHECK (planned_qty > 0)
) ENGINE=InnoDB;

-- Who changed the status, and when. Created / started / completed dates
-- are read from here instead of being repeated on the order.
CREATE TABLE production_status_history (
  history_id     INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  production_id  INT UNSIGNED NOT NULL,
  status_id      TINYINT UNSIGNED NOT NULL,
  changed_by     INT UNSIGNED NOT NULL,
  changed_at     DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  note           VARCHAR(255) NULL,
  UNIQUE KEY uq_history_once (production_id, status_id),
  CONSTRAINT fk_history_order  FOREIGN KEY (production_id) REFERENCES production_orders (production_id),
  CONSTRAINT fk_history_status FOREIGN KEY (status_id)     REFERENCES production_statuses (status_id),
  CONSTRAINT fk_history_user   FOREIGN KEY (changed_by)    REFERENCES users (user_id)
) ENGINE=InnoDB;

-- One row each time finished pieces are counted.
CREATE TABLE production_outputs (
  output_id      INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  production_id  INT UNSIGNED NOT NULL,
  good_qty       DECIMAL(14,4) NOT NULL DEFAULT 0,
  rejected_qty   DECIMAL(14,4) NOT NULL DEFAULT 0,
  recorded_by    INT UNSIGNED NOT NULL,
  recorded_at    DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  KEY ix_outputs_order (production_id),
  CONSTRAINT fk_outputs_order FOREIGN KEY (production_id) REFERENCES production_orders (production_id),
  CONSTRAINT fk_outputs_user  FOREIGN KEY (recorded_by)   REFERENCES users (user_id),
  CONSTRAINT ck_outputs_qty CHECK (good_qty >= 0 AND rejected_qty >= 0 AND good_qty + rejected_qty > 0)
) ENGINE=InnoDB;

-- Shared ledger: every stock change by any module is one row here.
-- The item is not stored here: it is known through lot_id.
CREATE TABLE stock_movements (
  movement_id       BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  lot_id            INT UNSIGNED NOT NULL,
  movement_type_id  TINYINT UNSIGNED NOT NULL,
  quantity          DECIMAL(14,4) NOT NULL COMMENT 'Always positive; the type gives the direction',
  production_id     INT UNSIGNED NULL,
  moved_by          INT UNSIGNED NOT NULL,
  moved_at          DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  remarks           VARCHAR(255) NULL,
  -- One production touches a lot once. What stops a production from completing
  -- twice is uq_history_once on production_status_history.
  UNIQUE KEY uq_movement_once (production_id, lot_id, movement_type_id),
  KEY ix_movements_lot_date (lot_id, moved_at),
  KEY ix_movements_date (moved_at),
  CONSTRAINT fk_movements_lot   FOREIGN KEY (lot_id)           REFERENCES stock_lots (lot_id),
  CONSTRAINT fk_movements_type  FOREIGN KEY (movement_type_id) REFERENCES movement_types (movement_type_id),
  CONSTRAINT fk_movements_order FOREIGN KEY (production_id)    REFERENCES production_orders (production_id),
  CONSTRAINT fk_movements_user  FOREIGN KEY (moved_by)         REFERENCES users (user_id),
  CONSTRAINT ck_movements_qty CHECK (quantity > 0)
) ENGINE=InnoDB;

-- ---------- Fixed values the code depends on ----------------

INSERT INTO production_statuses (status_id, status_code, status_name) VALUES
  (1, 'PLANNED',     'Planned'),
  (2, 'IN_PROGRESS', 'In progress'),
  (3, 'COMPLETED',   'Completed'),
  (4, 'CANCELLED',   'Cancelled');

INSERT INTO movement_types (movement_type_id, type_code, type_name, direction, is_production) VALUES
  (1, 'OPENING',            'Opening balance',        1, 0),
  (2, 'PRODUCTION_ISSUE',   'Used in production',    -1, 1),
  (3, 'PRODUCTION_RECEIPT', 'Finished goods in',      1, 1),
  (4, 'PURCHASE_IN',        'Purchase received',      1, 0),
  (5, 'ADJUST_IN',          'Adjustment in',          1, 0),
  (6, 'ADJUST_OUT',         'Adjustment out',        -1, 0),
  (7, 'SALE_OUT',           'Sold',                  -1, 0),
  (8, 'SPOILAGE_OUT',       'Spoiled or expired',    -1, 0);

-- ============================================================
-- Bakeshop Production Management System: triggers, views, stored procedures
-- Business errors use SQLSTATE 45000, so the app can show the
-- message to the user as it is.
-- ============================================================
-- Refuse bad values instead of silently changing them. Triggers and
-- procedures remember this setting, whatever the app's connection uses.
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;
DELIMITER $$

-- ---------- The one formula for material needed --------------
-- pieces x batch quantity / batch yield, rounded UP to what the unit
-- allows: 8.3 eggs becomes 9 eggs, 0.8333 kg becomes 0.834 kg.
CREATE FUNCTION fn_material_needed(
  p_qty_per_batch DECIMAL(14,4), p_yield_qty DECIMAL(14,4), p_pieces DECIMAL(14,4), p_decimals TINYINT UNSIGNED)
RETURNS DECIMAL(14,4) DETERMINISTIC NO SQL
BEGIN
  DECLARE v_step DECIMAL(6,0) DEFAULT CAST(ELT(p_decimals + 1, '1', '10', '100', '1000', '10000') AS DECIMAL(6,0));
  RETURN CEILING(ROUND(p_qty_per_batch * p_pieces / p_yield_qty, 8) * v_step) / v_step;
END$$

-- ---------- Triggers ----------------------------------------

CREATE TRIGGER trg_items_before_update BEFORE UPDATE ON items FOR EACH ROW
BEGIN
  IF NEW.item_type <> OLD.item_type THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'An item cannot change between raw material and finished product.';
  END IF;
END$$

CREATE TRIGGER trg_boms_before_insert BEFORE INSERT ON boms FOR EACH ROW
BEGIN
  IF (SELECT item_type FROM items WHERE item_id = NEW.product_id) <> 'FINISHED' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A BOM can only be made for a finished product.';
  END IF;
END$$

CREATE TRIGGER trg_boms_before_update BEFORE UPDATE ON boms FOR EACH ROW
BEGIN
  IF NEW.product_id <> OLD.product_id THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A BOM cannot be moved to another product. Create a new BOM.';
  END IF;
END$$

CREATE TRIGGER trg_bom_items_before_insert BEFORE INSERT ON bom_items FOR EACH ROW
BEGIN
  IF (SELECT item_type FROM items WHERE item_id = NEW.material_id) <> 'RAW' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A BOM can only list raw materials.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_orders WHERE bom_id = NEW.bom_id) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This BOM is already used in production. Create a new version.';
  END IF;
END$$

CREATE TRIGGER trg_bom_items_before_update BEFORE UPDATE ON bom_items FOR EACH ROW
BEGIN
  IF (SELECT item_type FROM items WHERE item_id = NEW.material_id) <> 'RAW' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A BOM can only list raw materials.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_orders WHERE bom_id IN (OLD.bom_id, NEW.bom_id)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This BOM is already used in production. Create a new version.';
  END IF;
END$$

CREATE TRIGGER trg_bom_items_before_delete BEFORE DELETE ON bom_items FOR EACH ROW
BEGIN
  IF EXISTS (SELECT 1 FROM production_orders WHERE bom_id = OLD.bom_id) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This BOM is already used in production. Create a new version.';
  END IF;
END$$

CREATE TRIGGER trg_lots_before_update BEFORE UPDATE ON stock_lots FOR EACH ROW
BEGIN
  IF NEW.item_id <> OLD.item_id THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A lot cannot be moved to another item.';
  END IF;
END$$

CREATE TRIGGER trg_movements_before_insert BEFORE INSERT ON stock_movements FOR EACH ROW
BEGIN
  IF (SELECT is_production FROM movement_types WHERE movement_type_id = NEW.movement_type_id)
     <> (NEW.production_id IS NOT NULL) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Production movements need a production number; other movements must not have one.';
  END IF;
  IF NEW.quantity <> ROUND(NEW.quantity, (SELECT u.decimal_places FROM stock_lots l
                                            JOIN items i ON i.item_id = l.item_id
                                            JOIN units u ON u.unit_id = i.unit_id
                                           WHERE l.lot_id = NEW.lot_id)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The quantity has more decimals than its unit allows.';
  END IF;
END$$

-- The only place that changes stock_lots.qty_on_hand.
CREATE TRIGGER trg_movements_after_insert AFTER INSERT ON stock_movements FOR EACH ROW
BEGIN
  UPDATE stock_lots
     SET qty_on_hand = qty_on_hand + NEW.quantity *
         (SELECT direction FROM movement_types WHERE movement_type_id = NEW.movement_type_id)
   WHERE lot_id = NEW.lot_id;
END$$

CREATE TRIGGER trg_movements_before_update BEFORE UPDATE ON stock_movements FOR EACH ROW
BEGIN
  SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stock movements cannot be edited. Add an adjustment instead.';
END$$

CREATE TRIGGER trg_movements_before_delete BEFORE DELETE ON stock_movements FOR EACH ROW
BEGIN
  SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Stock movements cannot be deleted. Add an adjustment instead.';
END$$

-- ---------- Views (what the screens read) -------------------

CREATE VIEW v_production_orders AS
SELECT o.production_id,
       CONCAT('PRD-', LPAD(o.production_id, 6, '0')) AS production_no,
       o.bom_id, b.version_no AS bom_version, b.yield_qty,
       o.planned_qty / b.yield_qty AS planned_batches,
       i.item_id AS product_id, i.item_code AS product_code, i.item_name AS product_name,
       u.unit_code, u.decimal_places,
       o.planned_qty,
       COALESCE(x.good_qty, 0)     AS good_qty,
       COALESCE(x.rejected_qty, 0) AS rejected_qty,
       s.status_code, s.status_name,
       o.scheduled_date,
       h1.changed_at AS created_at,   u1.full_name AS created_by,
       h2.changed_at AS started_at,   u2.full_name AS started_by,
       h3.changed_at AS completed_at, u3.full_name AS completed_by,
       h4.changed_at AS cancelled_at, u4.full_name AS cancelled_by, h4.note AS cancel_reason,
       o.remarks
  FROM production_orders o
  JOIN production_statuses s ON s.status_id = o.status_id
  JOIN boms  b ON b.bom_id = o.bom_id
  JOIN items i ON i.item_id = b.product_id
  JOIN units u ON u.unit_id = i.unit_id
  LEFT JOIN (SELECT production_id, SUM(good_qty) good_qty, SUM(rejected_qty) rejected_qty
               FROM production_outputs GROUP BY production_id) x ON x.production_id = o.production_id
  LEFT JOIN production_status_history h1 ON h1.production_id = o.production_id AND h1.status_id = 1
  LEFT JOIN users u1 ON u1.user_id = h1.changed_by
  LEFT JOIN production_status_history h2 ON h2.production_id = o.production_id AND h2.status_id = 2
  LEFT JOIN users u2 ON u2.user_id = h2.changed_by
  LEFT JOIN production_status_history h3 ON h3.production_id = o.production_id AND h3.status_id = 3
  LEFT JOIN users u3 ON u3.user_id = h3.changed_by
  LEFT JOIN production_status_history h4 ON h4.production_id = o.production_id AND h4.status_id = 4
  LEFT JOIN users u4 ON u4.user_id = h4.changed_by$$

-- on hand (all lots) = expired + usable
-- available = usable minus materials set aside for productions in progress, never below zero
CREATE VIEW v_item_stock AS
SELECT i.item_id, i.item_code, i.item_name, i.item_type, u.unit_code, u.decimal_places,
       COALESCE(st.qty_on_hand, 0)  AS qty_on_hand,
       COALESCE(st.qty_expired, 0)  AS qty_expired,
       COALESCE(c.qty_committed, 0) AS qty_committed,
       GREATEST(COALESCE(st.qty_usable, 0) - COALESCE(c.qty_committed, 0), 0) AS qty_available,
       i.reorder_level,
       (COALESCE(st.qty_usable, 0) - COALESCE(c.qty_committed, 0) <= i.reorder_level) AS is_low,
       i.shelf_life_days, i.image_file, i.is_active
  FROM items i
  JOIN units u ON u.unit_id = i.unit_id
  LEFT JOIN (SELECT item_id, SUM(qty_on_hand) AS qty_on_hand,
                    SUM(IF(expiry_date < CURDATE(), qty_on_hand, 0)) AS qty_expired,
                    SUM(IF(expiry_date < CURDATE(), 0, qty_on_hand)) AS qty_usable
               FROM stock_lots GROUP BY item_id) st ON st.item_id = i.item_id
  LEFT JOIN (SELECT bi.material_id,
                    SUM(fn_material_needed(bi.qty_per_batch, b.yield_qty,
                        GREATEST(o.planned_qty, COALESCE(p.made, 0)), mu.decimal_places)) AS qty_committed
               FROM production_orders o
               JOIN boms b ON b.bom_id = o.bom_id
               JOIN bom_items bi ON bi.bom_id = o.bom_id
               JOIN items mi ON mi.item_id = bi.material_id
               JOIN units mu ON mu.unit_id = mi.unit_id
               LEFT JOIN (SELECT production_id, SUM(good_qty + rejected_qty) made
                            FROM production_outputs GROUP BY production_id) p
                      ON p.production_id = o.production_id
              WHERE o.status_id = 2
              GROUP BY bi.material_id) c ON c.material_id = i.item_id$$

-- Lots with something left. Expiring soon = within 7 days for materials, 1 day for finished products.
CREATE VIEW v_stock_lots AS
SELECT x.lot_id, x.lot_no, x.item_id, x.item_code, x.item_name, x.item_type, x.unit_code, x.decimal_places,
       x.qty_on_hand, x.received_date, x.expiry_date, x.days_left, x.state_code,
       CASE x.state_code WHEN 'EXPIRED' THEN 'Expired' WHEN 'EXPIRING_SOON' THEN 'Expiring soon' ELSE 'OK' END AS state_name
  FROM (SELECT l.lot_id, CONCAT('LOT-', LPAD(l.lot_id, 6, '0')) AS lot_no,
               i.item_id, i.item_code, i.item_name, i.item_type, u.unit_code, u.decimal_places,
               l.qty_on_hand, l.received_date, l.expiry_date,
               DATEDIFF(l.expiry_date, CURDATE()) AS days_left,
               CASE WHEN l.expiry_date IS NULL THEN 'OK'
                    WHEN l.expiry_date < CURDATE() THEN 'EXPIRED'
                    WHEN DATEDIFF(l.expiry_date, CURDATE()) <= IF(i.item_type = 'RAW', 7, 1) THEN 'EXPIRING_SOON'
                    ELSE 'OK' END AS state_code
          FROM stock_lots l
          JOIN items i ON i.item_id = l.item_id
          JOIN units u ON u.unit_id = i.unit_id
         WHERE l.qty_on_hand > 0) x$$

CREATE VIEW v_bom_details AS
SELECT b.bom_id, b.version_no, b.is_active, b.yield_qty,
       p.item_id AS product_id, p.item_code AS product_code, p.item_name AS product_name, p.image_file,
       m.item_id AS material_id, m.item_code AS material_code, m.item_name AS material_name,
       bi.qty_per_batch, m.unit_code, m.decimal_places, m.qty_on_hand, m.qty_expired, m.qty_available,
       FLOOR(m.qty_available * b.yield_qty / bi.qty_per_batch) AS can_make
  FROM boms b
  JOIN items p ON p.item_id = b.product_id
  JOIN bom_items bi ON bi.bom_id = b.bom_id
  JOIN v_item_stock m ON m.item_id = bi.material_id$$

CREATE VIEW v_stock_movements AS
SELECT mv.movement_id, mv.moved_at,
       i.item_id, i.item_code, i.item_name, i.item_type, u.unit_code, u.decimal_places,
       l.lot_id, CONCAT('LOT-', LPAD(l.lot_id, 6, '0')) AS lot_no, l.expiry_date,
       t.type_code, t.type_name,
       mv.quantity * t.direction AS signed_qty,
       mv.production_id,
       IF(mv.production_id IS NULL, NULL, CONCAT('PRD-', LPAD(mv.production_id, 6, '0'))) AS production_no,
       us.full_name AS moved_by, mv.remarks
  FROM stock_movements mv
  JOIN stock_lots l ON l.lot_id = mv.lot_id
  JOIN items i ON i.item_id = l.item_id
  JOIN units u ON u.unit_id = i.unit_id
  JOIN movement_types t ON t.movement_type_id = mv.movement_type_id
  JOIN users us ON us.user_id = mv.moved_by$$

-- Must always return zero rows. If not, someone edited stock_lots by hand.
CREATE VIEW v_stock_mismatch AS
SELECT l.lot_id, i.item_id, i.item_code, l.qty_on_hand,
       COALESCE(SUM(mv.quantity * t.direction), 0) AS qty_from_movements
  FROM stock_lots l
  JOIN items i ON i.item_id = l.item_id
  LEFT JOIN stock_movements mv ON mv.lot_id = l.lot_id
  LEFT JOIN movement_types t ON t.movement_type_id = mv.movement_type_id
 GROUP BY l.lot_id, i.item_id, i.item_code, l.qty_on_hand
HAVING l.qty_on_hand <> qty_from_movements$$

-- ---------- Stored procedures (every production and stock write)
-- Each one runs its own transaction. Do not call them from inside
-- another transaction.

CREATE PROCEDURE sp_create_production(
  IN p_product_id INT UNSIGNED, IN p_planned_qty DECIMAL(14,4), IN p_scheduled_date DATE,
  IN p_remarks VARCHAR(255), IN p_user_id INT UNSIGNED, OUT p_production_id INT UNSIGNED)
BEGIN
  DECLARE v_bom_id INT UNSIGNED;
  DECLARE v_decimals TINYINT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(b.bom_id), MAX(u.decimal_places) INTO v_bom_id, v_decimals
    FROM boms b JOIN items i ON i.item_id = b.product_id JOIN units u ON u.unit_id = i.unit_id
   WHERE b.product_id = p_product_id AND b.is_active = 1 AND i.is_active = 1
     AND EXISTS (SELECT 1 FROM bom_items bi WHERE bi.bom_id = b.bom_id);

  IF v_bom_id IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product has no active BOM with materials.';
  END IF;
  IF p_planned_qty IS NULL OR p_planned_qty <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to produce must be more than zero.';
  END IF;
  IF p_planned_qty <> ROUND(p_planned_qty, v_decimals) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product is counted in whole units. Remove the decimals.';
  END IF;

  INSERT INTO production_orders (bom_id, planned_qty, scheduled_date, status_id, remarks)
  VALUES (v_bom_id, p_planned_qty, p_scheduled_date, 1, NULLIF(TRIM(p_remarks), ''));
  SET p_production_id = LAST_INSERT_ID();
  INSERT INTO production_status_history (production_id, status_id, changed_by)
  VALUES (p_production_id, 1, p_user_id);
  COMMIT;
END$$

CREATE PROCEDURE sp_start_production(IN p_production_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE v_locked INT;
  DECLARE v_short TEXT;
  DECLARE v_message VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 1 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a planned production can be started. Refresh the list.';
  END IF;

  -- Lock the lots first so two people cannot claim the same stock. This must
  -- come before any normal read, which would fix an old view of the stock.
  -- STRAIGHT_JOIN keeps one locking order (by material), to avoid deadlocks.
  SELECT STRAIGHT_JOIN COUNT(*) INTO v_locked
    FROM production_orders o JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN stock_lots l ON l.item_id = bi.material_id
   WHERE o.production_id = p_production_id FOR UPDATE;

  SELECT GROUP_CONCAT(CONCAT(v.item_name, ' (need ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM fn_material_needed(bi.qty_per_batch, b.yield_qty, o.planned_qty, v.decimal_places))),
                             ', available ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM v.qty_available)), ' ', v.unit_code, ')')
                      ORDER BY v.item_name SEPARATOR '; ') INTO v_short
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id
    JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN v_item_stock v ON v.item_id = bi.material_id
   WHERE o.production_id = p_production_id
     AND v.qty_available < fn_material_needed(bi.qty_per_batch, b.yield_qty, o.planned_qty, v.decimal_places);
  IF v_short IS NOT NULL THEN
    SET v_message = LEFT(CONCAT('Not enough materials: ', v_short), 480);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  UPDATE production_orders SET status_id = 2 WHERE production_id = p_production_id;
  INSERT INTO production_status_history (production_id, status_id, changed_by) VALUES (p_production_id, 2, p_user_id);
  COMMIT;
END$$

CREATE PROCEDURE sp_record_output(
  IN p_production_id INT UNSIGNED, IN p_good_qty DECIMAL(14,4), IN p_rejected_qty DECIMAL(14,4), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status, v_decimals TINYINT UNSIGNED;
  DECLARE v_planned, v_good DECIMAL(14,4);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id), MAX(planned_qty) INTO v_status, v_planned
    FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 2 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Output can only be recorded while production is in progress.';
  END IF;
  SET p_good_qty = COALESCE(p_good_qty, 0), p_rejected_qty = COALESCE(p_rejected_qty, 0);
  IF p_good_qty < 0 OR p_rejected_qty < 0 OR p_good_qty + p_rejected_qty = 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter how many good or rejected pieces were made.';
  END IF;

  SELECT decimal_places INTO v_decimals FROM v_production_orders WHERE production_id = p_production_id;
  IF p_good_qty <> ROUND(p_good_qty, v_decimals) OR p_rejected_qty <> ROUND(p_rejected_qty, v_decimals) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product is counted in whole units. Remove the decimals.';
  END IF;
  SELECT COALESCE(SUM(good_qty), 0) INTO v_good FROM production_outputs WHERE production_id = p_production_id;
  IF v_good + p_good_qty > v_planned THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Good quantity is more than the planned quantity.';
  END IF;

  INSERT INTO production_outputs (production_id, good_qty, rejected_qty, recorded_by)
  VALUES (p_production_id, p_good_qty, p_rejected_qty, p_user_id);
  COMMIT;
END$$

-- Deduct materials + add finished goods + close the order: all or nothing.
-- Materials come from the lot that expires first, then the next one.
CREATE PROCEDURE sp_complete_production(IN p_production_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE v_product_id, v_new_lot_id INT UNSIGNED;
  DECLARE v_shelf_life SMALLINT UNSIGNED;
  DECLARE v_started_on DATE;
  DECLARE v_locked INT;
  DECLARE v_good, v_made DECIMAL(14,4);
  DECLARE v_short TEXT;
  DECLARE v_message VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 2 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a production in progress can be completed. Refresh the list.';
  END IF;

  -- Lock the lots before any normal read. Same order as sp_start_production.
  SELECT STRAIGHT_JOIN COUNT(*) INTO v_locked
    FROM production_orders o JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN stock_lots l ON l.item_id = bi.material_id
   WHERE o.production_id = p_production_id FOR UPDATE;

  SELECT COALESCE(SUM(good_qty), 0), COALESCE(SUM(good_qty + rejected_qty), 0) INTO v_good, v_made
    FROM production_outputs WHERE production_id = p_production_id;
  IF v_good <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Record at least one good finished product before completing.';
  END IF;

  -- A lot is usable if it was not expired on the day the production started,
  -- so work past midnight is not blocked.
  SELECT DATE(changed_at) INTO v_started_on
    FROM production_status_history WHERE production_id = p_production_id AND status_id = 2;

  -- Good and rejected pieces both used materials
  CREATE OR REPLACE TEMPORARY TABLE tmp_needed (
    material_id INT UNSIGNED PRIMARY KEY, qty_needed DECIMAL(14,4) NOT NULL) ENGINE=InnoDB;
  INSERT INTO tmp_needed (material_id, qty_needed)
  SELECT bi.material_id, fn_material_needed(bi.qty_per_batch, b.yield_qty, v_made, u.decimal_places)
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id
    JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN items i ON i.item_id = bi.material_id
    JOIN units u ON u.unit_id = i.unit_id
   WHERE o.production_id = p_production_id;

  SELECT GROUP_CONCAT(CONCAT(x.item_name, ' (need ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM x.qty_needed)),
                             ', usable ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM x.qty_usable)), ' ', x.unit_code, ')')
                      ORDER BY x.item_name SEPARATOR '; ') INTO v_short
    FROM (SELECT i.item_name, u.unit_code, n.qty_needed, COALESCE(SUM(l.qty_on_hand), 0) AS qty_usable
            FROM tmp_needed n
            JOIN items i ON i.item_id = n.material_id
            JOIN units u ON u.unit_id = i.unit_id
            LEFT JOIN stock_lots l ON l.item_id = n.material_id
                  AND (l.expiry_date IS NULL OR l.expiry_date >= v_started_on)
           GROUP BY n.material_id, i.item_name, u.unit_code, n.qty_needed) x
   WHERE x.qty_usable < x.qty_needed;
  IF v_short IS NOT NULL THEN
    SET v_message = LEFT(CONCAT('Not enough materials: ', v_short), 480);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  -- Choose the lots into a temporary table first: the movements trigger updates
  -- stock_lots, so the insert below may not read from it (error 1442).
  -- qty_before = what the lots that expire earlier already give.
  CREATE OR REPLACE TEMPORARY TABLE tmp_picked (
    lot_id INT UNSIGNED PRIMARY KEY, qty DECIMAL(14,4) NOT NULL) ENGINE=InnoDB;
  INSERT INTO tmp_picked (lot_id, qty)
  SELECT x.lot_id, LEAST(x.qty_on_hand, x.qty_needed - x.qty_before)
    FROM (SELECT l.lot_id, l.qty_on_hand, n.qty_needed,
                 SUM(l.qty_on_hand) OVER (PARTITION BY l.item_id
                     ORDER BY l.expiry_date IS NULL, l.expiry_date, l.lot_id
                     ROWS UNBOUNDED PRECEDING) - l.qty_on_hand AS qty_before
            FROM tmp_needed n JOIN stock_lots l ON l.item_id = n.material_id
           WHERE l.qty_on_hand > 0
             AND (l.expiry_date IS NULL OR l.expiry_date >= v_started_on)) x
   WHERE x.qty_before < x.qty_needed;

  -- 1. Materials out
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, production_id, moved_by)
  SELECT lot_id, 2, qty, p_production_id, p_user_id FROM tmp_picked ORDER BY lot_id;

  -- 2. Finished goods in, as a new lot (good pieces only)
  SELECT i.item_id, i.shelf_life_days INTO v_product_id, v_shelf_life
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id JOIN items i ON i.item_id = b.product_id
   WHERE o.production_id = p_production_id;
  INSERT INTO stock_lots (item_id, received_date, expiry_date)
  VALUES (v_product_id, CURDATE(), CURDATE() + INTERVAL v_shelf_life DAY);
  SET v_new_lot_id = LAST_INSERT_ID();
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, production_id, moved_by)
  VALUES (v_new_lot_id, 3, v_good, p_production_id, p_user_id);

  -- 3. Close the order. uq_history_once refuses a second completion.
  UPDATE production_orders SET status_id = 3 WHERE production_id = p_production_id;
  INSERT INTO production_status_history (production_id, status_id, changed_by) VALUES (p_production_id, 3, p_user_id);
  COMMIT;
  DROP TEMPORARY TABLE IF EXISTS tmp_needed, tmp_picked;
END$$

CREATE PROCEDURE sp_cancel_production(IN p_production_id INT UNSIGNED, IN p_reason VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status NOT IN (1, 2) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a planned or in-progress production can be cancelled.';
  END IF;
  IF p_reason IS NULL OR TRIM(p_reason) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a reason for cancelling.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_outputs WHERE production_id = p_production_id) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Pieces were already recorded, so materials were used. Complete it instead.';
  END IF;
  UPDATE production_orders SET status_id = 4 WHERE production_id = p_production_id;
  INSERT INTO production_status_history (production_id, status_id, changed_by, note)
  VALUES (p_production_id, 4, p_user_id, TRIM(p_reason));
  COMMIT;
END$$

-- Stock in from outside production: creates one lot and its movement.
-- p_type_code: OPENING, PURCHASE_IN or ADJUST_IN. Other modules call this too.
CREATE PROCEDURE sp_receive_stock(
  IN p_item_id INT UNSIGNED, IN p_type_code VARCHAR(20), IN p_quantity DECIMAL(14,4), IN p_expiry_date DATE,
  IN p_remarks VARCHAR(255), IN p_user_id INT UNSIGNED, OUT p_lot_id INT UNSIGNED)
BEGIN
  DECLARE v_item_type VARCHAR(10);
  DECLARE v_shelf_life SMALLINT UNSIGNED;
  DECLARE v_type_id TINYINT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(item_type), MAX(shelf_life_days) INTO v_item_type, v_shelf_life
    FROM items WHERE item_id = p_item_id AND is_active = 1;
  IF v_item_type IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This item does not exist or is not in use.';
  END IF;
  SELECT MAX(movement_type_id) INTO v_type_id
    FROM movement_types WHERE type_code = p_type_code AND direction = 1 AND is_production = 0;
  IF v_type_id IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Choose opening balance, purchase or adjustment in.';
  END IF;
  IF p_quantity IS NULL OR p_quantity <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to receive must be more than zero.';
  END IF;
  IF p_expiry_date < CURDATE() THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This stock is already expired. Check the expiry date.';
  END IF;
  IF p_expiry_date IS NULL AND v_item_type = 'FINISHED' THEN
    SET p_expiry_date = CURDATE() + INTERVAL v_shelf_life DAY;
  END IF;

  INSERT INTO stock_lots (item_id, received_date, expiry_date) VALUES (p_item_id, CURDATE(), p_expiry_date);
  SET p_lot_id = LAST_INSERT_ID();
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
  VALUES (p_lot_id, v_type_id, p_quantity, p_user_id, NULLIF(TRIM(p_remarks), ''));
  COMMIT;
END$$

-- Takes spoiled or expired stock out of one lot. Allowed even if a production
-- has set it aside, because spoiled stock cannot be used anyway.
CREATE PROCEDURE sp_write_off_stock(
  IN p_lot_id INT UNSIGNED, IN p_quantity DECIMAL(14,4), IN p_reason VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_on_hand DECIMAL(14,4);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(qty_on_hand) INTO v_on_hand FROM stock_lots WHERE lot_id = p_lot_id FOR UPDATE;
  IF v_on_hand IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This lot does not exist. Refresh the list.';
  END IF;
  IF p_reason IS NULL OR TRIM(p_reason) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a reason for writing off this stock.';
  END IF;
  IF p_quantity IS NULL OR p_quantity <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to write off must be more than zero.';
  END IF;
  IF p_quantity > v_on_hand THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This is more than what is left in the lot. Refresh the list.';
  END IF;

  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
  VALUES (p_lot_id, 8, p_quantity, p_user_id, TRIM(p_reason));
  COMMIT;
END$$

-- The app login cannot write to tables, so it records each sign-in try here.
-- Never pass a password to this procedure.
CREATE PROCEDURE sp_record_login(IN p_username VARCHAR(255), IN p_success TINYINT)
BEGIN
  INSERT INTO login_attempts (username, was_successful)
  VALUES (LEFT(TRIM(COALESCE(p_username, '')), 40), IF(p_success = 1, 1, 0));
END$$

DELIMITER ;

-- ============================================================
-- Client revision, 28 Dec 2026: customer orders, order-based production,
-- prices, company information, system logs, and lists that an administrator
-- can change in the app.
-- Run it ONCE, after 02_routines.sql. It works on an empty new database and on
-- a database that is already in use: it only adds, it never drops or empties.
-- Make a backup first (backup.ps1).
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

-- ---------- Tables ------------------------------------------

CREATE TABLE customers (
  customer_id  INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  full_name    VARCHAR(100) NOT NULL,
  contact_no   VARCHAR(40)  NOT NULL DEFAULT '',
  UNIQUE KEY uq_customers_name_contact (full_name, contact_no)
) ENGINE=InnoDB;

CREATE TABLE order_statuses (
  status_id    TINYINT UNSIGNED PRIMARY KEY,
  status_code  VARCHAR(20) NOT NULL,
  status_name  VARCHAR(40) NOT NULL,
  UNIQUE KEY uq_order_statuses_code (status_code)
) ENGINE=InnoDB;

INSERT INTO order_statuses (status_id, status_code, status_name) VALUES
  (1, 'PENDING',   'Pending'),
  (2, 'CONFIRMED', 'Confirmed'),
  (3, 'COMPLETED', 'Completed'),
  (4, 'CANCELLED', 'Cancelled');

-- One customer order: one product. The price is the price on the day of the
-- order, so a later price change does not change old orders.
CREATE TABLE customer_orders (
  order_id     INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  customer_id  INT UNSIGNED NOT NULL,
  product_id   INT UNSIGNED NOT NULL,
  quantity     DECIMAL(14,4) NOT NULL,
  unit_price   DECIMAL(12,2) NOT NULL COMMENT 'Price when it was ordered',
  due_date     DATE NOT NULL,
  status_id    TINYINT UNSIGNED NOT NULL,
  remarks      VARCHAR(255) NULL,
  KEY ix_customer_orders_status_due (status_id, due_date),
  CONSTRAINT fk_customer_orders_customer FOREIGN KEY (customer_id) REFERENCES customers (customer_id),
  CONSTRAINT fk_customer_orders_product  FOREIGN KEY (product_id)  REFERENCES items (item_id),
  CONSTRAINT fk_customer_orders_status   FOREIGN KEY (status_id)   REFERENCES order_statuses (status_id),
  CONSTRAINT ck_customer_orders_qty   CHECK (quantity > 0),
  CONSTRAINT ck_customer_orders_price CHECK (unit_price >= 0)
) ENGINE=InnoDB;

-- Who changed the status of an order, and when. Each status only once.
CREATE TABLE customer_order_history (
  history_id  INT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  order_id    INT UNSIGNED NOT NULL,
  status_id   TINYINT UNSIGNED NOT NULL,
  changed_by  INT UNSIGNED NOT NULL,
  changed_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  note        VARCHAR(255) NULL,
  UNIQUE KEY uq_order_history_once (order_id, status_id),
  KEY ix_order_history_time (status_id, changed_at),
  CONSTRAINT fk_order_history_order  FOREIGN KEY (order_id)   REFERENCES customer_orders (order_id),
  CONSTRAINT fk_order_history_status FOREIGN KEY (status_id)  REFERENCES order_statuses (status_id),
  CONSTRAINT fk_order_history_user   FOREIGN KEY (changed_by) REFERENCES users (user_id)
) ENGINE=InnoDB;

-- Always exactly one row
CREATE TABLE company_info (
  company_id  TINYINT UNSIGNED PRIMARY KEY DEFAULT 1,
  shop_name   VARCHAR(60)  NOT NULL,
  address     VARCHAR(200) NOT NULL DEFAULT '',
  contact_no  VARCHAR(40)  NOT NULL DEFAULT '',
  email       VARCHAR(100) NOT NULL DEFAULT '',
  CONSTRAINT ck_company_one_row CHECK (company_id = 1)
) ENGINE=InnoDB;
INSERT INTO company_info (company_id, shop_name) VALUES (1, 'Bakeshop');

-- Changes that have no history table of their own: lists, users, company, backups
CREATE TABLE activity_log (
  log_id       BIGINT UNSIGNED AUTO_INCREMENT PRIMARY KEY,
  user_id      INT UNSIGNED NOT NULL,
  happened_at  DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  action       VARCHAR(60)  NOT NULL,
  detail       VARCHAR(255) NOT NULL DEFAULT '',
  KEY ix_activity_time (happened_at),
  CONSTRAINT fk_activity_user FOREIGN KEY (user_id) REFERENCES users (user_id)
) ENGINE=InnoDB;

ALTER TABLE items
  ADD COLUMN unit_price DECIMAL(12,2) NULL COMMENT 'Selling price of a finished product' AFTER reorder_level,
  ADD CONSTRAINT ck_items_price CHECK (unit_price IS NULL OR unit_price >= 0);

-- NULL = planned production. A number = made for that customer order.
ALTER TABLE production_orders
  ADD COLUMN order_id INT UNSIGNED NULL AFTER bom_id,
  ADD CONSTRAINT fk_orders_customer_order FOREIGN KEY (order_id) REFERENCES customer_orders (order_id);

DELIMITER $$

-- ---------- Views -------------------------------------------

CREATE VIEW v_production_types AS
SELECT o.production_id, o.order_id,
       IF(o.order_id IS NULL, 'PLANNED', 'ORDER') AS type_code,
       IF(o.order_id IS NULL, 'Planned', 'Order-based') AS type_name,
       IF(o.order_id IS NULL, NULL, CONCAT('ORD-', LPAD(o.order_id, 6, '0'))) AS order_no,
       c.full_name AS customer_name, co.due_date
  FROM production_orders o
  LEFT JOIN customer_orders co ON co.order_id = o.order_id
  LEFT JOIN customers c ON c.customer_id = co.customer_id$$

-- production_id: the newest production of the order that was not cancelled.
-- can_produce: the order is open, nothing is being made for it, and the stock is not enough.
CREATE VIEW v_customer_orders AS
SELECT co.order_id, CONCAT('ORD-', LPAD(co.order_id, 6, '0')) AS order_no,
       c.full_name AS customer_name, c.contact_no,
       i.item_id AS product_id, i.item_name AS product_name, i.image_file, i.unit_code, i.decimal_places,
       co.quantity, co.unit_price, CAST(ROUND(co.quantity * co.unit_price, 2) AS DECIMAL(14,2)) AS total,
       co.due_date, s.status_code, s.status_name, co.remarks, i.qty_available,
       p.production_id, IF(p.production_id IS NULL, NULL, CONCAT('PRD-', LPAD(p.production_id, 6, '0'))) AS production_no,
       ps.status_code AS production_status_code, ps.status_name AS production_status_name,
       (co.status_id IN (1, 2) AND COALESCE(ps.status_id, 3) = 3 AND i.qty_available < co.quantity) AS can_produce,
       h1.changed_at AS created_at,   u1.full_name AS created_by,
       h2.changed_at AS confirmed_at, u2.full_name AS confirmed_by,
       h3.changed_at AS completed_at, u3.full_name AS completed_by,
       h4.changed_at AS cancelled_at, u4.full_name AS cancelled_by, h4.note AS cancel_reason
  FROM customer_orders co
  JOIN customers c ON c.customer_id = co.customer_id
  JOIN order_statuses s ON s.status_id = co.status_id
  JOIN v_item_stock i ON i.item_id = co.product_id
  LEFT JOIN (SELECT order_id, MAX(production_id) AS production_id FROM production_orders
              WHERE order_id IS NOT NULL AND status_id <> 4 GROUP BY order_id) x ON x.order_id = co.order_id
  LEFT JOIN production_orders p ON p.production_id = x.production_id
  LEFT JOIN production_statuses ps ON ps.status_id = p.status_id
  LEFT JOIN customer_order_history h1 ON h1.order_id = co.order_id AND h1.status_id = 1
  LEFT JOIN users u1 ON u1.user_id = h1.changed_by
  LEFT JOIN customer_order_history h2 ON h2.order_id = co.order_id AND h2.status_id = 2
  LEFT JOIN users u2 ON u2.user_id = h2.changed_by
  LEFT JOIN customer_order_history h3 ON h3.order_id = co.order_id AND h3.status_id = 3
  LEFT JOIN users u3 ON u3.user_id = h3.changed_by
  LEFT JOIN customer_order_history h4 ON h4.order_id = co.order_id AND h4.status_id = 4
  LEFT JOIN users u4 ON u4.user_id = h4.changed_by$$

-- Everything people did, from every table that keeps who and when
CREATE VIEW v_system_log AS
SELECT CONCAT('login-', a.attempt_id) AS log_key, a.attempted_at AS happened_at, 'SIGN_IN' AS kind,
       COALESCE(u.full_name, a.username) AS person,
       IF(a.was_successful = 1, 'Signed in', 'Sign-in refused') AS action, CONCAT('Username: ', a.username) AS detail
  FROM login_attempts a LEFT JOIN users u ON u.username = a.username
UNION ALL
SELECT CONCAT('step-', h.history_id), h.changed_at, 'PRODUCTION', u.full_name, CONCAT('Production ', IF(h.status_id = 2, 'started', LOWER(s.status_name))),
       CONCAT('PRD-', LPAD(h.production_id, 6, '0'), ', ', i.item_name, IF(h.note IS NULL, '', CONCAT('. ', h.note)))
  FROM production_status_history h
  JOIN production_statuses s ON s.status_id = h.status_id
  JOIN users u ON u.user_id = h.changed_by
  JOIN production_orders o ON o.production_id = h.production_id
  JOIN boms b ON b.bom_id = o.bom_id JOIN items i ON i.item_id = b.product_id
UNION ALL
SELECT CONCAT('count-', x.output_id), x.recorded_at, 'PRODUCTION', u.full_name, 'Recorded output',
       CONCAT('PRD-', LPAD(x.production_id, 6, '0'), ', ', FORMAT(x.good_qty, 0), ' good, ', FORMAT(x.rejected_qty, 0), ' rejected')
  FROM production_outputs x JOIN users u ON u.user_id = x.recorded_by
UNION ALL
SELECT CONCAT('order-', h.history_id), h.changed_at, 'ORDER', u.full_name, IF(h.status_id = 1, 'New order', CONCAT('Order ', LOWER(s.status_name))),
       CONCAT('ORD-', LPAD(h.order_id, 6, '0'), ', ', c.full_name, IF(h.note IS NULL, '', CONCAT('. ', h.note)))
  FROM customer_order_history h
  JOIN order_statuses s ON s.status_id = h.status_id
  JOIN users u ON u.user_id = h.changed_by
  JOIN customer_orders co ON co.order_id = h.order_id JOIN customers c ON c.customer_id = co.customer_id
UNION ALL
SELECT CONCAT('stock-', m.movement_id), m.moved_at, 'STOCK', m.moved_by, m.type_name,
       CONCAT(m.item_name, ', ', FORMAT(ABS(m.signed_qty), m.decimal_places), ' ', m.unit_code, IF(m.remarks IS NULL, '', CONCAT('. ', m.remarks)))
  FROM v_stock_movements m WHERE m.production_id IS NULL
UNION ALL
SELECT CONCAT('change-', l.log_id), l.happened_at, 'SETTINGS', u.full_name, l.action, l.detail
  FROM activity_log l JOIN users u ON u.user_id = l.user_id$$

-- ---------- Customer orders ---------------------------------

CREATE PROCEDURE sp_create_order(
  IN p_customer_name VARCHAR(100), IN p_contact_no VARCHAR(40), IN p_product_id INT UNSIGNED, IN p_quantity DECIMAL(14,4),
  IN p_due_date DATE, IN p_remarks VARCHAR(255), IN p_user_id INT UNSIGNED, OUT p_order_id INT UNSIGNED)
BEGIN
  DECLARE v_customer_id INT UNSIGNED;
  DECLARE v_decimals TINYINT UNSIGNED;
  DECLARE v_price DECIMAL(12,2);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SET p_customer_name = TRIM(COALESCE(p_customer_name, '')), p_contact_no = TRIM(COALESCE(p_contact_no, ''));
  IF p_customer_name = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter the name of the customer.';
  END IF;
  SELECT MAX(u.decimal_places), MAX(i.unit_price) INTO v_decimals, v_price
    FROM items i JOIN units u ON u.unit_id = i.unit_id
   WHERE i.item_id = p_product_id AND i.item_type = 'FINISHED' AND i.is_active = 1;
  IF v_decimals IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Choose a product that is in use.';
  END IF;
  IF v_price IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product has no price yet. Set it in Products first.';
  END IF;
  IF p_quantity IS NULL OR p_quantity <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to order must be more than zero.';
  END IF;
  IF p_quantity <> ROUND(p_quantity, v_decimals) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product is counted in whole units. Remove the decimals.';
  END IF;
  IF p_due_date IS NULL OR p_due_date < CURDATE() THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The due date cannot be in the past.';
  END IF;

  INSERT INTO customers (full_name, contact_no) VALUES (p_customer_name, p_contact_no)
    ON DUPLICATE KEY UPDATE customer_id = LAST_INSERT_ID(customer_id);
  SET v_customer_id = LAST_INSERT_ID();
  INSERT INTO customer_orders (customer_id, product_id, quantity, unit_price, due_date, status_id, remarks)
  VALUES (v_customer_id, p_product_id, p_quantity, v_price, p_due_date, 1, NULLIF(TRIM(p_remarks), ''));
  SET p_order_id = LAST_INSERT_ID();
  INSERT INTO customer_order_history (order_id, status_id, changed_by) VALUES (p_order_id, 1, p_user_id);
  COMMIT;
END$$

CREATE PROCEDURE sp_confirm_order(IN p_order_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM customer_orders WHERE order_id = p_order_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 1 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a pending order can be confirmed. Refresh the list.';
  END IF;
  UPDATE customer_orders SET status_id = 2 WHERE order_id = p_order_id;
  INSERT INTO customer_order_history (order_id, status_id, changed_by) VALUES (p_order_id, 2, p_user_id);
  COMMIT;
END$$

-- Plans a production for one order. Planning it also confirms the order.
CREATE PROCEDURE sp_create_order_production(
  IN p_order_id INT UNSIGNED, IN p_planned_qty DECIMAL(14,4), IN p_scheduled_date DATE,
  IN p_remarks VARCHAR(255), IN p_user_id INT UNSIGNED, OUT p_production_id INT UNSIGNED)
BEGIN
  DECLARE v_status, v_decimals TINYINT UNSIGNED;
  DECLARE v_product_id, v_bom_id INT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id), MAX(product_id) INTO v_status, v_product_id
    FROM customer_orders WHERE order_id = p_order_id FOR UPDATE;
  IF v_status IS NULL OR v_status NOT IN (1, 2) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This order is not open any more. Refresh the list.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_orders WHERE order_id = p_order_id AND status_id IN (1, 2)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This order already has an open production.';
  END IF;
  SELECT MAX(b.bom_id), MAX(u.decimal_places) INTO v_bom_id, v_decimals
    FROM boms b JOIN items i ON i.item_id = b.product_id JOIN units u ON u.unit_id = i.unit_id
   WHERE b.product_id = v_product_id AND b.is_active = 1 AND i.is_active = 1
     AND EXISTS (SELECT 1 FROM bom_items bi WHERE bi.bom_id = b.bom_id);
  IF v_bom_id IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product has no active BOM with materials.';
  END IF;
  IF p_planned_qty IS NULL OR p_planned_qty <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to produce must be more than zero.';
  END IF;
  IF p_planned_qty <> ROUND(p_planned_qty, v_decimals) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This product is counted in whole units. Remove the decimals.';
  END IF;

  INSERT INTO production_orders (bom_id, order_id, planned_qty, scheduled_date, status_id, remarks)
  VALUES (v_bom_id, p_order_id, p_planned_qty, p_scheduled_date, 1, NULLIF(TRIM(p_remarks), ''));
  SET p_production_id = LAST_INSERT_ID();
  INSERT INTO production_status_history (production_id, status_id, changed_by) VALUES (p_production_id, 1, p_user_id);
  IF v_status = 1 THEN
    UPDATE customer_orders SET status_id = 2 WHERE order_id = p_order_id;
    INSERT INTO customer_order_history (order_id, status_id, changed_by) VALUES (p_order_id, 2, p_user_id);
  END IF;
  COMMIT;
END$$

-- The customer gets the products: finished goods out + order closed, all or nothing.
-- Uses the lot that expires first. Expired stock is never given out.
CREATE PROCEDURE sp_complete_order(IN p_order_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE v_product_id INT UNSIGNED;
  DECLARE v_quantity, v_usable DECIMAL(14,4);
  DECLARE v_locked INT;
  DECLARE v_message VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id), MAX(product_id), MAX(quantity) INTO v_status, v_product_id, v_quantity
    FROM customer_orders WHERE order_id = p_order_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 2 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a confirmed order can be completed. Refresh the list.';
  END IF;
  -- The lots first, before anything is only read: two orders for the last pieces must wait for each other
  SELECT COUNT(*) INTO v_locked FROM stock_lots WHERE item_id = v_product_id FOR UPDATE;
  IF EXISTS (SELECT 1 FROM production_orders WHERE order_id = p_order_id AND status_id IN (1, 2)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The production for this order is still open. Complete or cancel it first.';
  END IF;

  SELECT COALESCE(SUM(qty_on_hand), 0) INTO v_usable
    FROM stock_lots WHERE item_id = v_product_id AND (expiry_date IS NULL OR expiry_date >= CURDATE());
  IF v_usable < v_quantity THEN
    SET v_message = CONCAT('Not enough finished products: need ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM v_quantity)),
                           ', available ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM v_usable)), '.');
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  -- Chosen into a temporary table first, for the same reason as in sp_complete_production
  CREATE OR REPLACE TEMPORARY TABLE tmp_order_picked (
    lot_id INT UNSIGNED PRIMARY KEY, qty DECIMAL(14,4) NOT NULL) ENGINE=InnoDB;
  INSERT INTO tmp_order_picked (lot_id, qty)
  SELECT x.lot_id, LEAST(x.qty_on_hand, v_quantity - x.qty_before)
    FROM (SELECT lot_id, qty_on_hand,
                 SUM(qty_on_hand) OVER (ORDER BY expiry_date IS NULL, expiry_date, lot_id ROWS UNBOUNDED PRECEDING) - qty_on_hand AS qty_before
            FROM stock_lots
           WHERE item_id = v_product_id AND qty_on_hand > 0 AND (expiry_date IS NULL OR expiry_date >= CURDATE())) x
   WHERE x.qty_before < v_quantity;
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
  SELECT lot_id, 7, qty, p_user_id, CONCAT('Order ORD-', LPAD(p_order_id, 6, '0')) FROM tmp_order_picked ORDER BY lot_id;

  UPDATE customer_orders SET status_id = 3 WHERE order_id = p_order_id;
  INSERT INTO customer_order_history (order_id, status_id, changed_by) VALUES (p_order_id, 3, p_user_id);
  COMMIT;
  DROP TEMPORARY TABLE IF EXISTS tmp_order_picked;
END$$

CREATE PROCEDURE sp_cancel_order(IN p_order_id INT UNSIGNED, IN p_reason VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM customer_orders WHERE order_id = p_order_id FOR UPDATE;
  IF v_status IS NULL OR v_status NOT IN (1, 2) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a pending or confirmed order can be cancelled.';
  END IF;
  IF p_reason IS NULL OR TRIM(p_reason) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a reason for cancelling.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_orders WHERE order_id = p_order_id AND status_id IN (1, 2)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The production for this order is still open. Complete or cancel it first.';
  END IF;
  UPDATE customer_orders SET status_id = 4 WHERE order_id = p_order_id;
  INSERT INTO customer_order_history (order_id, status_id, changed_by, note) VALUES (p_order_id, 4, p_user_id, TRIM(p_reason));
  COMMIT;
END$$

-- ---------- Ingredients and products ------------------------

-- p_item_id NULL = a new item; its code is made here (RM-020, FG-007).
CREATE PROCEDURE sp_save_item(
  IN p_item_id INT UNSIGNED, IN p_item_type VARCHAR(10), IN p_item_name VARCHAR(100), IN p_unit_id TINYINT UNSIGNED,
  IN p_reorder_level DECIMAL(14,4), IN p_shelf_life_days INT, IN p_unit_price DECIMAL(12,2), IN p_user_id INT UNSIGNED,
  OUT p_saved_id INT UNSIGNED)
BEGIN
  DECLARE v_old_unit, v_decimals TINYINT UNSIGNED;
  DECLARE v_prefix CHAR(3);
  DECLARE v_number INT UNSIGNED;
  DECLARE v_old_name VARCHAR(100);
  DECLARE v_old_price DECIMAL(12,2);
  DECLARE v_detail VARCHAR(255);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SET p_item_name = TRIM(COALESCE(p_item_name, ''));
  -- One at a time, so two people cannot get the same code
  SELECT COUNT(*) INTO v_number FROM items FOR UPDATE;
  IF p_item_id IS NOT NULL THEN
    SELECT MAX(item_type), MAX(unit_id), MAX(item_name), MAX(unit_price) INTO p_item_type, v_old_unit, v_old_name, v_old_price FROM items WHERE item_id = p_item_id;
    IF p_item_type IS NULL THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This item does not exist any more. Refresh the list.';
    END IF;
  END IF;
  IF p_item_type NOT IN ('RAW', 'FINISHED') THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Choose an ingredient or a finished product.';
  END IF;
  IF p_item_name = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a name.';
  END IF;
  IF EXISTS (SELECT 1 FROM items WHERE item_name = p_item_name AND item_type = p_item_type AND item_id <> COALESCE(p_item_id, 0)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There is already one with this name.';
  END IF;
  SELECT MAX(decimal_places) INTO v_decimals FROM units WHERE unit_id = p_unit_id;
  IF v_decimals IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Choose a unit.';
  END IF;
  IF p_reorder_level IS NULL OR p_reorder_level < 0 OR p_reorder_level <> ROUND(p_reorder_level, v_decimals) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The low stock level must be zero or more, with no more decimals than the unit allows.';
  END IF;
  IF p_item_type = 'FINISHED' THEN
    IF v_decimals > 0 THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A finished product is counted in whole units, for example pieces.';
    END IF;
    IF p_shelf_life_days IS NULL OR p_shelf_life_days < 0 OR p_shelf_life_days > 3650 THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter how many days the product stays good.';
    END IF;
    IF p_unit_price IS NULL OR p_unit_price <= 0 THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The price must be more than zero.';
    END IF;
  ELSE
    SET p_shelf_life_days = NULL, p_unit_price = NULL;
  END IF;
  IF v_old_unit <> p_unit_id AND (EXISTS (SELECT 1 FROM stock_lots WHERE item_id = p_item_id)
      OR EXISTS (SELECT 1 FROM bom_items WHERE material_id = p_item_id) OR EXISTS (SELECT 1 FROM boms WHERE product_id = p_item_id)
      OR EXISTS (SELECT 1 FROM customer_orders WHERE product_id = p_item_id)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The unit cannot change, because this item is already used in stock, recipes or orders.';
  END IF;

  IF p_item_id IS NULL THEN
    SET v_prefix = IF(p_item_type = 'RAW', 'RM-', 'FG-');
    SELECT COALESCE(MAX(CAST(SUBSTRING(item_code, 4) AS UNSIGNED)), 0) + 1 INTO v_number
      FROM items WHERE item_code REGEXP CONCAT('^', v_prefix, '[0-9]+$');
    INSERT INTO items (item_code, item_name, item_type, unit_id, reorder_level, shelf_life_days, unit_price)
    VALUES (CONCAT(v_prefix, LPAD(v_number, GREATEST(3, LENGTH(v_number)), '0')), p_item_name, p_item_type, p_unit_id, p_reorder_level, p_shelf_life_days, p_unit_price);
    SET p_saved_id = LAST_INSERT_ID();
    SET v_detail = p_item_name;
  ELSE
    UPDATE items SET item_name = p_item_name, unit_id = p_unit_id, reorder_level = p_reorder_level,
                     shelf_life_days = p_shelf_life_days, unit_price = p_unit_price WHERE item_id = p_item_id;
    SET p_saved_id = p_item_id;
    SET v_detail = IF(v_old_name = p_item_name, p_item_name, CONCAT(v_old_name, ' is now ', p_item_name));
    IF p_item_type = 'FINISHED' AND NOT v_old_price <=> p_unit_price THEN
      SET v_detail = CONCAT(v_detail, '. Price ', COALESCE(v_old_price, 'not set'), ' to ', p_unit_price);
    END IF;
  END IF;
  INSERT INTO activity_log (user_id, action, detail)
  VALUES (p_user_id, CONCAT(IF(p_item_id IS NULL, 'Added ', 'Changed '), IF(p_item_type = 'RAW', 'ingredient', 'product')), LEFT(v_detail, 255));
  COMMIT;
END$$

-- Deletes an item that was never used. An item with history is only taken out of
-- use, because old productions, orders and stock movements still need it.
CREATE PROCEDURE sp_remove_item(IN p_item_id INT UNSIGNED, IN p_user_id INT UNSIGNED, OUT p_was_deleted TINYINT)
BEGIN
  DECLARE v_type VARCHAR(10);
  DECLARE v_name VARCHAR(100);
  DECLARE v_active, v_used TINYINT;
  DECLARE v_text TEXT;
  DECLARE v_message VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(item_type), MAX(item_name), MAX(is_active) INTO v_type, v_name, v_active FROM items WHERE item_id = p_item_id FOR UPDATE;
  IF v_type IS NULL OR v_active = 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This item is not in use any more. Refresh the list.';
  END IF;
  IF EXISTS (SELECT 1 FROM stock_lots WHERE item_id = p_item_id AND qty_on_hand > 0) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There is still stock of this item. Use it or write it off first.';
  END IF;
  IF EXISTS (SELECT 1 FROM customer_orders WHERE product_id = p_item_id AND status_id IN (1, 2)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There are open orders for this product. Complete or cancel them first.';
  END IF;
  IF EXISTS (SELECT 1 FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id WHERE b.product_id = p_item_id AND o.status_id IN (1, 2)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There are open productions for this product. Complete or cancel them first.';
  END IF;
  SELECT GROUP_CONCAT(DISTINCT p.item_name ORDER BY p.item_name SEPARATOR ', ') INTO v_text
    FROM bom_items bi JOIN boms b ON b.bom_id = bi.bom_id JOIN items p ON p.item_id = b.product_id
   WHERE bi.material_id = p_item_id
     AND ((b.is_active = 1 AND p.is_active = 1) OR EXISTS (SELECT 1 FROM production_orders o WHERE o.bom_id = b.bom_id AND o.status_id IN (1, 2)));
  IF v_text IS NOT NULL THEN
    SET v_message = LEFT(CONCAT('This ingredient is in the recipe of: ', v_text), 480);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  SET v_used = EXISTS (SELECT 1 FROM stock_lots WHERE item_id = p_item_id) OR EXISTS (SELECT 1 FROM boms WHERE product_id = p_item_id)
            OR EXISTS (SELECT 1 FROM bom_items WHERE material_id = p_item_id) OR EXISTS (SELECT 1 FROM customer_orders WHERE product_id = p_item_id);
  IF v_used THEN
    UPDATE items SET is_active = 0 WHERE item_id = p_item_id;
  ELSE
    DELETE FROM items WHERE item_id = p_item_id;
  END IF;
  SET p_was_deleted = NOT v_used;
  INSERT INTO activity_log (user_id, action, detail)
  VALUES (p_user_id, CONCAT(IF(v_used, 'Took out of use: ', 'Deleted '), IF(v_type = 'RAW', 'ingredient', 'product')), v_name);
  COMMIT;
END$$

CREATE PROCEDURE sp_use_item_again(IN p_item_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_name VARCHAR(100);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(item_name) INTO v_name FROM items WHERE item_id = p_item_id AND is_active = 0 FOR UPDATE;
  IF v_name IS NULL THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This item is already in use. Refresh the list.';
  END IF;
  UPDATE items SET is_active = 1 WHERE item_id = p_item_id;
  INSERT INTO activity_log (user_id, action, detail) VALUES (p_user_id, 'Put back in use', v_name);
  COMMIT;
END$$

-- ---------- Settings ----------------------------------------

-- p_target_id NULL = a new user. p_password_hash NULL = keep the password.
-- Never pass a password to this procedure, only its BCrypt hash.
CREATE PROCEDURE sp_save_user(
  IN p_target_id INT UNSIGNED, IN p_username VARCHAR(40), IN p_full_name VARCHAR(100), IN p_role_id TINYINT UNSIGNED,
  IN p_is_active TINYINT, IN p_password_hash CHAR(60), IN p_user_id INT UNSIGNED, OUT p_saved_id INT UNSIGNED)
BEGIN
  DECLARE v_locked INT;
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  -- All users, so two administrators cannot remove each other at the same moment
  SELECT COUNT(*) INTO v_locked FROM users FOR UPDATE;
  SET p_username = TRIM(COALESCE(p_username, '')), p_full_name = TRIM(COALESCE(p_full_name, '')), p_is_active = IF(p_is_active = 1, 1, 0);
  IF p_username NOT REGEXP '^[A-Za-z0-9._-]{1,40}$' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A username has letters, numbers, dots, dashes and underscores only.';
  END IF;
  IF p_full_name = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter the full name.';
  END IF;
  IF NOT EXISTS (SELECT 1 FROM roles WHERE role_id = p_role_id) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Choose a role.';
  END IF;
  IF EXISTS (SELECT 1 FROM users WHERE username = p_username AND user_id <> COALESCE(p_target_id, 0)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This username is already taken.';
  END IF;

  IF p_target_id IS NULL THEN
    IF p_password_hash IS NULL THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'A new user needs a password.';
    END IF;
    INSERT INTO users (role_id, username, password_hash, full_name, is_active) VALUES (p_role_id, p_username, p_password_hash, p_full_name, p_is_active);
    SET p_saved_id = LAST_INSERT_ID();
  ELSE
    IF NOT EXISTS (SELECT 1 FROM users WHERE user_id = p_target_id) THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This user does not exist any more. Refresh the list.';
    END IF;
    IF p_target_id = p_user_id AND p_is_active = 0 THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'You cannot switch off your own account.';
    END IF;
    IF p_target_id = p_user_id AND p_role_id <> (SELECT role_id FROM users WHERE user_id = p_target_id) THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'You cannot change your own role.';
    END IF;
    UPDATE users SET role_id = p_role_id, username = p_username, full_name = p_full_name, is_active = p_is_active,
                     password_hash = COALESCE(p_password_hash, password_hash) WHERE user_id = p_target_id;
    SET p_saved_id = p_target_id;
  END IF;
  IF NOT EXISTS (SELECT 1 FROM users u JOIN roles r ON r.role_id = u.role_id WHERE r.role_name = 'Administrator' AND u.is_active = 1) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'At least one active administrator must stay.';
  END IF;
  INSERT INTO activity_log (user_id, action, detail)
  SELECT p_user_id, IF(p_target_id IS NULL, 'Added user', 'Changed user'),
         LEFT(CONCAT(p_full_name, ', ', r.role_name, IF(p_is_active = 1, '', ', switched off'), IF(p_target_id IS NOT NULL AND p_password_hash IS NOT NULL, ', new password', '')), 255)
    FROM roles r WHERE r.role_id = p_role_id;
  COMMIT;
END$$

CREATE PROCEDURE sp_save_company(
  IN p_shop_name VARCHAR(60), IN p_address VARCHAR(200), IN p_contact_no VARCHAR(40), IN p_email VARCHAR(100), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  IF TRIM(COALESCE(p_shop_name, '')) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter the name of the shop.';
  END IF;
  UPDATE company_info SET shop_name = TRIM(p_shop_name), address = TRIM(COALESCE(p_address, '')),
                          contact_no = TRIM(COALESCE(p_contact_no, '')), email = TRIM(COALESCE(p_email, '')) WHERE company_id = 1;
  INSERT INTO activity_log (user_id, action, detail) VALUES (p_user_id, 'Changed company information', TRIM(p_shop_name));
  COMMIT;
END$$

-- For things that happen outside the database: backups, restores, exported reports
CREATE PROCEDURE sp_log_activity(IN p_action VARCHAR(60), IN p_detail VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  INSERT INTO activity_log (user_id, action, detail) VALUES (p_user_id, p_action, COALESCE(p_detail, ''));
END$$

DELIMITER ;

-- ============================================================
-- Stock management, 28 Dec 2026 (version 1.2.0): take stock out by item, and correct a wrong count.
-- Run it ONCE, after 06_client_revision.sql. It works on an empty new database and on
-- a database that is already in use: no table and no data is changed.
-- Make a backup first (backup.ps1).
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

DELIMITER $$

-- Same as before, with one more rule at can_produce: a product that is not in use cannot be produced
CREATE OR REPLACE VIEW v_customer_orders AS
SELECT co.order_id, CONCAT('ORD-', LPAD(co.order_id, 6, '0')) AS order_no,
       c.full_name AS customer_name, c.contact_no,
       i.item_id AS product_id, i.item_name AS product_name, i.image_file, i.unit_code, i.decimal_places,
       co.quantity, co.unit_price, CAST(ROUND(co.quantity * co.unit_price, 2) AS DECIMAL(14,2)) AS total,
       co.due_date, s.status_code, s.status_name, co.remarks, i.qty_available,
       p.production_id, IF(p.production_id IS NULL, NULL, CONCAT('PRD-', LPAD(p.production_id, 6, '0'))) AS production_no,
       ps.status_code AS production_status_code, ps.status_name AS production_status_name,
       (co.status_id IN (1, 2) AND COALESCE(ps.status_id, 3) = 3 AND i.qty_available < co.quantity AND i.is_active = 1) AS can_produce,
       h1.changed_at AS created_at,   u1.full_name AS created_by,
       h2.changed_at AS confirmed_at, u2.full_name AS confirmed_by,
       h3.changed_at AS completed_at, u3.full_name AS completed_by,
       h4.changed_at AS cancelled_at, u4.full_name AS cancelled_by, h4.note AS cancel_reason
  FROM customer_orders co
  JOIN customers c ON c.customer_id = co.customer_id
  JOIN order_statuses s ON s.status_id = co.status_id
  JOIN v_item_stock i ON i.item_id = co.product_id
  LEFT JOIN (SELECT order_id, MAX(production_id) AS production_id FROM production_orders
              WHERE order_id IS NOT NULL AND status_id <> 4 GROUP BY order_id) x ON x.order_id = co.order_id
  LEFT JOIN production_orders p ON p.production_id = x.production_id
  LEFT JOIN production_statuses ps ON ps.status_id = p.status_id
  LEFT JOIN customer_order_history h1 ON h1.order_id = co.order_id AND h1.status_id = 1
  LEFT JOIN users u1 ON u1.user_id = h1.changed_by
  LEFT JOIN customer_order_history h2 ON h2.order_id = co.order_id AND h2.status_id = 2
  LEFT JOIN users u2 ON u2.user_id = h2.changed_by
  LEFT JOIN customer_order_history h3 ON h3.order_id = co.order_id AND h3.status_id = 3
  LEFT JOIN users u3 ON u3.user_id = h3.changed_by
  LEFT JOIN customer_order_history h4 ON h4.order_id = co.order_id AND h4.status_id = 4
  LEFT JOIN users u4 ON u4.user_id = h4.changed_by$$

-- Takes an item out of stock, over as many lots as needed. The lot that expires first goes first,
-- expired ones before all others. Also allowed for an item that is not in use, to clear what is left.
-- Allowed even if a production has set it aside, because spoiled stock cannot be used anyway.
CREATE PROCEDURE sp_stock_out(
  IN p_item_id INT UNSIGNED, IN p_quantity DECIMAL(14,4), IN p_reason VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_locked INT;
  DECLARE v_on_hand DECIMAL(14,4);
  DECLARE v_message VARCHAR(480);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  -- The lots first: two people who take out the last pieces must wait for each other
  SELECT COUNT(*) INTO v_locked FROM stock_lots WHERE item_id = p_item_id FOR UPDATE;
  IF p_reason IS NULL OR TRIM(p_reason) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a reason for taking this out of stock.';
  END IF;
  IF p_quantity IS NULL OR p_quantity <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Quantity to take out must be more than zero.';
  END IF;
  SELECT COALESCE(SUM(qty_on_hand), 0) INTO v_on_hand FROM stock_lots WHERE item_id = p_item_id;
  IF p_quantity > v_on_hand THEN
    SET v_message = CONCAT('Only ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM v_on_hand)), ' on hand. Type that or less.');
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  -- Chosen into a temporary table first, for the same reason as in sp_complete_production
  CREATE OR REPLACE TEMPORARY TABLE tmp_stock_picked (
    lot_id INT UNSIGNED PRIMARY KEY, qty DECIMAL(14,4) NOT NULL) ENGINE=InnoDB;
  INSERT INTO tmp_stock_picked (lot_id, qty)
  SELECT x.lot_id, LEAST(x.qty_on_hand, p_quantity - x.qty_before)
    FROM (SELECT lot_id, qty_on_hand,
                 SUM(qty_on_hand) OVER (ORDER BY expiry_date IS NULL, expiry_date, lot_id ROWS UNBOUNDED PRECEDING) - qty_on_hand AS qty_before
            FROM stock_lots WHERE item_id = p_item_id AND qty_on_hand > 0) x
   WHERE x.qty_before < p_quantity;
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
  SELECT lot_id, 8, qty, p_user_id, TRIM(p_reason) FROM tmp_stock_picked ORDER BY lot_id;
  COMMIT;
  DROP TEMPORARY TABLE IF EXISTS tmp_stock_picked;
END$$

-- Makes the stock equal to what was really counted, expired stock included.
-- p_seen is the stock on the screen while counting. If it changed since then, the count is old and is refused.
-- Less than expected: taken out, what expires first goes first.
-- More than expected: added to the good lot that expires first, so nothing looks fresher than it is.
CREATE PROCEDURE sp_correct_count(
  IN p_item_id INT UNSIGNED, IN p_seen DECIMAL(14,4), IN p_counted DECIMAL(14,4), IN p_reason VARCHAR(255), IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_locked INT;
  DECLARE v_lot_id INT UNSIGNED;
  DECLARE v_on_hand, v_less DECIMAL(14,4);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT COUNT(*) INTO v_locked FROM stock_lots WHERE item_id = p_item_id FOR UPDATE;
  IF p_reason IS NULL OR TRIM(p_reason) = '' THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Enter a reason for correcting the count.';
  END IF;
  IF p_counted IS NULL OR p_counted < 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The counted quantity must be zero or more.';
  END IF;
  SELECT COALESCE(SUM(qty_on_hand), 0) INTO v_on_hand FROM stock_lots WHERE item_id = p_item_id;
  IF p_seen IS NULL OR p_seen <> v_on_hand THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The stock changed while you were counting. Go back, look at the new number, and count again.';
  END IF;
  IF p_counted = v_on_hand THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'This is the same as the system says. There is nothing to correct.';
  END IF;

  IF p_counted > v_on_hand THEN
    SELECT MAX(x.lot_id) INTO v_lot_id FROM (
      SELECT lot_id FROM stock_lots
       WHERE item_id = p_item_id AND qty_on_hand > 0 AND (expiry_date IS NULL OR expiry_date >= CURDATE())
       ORDER BY expiry_date IS NULL, expiry_date, lot_id LIMIT 1) x;
    IF v_lot_id IS NULL THEN
      SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There is no good stock to add to. Use Stock in, so the expiry date is recorded too.';
    END IF;
    INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
    VALUES (v_lot_id, 5, p_counted - v_on_hand, p_user_id, TRIM(p_reason));
  ELSE
    SET v_less = v_on_hand - p_counted;
    CREATE OR REPLACE TEMPORARY TABLE tmp_stock_picked (
      lot_id INT UNSIGNED PRIMARY KEY, qty DECIMAL(14,4) NOT NULL) ENGINE=InnoDB;
    INSERT INTO tmp_stock_picked (lot_id, qty)
    SELECT x.lot_id, LEAST(x.qty_on_hand, v_less - x.qty_before)
      FROM (SELECT lot_id, qty_on_hand,
                   SUM(qty_on_hand) OVER (ORDER BY expiry_date IS NULL, expiry_date, lot_id ROWS UNBOUNDED PRECEDING) - qty_on_hand AS qty_before
              FROM stock_lots WHERE item_id = p_item_id AND qty_on_hand > 0) x
     WHERE x.qty_before < v_less;
    INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks)
    SELECT lot_id, 6, qty, p_user_id, TRIM(p_reason) FROM tmp_stock_picked ORDER BY lot_id;
  END IF;
  COMMIT;
  DROP TEMPORARY TABLE IF EXISTS tmp_stock_picked;
END$$

DELIMITER ;

