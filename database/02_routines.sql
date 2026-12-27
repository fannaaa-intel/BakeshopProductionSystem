-- ============================================================
-- Bakeshop Production Management System: triggers, views, stored procedures
-- Business errors use SQLSTATE 45000, so the app can show the
-- message to the user as it is.
-- ============================================================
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

CREATE TRIGGER trg_items_after_insert AFTER INSERT ON items FOR EACH ROW
BEGIN
  INSERT INTO item_stock (item_id) VALUES (NEW.item_id);
END$$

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

CREATE TRIGGER trg_movements_before_insert BEFORE INSERT ON stock_movements FOR EACH ROW
BEGIN
  IF (SELECT is_production FROM movement_types WHERE movement_type_id = NEW.movement_type_id)
     <> (NEW.production_id IS NOT NULL) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Production movements need a production number; other movements must not have one.';
  END IF;
  IF NEW.quantity <> ROUND(NEW.quantity, (SELECT u.decimal_places FROM items i JOIN units u ON u.unit_id = i.unit_id
                                           WHERE i.item_id = NEW.item_id)) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'The quantity has more decimals than its unit allows.';
  END IF;
END$$

-- The only place that changes item_stock.
CREATE TRIGGER trg_movements_after_insert AFTER INSERT ON stock_movements FOR EACH ROW
BEGIN
  UPDATE item_stock
     SET qty_on_hand = qty_on_hand + NEW.quantity *
         (SELECT direction FROM movement_types WHERE movement_type_id = NEW.movement_type_id)
   WHERE item_id = NEW.item_id;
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

-- on hand - committed to productions already in progress = available
CREATE VIEW v_item_stock AS
SELECT i.item_id, i.item_code, i.item_name, i.item_type, u.unit_code, u.decimal_places,
       st.qty_on_hand,
       COALESCE(c.qty_committed, 0) AS qty_committed,
       st.qty_on_hand - COALESCE(c.qty_committed, 0) AS qty_available,
       i.reorder_level,
       (st.qty_on_hand - COALESCE(c.qty_committed, 0) <= i.reorder_level) AS is_low,
       i.is_active
  FROM items i
  JOIN units u ON u.unit_id = i.unit_id
  JOIN item_stock st ON st.item_id = i.item_id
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

CREATE VIEW v_bom_details AS
SELECT b.bom_id, b.version_no, b.is_active, b.yield_qty,
       p.item_id AS product_id, p.item_code AS product_code, p.item_name AS product_name,
       m.item_id AS material_id, m.item_code AS material_code, m.item_name AS material_name,
       bi.qty_per_batch, m.unit_code, m.decimal_places, m.qty_on_hand, m.qty_available,
       FLOOR(GREATEST(m.qty_available, 0) * b.yield_qty / bi.qty_per_batch) AS can_make
  FROM boms b
  JOIN items p ON p.item_id = b.product_id
  JOIN bom_items bi ON bi.bom_id = b.bom_id
  JOIN v_item_stock m ON m.item_id = bi.material_id$$

CREATE VIEW v_stock_movements AS
SELECT mv.movement_id, mv.moved_at,
       i.item_id, i.item_code, i.item_name, i.item_type, u.unit_code, u.decimal_places,
       t.type_code, t.type_name,
       mv.quantity * t.direction AS signed_qty,
       mv.production_id,
       IF(mv.production_id IS NULL, NULL, CONCAT('PRD-', LPAD(mv.production_id, 6, '0'))) AS production_no,
       us.full_name AS moved_by, mv.remarks
  FROM stock_movements mv
  JOIN items i ON i.item_id = mv.item_id
  JOIN units u ON u.unit_id = i.unit_id
  JOIN movement_types t ON t.movement_type_id = mv.movement_type_id
  JOIN users us ON us.user_id = mv.moved_by$$

-- Must always return zero rows. If not, someone edited item_stock by hand.
CREATE VIEW v_stock_mismatch AS
SELECT i.item_id, i.item_code, st.qty_on_hand,
       COALESCE(SUM(mv.quantity * t.direction), 0) AS qty_from_movements
  FROM items i
  JOIN item_stock st ON st.item_id = i.item_id
  LEFT JOIN stock_movements mv ON mv.item_id = i.item_id
  LEFT JOIN movement_types t ON t.movement_type_id = mv.movement_type_id
 GROUP BY i.item_id, i.item_code, st.qty_on_hand
