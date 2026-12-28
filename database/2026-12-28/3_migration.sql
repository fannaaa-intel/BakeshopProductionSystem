-- 3_migration.sql, version of 2026-12-28. Made by make_release.ps1 from: 06_client_revision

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

