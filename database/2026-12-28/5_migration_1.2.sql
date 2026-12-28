-- 5_migration_1.2.sql, version of 2026-12-28. Made by make_release.ps1 from: 08_stock_management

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

