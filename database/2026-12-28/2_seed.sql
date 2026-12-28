-- 2_seed.sql, version of 2026-12-28. Made by make_release.ps1 from: 03_seed, 07_client_revision_seed

-- ============================================================
-- Bakeshop Production Management System: SAMPLE DATA
-- Real Philippine bakery products. Sources of every recipe, shelf life and
-- photo: database/SOURCES.md. Replace them with the client's own before going
-- live. All sample users have the password: Demo@123
-- Dates are relative to the day of import. Import again to freshen them.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_db;

INSERT INTO roles (role_id, role_name) VALUES (1,'Administrator'), (2,'Production Staff'), (3,'Viewer');

INSERT INTO users (user_id, role_id, username, password_hash, full_name) VALUES
  (1, 1, 'admin',  '$2a$11$pUsle2JwKSsQXAvDgeWOHufHQr9DpzLlCMG/eLBTlU4hWCsJ0ivLS', 'System Administrator'),
  (2, 2, 'maria',  '$2a$11$pUsle2JwKSsQXAvDgeWOHufHQr9DpzLlCMG/eLBTlU4hWCsJ0ivLS', 'Maria Santos'),
  (3, 2, 'daniel', '$2a$11$pUsle2JwKSsQXAvDgeWOHufHQr9DpzLlCMG/eLBTlU4hWCsJ0ivLS', 'Daniel Cruz'),
  (4, 3, 'viewer', '$2a$11$pUsle2JwKSsQXAvDgeWOHufHQr9DpzLlCMG/eLBTlU4hWCsJ0ivLS', 'Report Viewer');

INSERT INTO units (unit_id, unit_code, unit_name, decimal_places) VALUES
  (1,'pc','Piece',0), (2,'kg','Kilogram',3), (3,'L','Liter',3);

INSERT INTO items (item_id, item_code, item_name, item_type, unit_id, reorder_level) VALUES
  (1, 'RM-001','All-purpose flour','RAW',2,25),
  (2, 'RM-002','Cake flour','RAW',2,2),
  (3, 'RM-003','White sugar','RAW',2,5),
  (4, 'RM-004','Brown sugar','RAW',2,2),
  (5, 'RM-005','Powdered sugar','RAW',2,0.5),
  (6, 'RM-006','Butter','RAW',2,2),
  (7, 'RM-007','Shortening','RAW',2,1),
  (8, 'RM-008','Vegetable oil','RAW',2,1.5),
  (9, 'RM-009','Fresh milk','RAW',3,10),
  (10,'RM-010','Milk powder','RAW',2,0.3),
  (11,'RM-011','Coconut milk','RAW',3,2),
  (12,'RM-012','Egg','RAW',1,90),
  (13,'RM-013','Dry yeast','RAW',2,0.3),
  (14,'RM-014','Salt','RAW',2,0.5),
  (15,'RM-015','Baking powder','RAW',2,0.1),
  (16,'RM-016','Cream of tartar','RAW',2,0.05),
  (17,'RM-017','Desiccated coconut','RAW',2,1),
  (18,'RM-018','Breadcrumbs','RAW',2,1),
  (19,'RM-019','Cheese','RAW',2,1);

INSERT INTO items (item_id, item_code, item_name, item_type, unit_id, reorder_level, shelf_life_days, image_file) VALUES
  (20,'FG-001','Pandesal','FINISHED',1,60,3,'pandesal.jpg'),
  (21,'FG-002','Ensaymada','FINISHED',1,24,3,'ensaymada.jpg'),
  (22,'FG-003','Spanish bread','FINISHED',1,24,2,'spanish-bread.jpg'),
  (23,'FG-004','Pan de coco','FINISHED',1,24,2,'pan-de-coco.jpg'),
  (24,'FG-005','Monay','FINISHED',1,24,3,'monay.jpg'),
  (25,'FG-006','Mamon','FINISHED',1,24,2,'mamon.jpg');

-- yield_qty = pieces made by one batch
INSERT INTO boms (bom_id, product_id, version_no, yield_qty) VALUES
  (1,20,1,120),(2,21,1,48),(3,22,1,96),(4,23,1,48),(5,24,1,48),(6,25,1,48);
INSERT INTO bom_items (bom_id, material_id, qty_per_batch) VALUES
  -- Pandesal
  (1,1,2.6), (1,3,0.35), (1,6,0.075),(1,8,0.125),(1,9,1.48), (1,12,10),(1,13,0.035),(1,14,0.02), (1,18,0.28),
  -- Ensaymada
  (2,1,1.26),(2,3,0.198),(2,5,0.17), (2,6,0.509),(2,7,0.276),(2,9,0.711),(2,12,9),(2,13,0.024),(2,14,0.014),(2,19,0.339),
  -- Spanish bread
  (3,1,2.19),(3,3,0.297),(3,4,0.639),(3,6,0.594),(3,9,1.422),(3,12,6),(3,13,0.027),(3,14,0.041),(3,18,0.672),
  -- Pan de coco
  (4,1,1.44),(4,3,0.297),(4,4,0.426),(4,9,0.948),(4,11,0.948),(4,12,8),(4,13,0.028),(4,14,0.024),(4,17,0.34),
  -- Monay
  (5,1,1.92),(5,3,0.198),(5,6,0.226),(5,9,0.77), (5,10,0.112),(5,12,8),(5,13,0.028),(5,14,0.024),
  -- Mamon
  (6,2,0.6), (6,3,0.528),(6,8,0.264),(6,9,0.316),(6,12,20),(6,14,0.006),(6,15,0.016),(6,16,0.006);

