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