HAVING st.qty_on_hand <> qty_from_movements$$

-- ---------- Stored procedures (every production write) ------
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
  DECLARE v_message VARCHAR(128);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 1 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a planned production can be started. Refresh the list.';
  END IF;

  -- Lock the materials first so two people cannot claim the same stock
  SELECT COUNT(*) INTO v_locked
    FROM production_orders o JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN item_stock st ON st.item_id = bi.material_id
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
    SET v_message = LEFT(CONCAT('Not enough materials: ', v_short), 128);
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
CREATE PROCEDURE sp_complete_production(IN p_production_id INT UNSIGNED, IN p_user_id INT UNSIGNED)
BEGIN
  DECLARE v_status TINYINT UNSIGNED;
  DECLARE v_product_id INT UNSIGNED;
  DECLARE v_locked INT;
  DECLARE v_good, v_made DECIMAL(14,4);
  DECLARE v_short TEXT;
  DECLARE v_message VARCHAR(128);
  DECLARE EXIT HANDLER FOR SQLEXCEPTION BEGIN ROLLBACK; RESIGNAL; END;

  START TRANSACTION;
  SELECT MAX(status_id) INTO v_status FROM production_orders WHERE production_id = p_production_id FOR UPDATE;
  IF v_status IS NULL OR v_status <> 2 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Only a production in progress can be completed. Refresh the list.';
  END IF;

  SELECT COUNT(*) INTO v_locked
    FROM production_orders o JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN item_stock st ON st.item_id = bi.material_id
   WHERE o.production_id = p_production_id FOR UPDATE;

  SELECT COALESCE(SUM(good_qty), 0), COALESCE(SUM(good_qty + rejected_qty), 0) INTO v_good, v_made
    FROM production_outputs WHERE production_id = p_production_id;
  IF v_good <= 0 THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Record at least one good finished product before completing.';
  END IF;

  SELECT GROUP_CONCAT(CONCAT(i.item_name, ' (need ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM fn_material_needed(bi.qty_per_batch, b.yield_qty, v_made, u.decimal_places))),
                             ', on hand ', TRIM(TRAILING '.' FROM TRIM(TRAILING '0' FROM st.qty_on_hand)), ')')
                      ORDER BY i.item_name SEPARATOR '; ') INTO v_short
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id
    JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN items i ON i.item_id = bi.material_id
    JOIN units u ON u.unit_id = i.unit_id
    JOIN item_stock st ON st.item_id = bi.material_id
   WHERE o.production_id = p_production_id AND st.qty_on_hand < fn_material_needed(bi.qty_per_batch, b.yield_qty, v_made, u.decimal_places);
  IF v_short IS NOT NULL THEN
    SET v_message = LEFT(CONCAT('Not enough materials: ', v_short), 128);
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = v_message;
  END IF;

  -- 1. Materials out (good and rejected pieces both used materials)
  INSERT INTO stock_movements (item_id, movement_type_id, quantity, production_id, moved_by)
  SELECT bi.material_id, 2, fn_material_needed(bi.qty_per_batch, b.yield_qty, v_made, u.decimal_places), o.production_id, p_user_id
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id
    JOIN bom_items bi ON bi.bom_id = o.bom_id
    JOIN items i ON i.item_id = bi.material_id
    JOIN units u ON u.unit_id = i.unit_id
   WHERE o.production_id = p_production_id;

  -- 2. Finished goods in (good pieces only)
  SELECT b.product_id INTO v_product_id
    FROM production_orders o JOIN boms b ON b.bom_id = o.bom_id WHERE o.production_id = p_production_id;
  INSERT INTO stock_movements (item_id, movement_type_id, quantity, production_id, moved_by)
  VALUES (v_product_id, 3, v_good, p_production_id, p_user_id);

  -- 3. Close the order
  UPDATE production_orders SET status_id = 3 WHERE production_id = p_production_id;
  INSERT INTO production_status_history (production_id, status_id, changed_by) VALUES (p_production_id, 3, p_user_id);
  COMMIT;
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

DELIMITER ;