-- ---------- History, counted back from today ----------------
-- SET TIMESTAMP only gives the sample rows realistic dates.
SET @today = CURDATE(), @now = UNIX_TIMESTAMP();

-- Six days ago: first count
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 6 DAY + INTERVAL '16:00' HOUR_MINUTE);
CALL sp_receive_stock(1, 'OPENING',25,   @today + INTERVAL 90 DAY, 'First count',1,@lot);
CALL sp_receive_stock(2, 'OPENING',2.5,  @today + INTERVAL 75 DAY, 'First count',1,@lot);
CALL sp_receive_stock(3, 'OPENING',15,   NULL,                     'First count',1,@lot);
CALL sp_receive_stock(4, 'OPENING',6,    @today + INTERVAL 200 DAY,'First count',1,@lot);
CALL sp_receive_stock(5, 'OPENING',2,    @today + INTERVAL 200 DAY,'First count',1,@lot);
CALL sp_receive_stock(6, 'OPENING',4,    @today + INTERVAL 5 DAY,  'First count',1,@lot);
CALL sp_receive_stock(7, 'OPENING',4,    @today + INTERVAL 150 DAY,'First count',1,@lot);
CALL sp_receive_stock(8, 'OPENING',5,    @today + INTERVAL 180 DAY,'First count',1,@lot);
CALL sp_receive_stock(9, 'OPENING',20,   @today - INTERVAL 1 DAY,  'First count',1,@lot);
CALL sp_receive_stock(10,'OPENING',1,    @today + INTERVAL 120 DAY,'First count',1,@lot);
CALL sp_receive_stock(11,'OPENING',6,    @today + INTERVAL 240 DAY,'First count',1,@lot);
CALL sp_receive_stock(12,'OPENING',120,  @today + INTERVAL 8 DAY,  'First count',1,@eggs);
CALL sp_receive_stock(13,'OPENING',1.5,  @today + INTERVAL 100 DAY,'First count',1,@lot);
CALL sp_receive_stock(14,'OPENING',5,    NULL,                     'First count',1,@lot);
CALL sp_receive_stock(15,'OPENING',0.5,  @today + INTERVAL 160 DAY,'First count',1,@lot);
CALL sp_receive_stock(16,'OPENING',0.2,  @today + INTERVAL 300 DAY,'First count',1,@lot);
CALL sp_receive_stock(17,'OPENING',3,    @today + INTERVAL 140 DAY,'First count',1,@lot);
CALL sp_receive_stock(18,'OPENING',7,    @today + INTERVAL 45 DAY, 'First count',1,@lot);
CALL sp_receive_stock(19,'OPENING',2.5,  @today + INTERVAL 12 DAY, 'First count',1,@lot);

-- PRD-000001 Pandesal, completed four days ago
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 5 DAY + INTERVAL '15:20' HOUR_MINUTE);
CALL sp_create_production(20, 360, @today - INTERVAL 4 DAY, NULL, 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '03:35' HOUR_MINUTE);
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '06:05' HOUR_MINUTE);
CALL sp_record_output(@id, 360, 0, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '06:12' HOUR_MINUTE);
CALL sp_complete_production(@id, 2);
SELECT lot_id INTO @pandesal1 FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- PRD-000002 Ensaymada, completed four days ago
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 5 DAY + INTERVAL '15:31' HOUR_MINUTE);
CALL sp_create_production(21, 96, @today - INTERVAL 4 DAY, NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '05:02' HOUR_MINUTE);
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '08:45' HOUR_MINUTE);
CALL sp_record_output(@id, 47, 1, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '09:50' HOUR_MINUTE);
CALL sp_record_output(@id, 47, 1, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '09:58' HOUR_MINUTE);
CALL sp_complete_production(@id, 3);
SELECT lot_id INTO @ensaymada FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- PRD-000003 Spanish bread, completed three days ago
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '13:15' HOUR_MINUTE);
CALL sp_create_production(22, 192, @today - INTERVAL 3 DAY, NULL, 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '04:10' HOUR_MINUTE);
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '07:25' HOUR_MINUTE);
CALL sp_record_output(@id, 192, 0, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '07:31' HOUR_MINUTE);
CALL sp_complete_production(@id, 2);
SELECT lot_id INTO @spanish FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- PRD-000004 Mamon, cancelled
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '13:28' HOUR_MINUTE);
CALL sp_create_production(25, 96, @today - INTERVAL 3 DAY, NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 4 DAY + INTERVAL '17:40' HOUR_MINUTE);
CALL sp_cancel_production(@id, 'Customer cancelled the order', 3);

