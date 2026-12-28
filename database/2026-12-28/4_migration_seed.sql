-- 4_migration_seed.sql, version of 2026-12-28. Made by make_release.ps1 from: 07_client_revision_seed

-- ============================================================
-- SAMPLE DATA for the client revision: prices and customer orders.
-- Run it ONCE, after 03_seed.sql and 06_client_revision.sql.
-- Made up for testing only. Never use it in a real shop.
-- It does not change the stock of any product in the demos D1 to D5 of PLAN.md.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

DROP PROCEDURE IF EXISTS load_revision_sample;
DELIMITER $$
CREATE PROCEDURE load_revision_sample()
BEGIN
  DECLARE v_id INT UNSIGNED;
  DECLARE v_now INT DEFAULT UNIX_TIMESTAMP();
  IF EXISTS (SELECT 1 FROM customer_orders) THEN
    SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'There are orders already. This sample can be loaded only once.';
  END IF;

  UPDATE items SET unit_price = ELT(FIELD(item_code, 'FG-001','FG-002','FG-003','FG-004','FG-005','FG-006'), 5, 25, 12, 10, 8, 20)
   WHERE item_code IN ('FG-001','FG-002','FG-003','FG-004','FG-005','FG-006');

  -- Yesterday
  SET TIMESTAMP = UNIX_TIMESTAMP(CURDATE() - INTERVAL 1 DAY + INTERVAL '13:30' HOUR_MINUTE);
  CALL sp_create_order('Ana Reyes', '0917 555 0101', 21, 144, CURDATE() + INTERVAL 2 DAY, 'Birthday', 2, v_id);        -- ORD-000001
  CALL sp_confirm_order(v_id, 2);
  UPDATE production_orders SET order_id = v_id WHERE production_id = 9 AND remarks = 'Birthday order';
  CALL sp_create_order('Santos Trading', '0917 555 0102', 24, 144, CURDATE() + INTERVAL 3 DAY, 'Office pre-order', 2, v_id);  -- ORD-000002
  CALL sp_confirm_order(v_id, 2);
  UPDATE production_orders SET order_id = v_id WHERE production_id = 12 AND remarks = 'Office pre-order';
  CALL sp_create_order('Liza Ramos', '0917 555 0103', 22, 60, CURDATE() + INTERVAL 2 DAY, NULL, 3, v_id);              -- ORD-000003
  CALL sp_cancel_order(v_id, 'Customer changed the date', 3);

  -- Today
  SET TIMESTAMP = v_now - 300;
  CALL sp_create_order('Mark Villanueva', '0917 555 0104', 24, 24, CURDATE(), 'Pick up', 2, v_id);                     -- ORD-000004
  CALL sp_confirm_order(v_id, 2);
  -- In older sample data the Monay may be expired by now. Then this order stays confirmed.
  IF (SELECT qty_available FROM v_item_stock WHERE item_id = 24) >= 24 THEN
    CALL sp_complete_order(v_id, 2);
  END IF;
  CALL sp_create_order('Jhon Reyes', '0917 555 0105', 25, 48, CURDATE() + INTERVAL 2 DAY, NULL, 3, v_id);              -- ORD-000005
  CALL sp_create_order('Barangay Hall', '0917 555 0106', 20, 240, CURDATE() + INTERVAL 1 DAY, 'Morning meeting', 3, v_id); -- ORD-000006
  SET TIMESTAMP = DEFAULT;
END$$
DELIMITER ;
CALL load_revision_sample();
DROP PROCEDURE load_revision_sample;

