-- ============================================================
-- Bakeshop Production Management System: SAMPLE DATA
-- Replace products, ingredients and recipes with the client's own
-- before going live. All sample users have the password: Demo@123
-- ============================================================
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
  (1,'RM-001','Bread flour','RAW',2,25),
  (2,'RM-002','White sugar','RAW',2,5),
  (3,'RM-003','Butter','RAW',2,5),
  (4,'RM-004','Fresh milk','RAW',3,8),
  (5,'RM-005','Egg','RAW',1,60),
  (6,'RM-006','Instant yeast','RAW',2,0.5),
  (7,'RM-007','Salt','RAW',2,1),
  (8,'RM-008','Cocoa powder','RAW',2,1),
  (9,'FG-001','White loaf','FINISHED',1,10),
  (10,'FG-002','Dinner roll','FINISHED',1,48),
  (11,'FG-003','Cinnamon roll','FINISHED',1,24),
  (12,'FG-004','Chocolate muffin','FINISHED',1,24);

-- yield_qty = pieces made by one batch
INSERT INTO boms (bom_id, product_id, version_no, yield_qty) VALUES (1,9,1,10),(2,10,1,48),(3,11,1,24),(4,12,1,24);
INSERT INTO bom_items (bom_id, material_id, qty_per_batch) VALUES
  (1,1,5),  (1,2,0.3), (1,3,0.25),(1,4,1.5),(1,6,0.05), (1,7,0.09),
  (2,1,2),  (2,2,0.25),(2,3,0.3), (2,4,0.9),(2,5,4),(2,6,0.025),(2,7,0.03),
  (3,1,1.2),(3,2,0.5), (3,3,0.35),(3,4,0.5),(3,5,3),(3,6,0.015),(3,7,0.015),
  (4,1,0.9),(4,2,0.6), (4,3,0.3), (4,4,0.6),(4,5,6),(4,8,0.18);

-- SET TIMESTAMP only gives the sample rows realistic dates.
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-22 16:00:00');
INSERT INTO stock_movements (item_id, movement_type_id, quantity, moved_by, remarks) VALUES
  (1,1,150,1,'First count'),(2,1,40,1,'First count'),(3,1,30,1,'First count'),(4,1,60,1,'First count'),
  (5,1,300,1,'First count'),(6,1,3,1,'First count'),(7,1,8,1,'First count'),(8,1,2.5,1,'First count'),
  (9,1,12,1,'First count'),(10,1,36,1,'First count'),(11,1,18,1,'First count'),(12,1,20,1,'First count');

-- PRD-000001
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-22 16:20:00');
CALL sp_create_production(9, 60, '2026-12-23', NULL, 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 04:35:00');
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 07:10:00');
CALL sp_record_output(@id, 60, 0, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 07:18:00');
CALL sp_complete_production(@id, 2);

-- PRD-000002
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-22 16:31:00');
CALL sp_create_production(10, 240, '2026-12-23', NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 05:02:00');
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 07:45:00');
CALL sp_record_output(@id, 144, 2, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 08:50:00');
CALL sp_record_output(@id, 96, 2, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 08:58:00');
CALL sp_complete_production(@id, 3);

-- PRD-000003
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 13:15:00');
CALL sp_create_production(12, 96, '2026-12-24', NULL, 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-24 05:10:00');
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-24 07:25:00');
CALL sp_record_output(@id, 96, 0, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-24 07:31:00');
CALL sp_complete_production(@id, 2);

-- PRD-000004
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 13:28:00');
CALL sp_create_production(11, 72, '2026-12-24', NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-23 17:40:00');
CALL sp_cancel_production(@id, 'Customer cancelled the order', 3);

-- PRD-000005
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-24 14:05:00');
CALL sp_create_production(11, 120, '2026-12-26', NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-26 04:50:00');
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-26 08:15:00');
CALL sp_record_output(@id, 117, 3, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-26 08:24:00');
CALL sp_complete_production(@id, 3);

-- PRD-000006
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-26 13:40:00');
CALL sp_create_production(10, 240, '2026-12-27', 'Holiday catering', 2, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 04:42:00');
CALL sp_start_production(@id, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 07:30:00');
CALL sp_record_output(@id, 142, 2, 2);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 09:05:00');
CALL sp_record_output(@id, 92, 4, 2);

-- PRD-000007
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-26 13:52:00');
CALL sp_create_production(9, 50, '2026-12-27', NULL, 3, @id);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 05:15:00');
CALL sp_start_production(@id, 3);
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 08:20:00');
CALL sp_record_output(@id, 20, 0, 3);

-- PRD-000008
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 10:05:00');
CALL sp_create_production(12, 144, '2026-12-28', NULL, 2, @id);

-- PRD-000009
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 10:12:00');
CALL sp_create_production(11, 96, '2026-12-28', NULL, 3, @id);

-- PRD-000010
SET TIMESTAMP = UNIX_TIMESTAMP('2026-12-27 10:20:00');
CALL sp_create_production(9, 80, '2026-12-29', 'New Year pre-orders', 2, @id);

SET TIMESTAMP = DEFAULT;