-- Three days ago: flour delivery, so the next pandesal uses two lots
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '14:00' HOUR_MINUTE);
CALL sp_receive_stock(1,'PURCHASE_IN',75,@today + INTERVAL 120 DAY,NULL,1,@lot);

-- PRD-000005 Pandesal, completed two days ago
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '14:05' HOUR_MINUTE);
CALL sp_create_production(20, 480, @today - INTERVAL 2 DAY, NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '03:30' HOUR_MINUTE);
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '06:15' HOUR_MINUTE);
CALL sp_record_output(@id, 474, 6, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '06:24' HOUR_MINUTE);
CALL sp_complete_production(@id, 3);
SELECT lot_id INTO @pandesal2 FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- Two days ago: delivery, and some cracked eggs
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '10:00' HOUR_MINUTE);
CALL sp_receive_stock(9, 'PURCHASE_IN',40, @today + INTERVAL 4 DAY, NULL,1,@lot);
CALL sp_receive_stock(12,'PURCHASE_IN',240,@today + INTERVAL 19 DAY,NULL,1,@lot);
CALL sp_receive_stock(6, 'PURCHASE_IN',5,  @today + INTERVAL 40 DAY,NULL,1,@lot);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '10:20' HOUR_MINUTE);
CALL sp_write_off_stock(@eggs, 5, 'Cracked in storage', 2);

-- PRD-000006 Pan de coco, completed yesterday
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '13:40' HOUR_MINUTE);
CALL sp_create_production(23, 144, @today - INTERVAL 1 DAY, NULL, 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '04:42' HOUR_MINUTE);
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '07:30' HOUR_MINUTE);
CALL sp_record_output(@id, 141, 3, 2);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '07:38' HOUR_MINUTE);
CALL sp_complete_production(@id, 2);
SELECT lot_id INTO @coco FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- PRD-000007 Monay, completed yesterday
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 2 DAY + INTERVAL '13:52' HOUR_MINUTE);
CALL sp_create_production(24, 96, @today - INTERVAL 1 DAY, NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '05:15' HOUR_MINUTE);
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '08:20' HOUR_MINUTE);
CALL sp_record_output(@id, 96, 0, 3);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '08:26' HOUR_MINUTE);
CALL sp_complete_production(@id, 3);
SELECT lot_id INTO @monay FROM stock_movements WHERE production_id = @id AND movement_type_id = 3;

-- Sold. There is no sales module yet, so the sample writes these directly.
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 3 DAY + INTERVAL '18:00' HOUR_MINUTE);
INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks) VALUES
  (@pandesal1,7,340,1,'Counter sales'), (@ensaymada,7,94,1,'Counter sales');
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '18:00' HOUR_MINUTE);
INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by, remarks) VALUES
  (@spanish,7,186,1,'Counter sales'), (@pandesal2,7,420,1,'Counter sales'),
  (@coco,7,100,1,'Counter sales'),    (@monay,7,60,1,'Counter sales');

-- Created yesterday for today
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '14:05' HOUR_MINUTE);
CALL sp_create_production(20, 480, @today, NULL, 2, @today1);
SET TIMESTAMP = UNIX_TIMESTAMP(@today - INTERVAL 1 DAY + INTERVAL '14:12' HOUR_MINUTE);
CALL sp_create_production(21, 144, @today, 'Birthday order', 3, @today2);

-- Today. LEAST keeps the times in the past if the import runs early in the day.
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '03:40' HOUR_MINUTE), @now - 3000);
CALL sp_start_production(@today1, 2);              -- PRD-000008 Pandesal
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '05:10' HOUR_MINUTE), @now - 2400);
CALL sp_start_production(@today2, 3);              -- PRD-000009 Ensaymada
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '06:20' HOUR_MINUTE), @now - 1800);
CALL sp_record_output(@today1, 300, 4, 2);
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '07:35' HOUR_MINUTE), @now - 1200);
CALL sp_record_output(@today1, 168, 8, 2);
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '08:40' HOUR_MINUTE), @now - 900);
CALL sp_record_output(@today2, 60, 0, 3);

-- PRD-000010 to 12, planned
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '09:05' HOUR_MINUTE), @now - 600);
CALL sp_create_production(25, 240, @today + INTERVAL 1 DAY, NULL, 2, @id);
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '09:12' HOUR_MINUTE), @now - 500);
CALL sp_create_production(23, 96, @today + INTERVAL 1 DAY, NULL, 3, @id);
SET TIMESTAMP = LEAST(UNIX_TIMESTAMP(@today + INTERVAL '09:20' HOUR_MINUTE), @now - 400);
CALL sp_create_production(24, 144, @today + INTERVAL 2 DAY, 'Office pre-order', 2, @id);

SET TIMESTAMP = DEFAULT;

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

