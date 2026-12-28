-- ============================================================
-- Self-check. Runs ONLY in the test database, never in bakeshop_db.
-- Use run_tests.ps1: it rebuilds bakeshop_test from the other scripts, runs this
-- file, then tests two connections at the same moment.
-- It adds its own test items, so it does not depend on the sample data.
-- Results stay in the table check_results. Every row must say PASS.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
SET SESSION sql_mode = 'STRICT_ALL_TABLES,ERROR_FOR_DIVISION_BY_ZERO,NO_ZERO_IN_DATE,NO_ZERO_DATE,NO_ENGINE_SUBSTITUTION';
USE bakeshop_test;

CREATE TABLE check_results (
  no INT AUTO_INCREMENT PRIMARY KEY, test VARCHAR(120) NOT NULL, result CHAR(4) NOT NULL) ENGINE=InnoDB;

-- Test items. T-1 needs 2 kg of T-FLOUR and 1 T-EGG for each batch of 10.
INSERT INTO items (item_id, item_code, item_name, item_type, unit_id, shelf_life_days) VALUES
  (901,'T-FLOUR','Test flour','RAW',2,NULL), (902,'T-EGG','Test egg','RAW',1,NULL),
  (903,'T-OLD','Test old milk','RAW',2,NULL), (904,'T-TODAY','Test cream','RAW',2,NULL),
  (905,'T-NIGHT','Test night milk','RAW',2,NULL), (906,'T-LAST','Test last flour','RAW',2,NULL),
  (911,'T-1','Test bread','FINISHED',1,3), (912,'T-2','Test old milk bread','FINISHED',1,2),
  (913,'T-3','Test cream bread','FINISHED',1,2), (914,'T-4','Test night bread','FINISHED',1,2),
  (915,'T-5','Test last bread A','FINISHED',1,2), (916,'T-6','Test last bread B','FINISHED',1,2);
INSERT INTO boms (bom_id, product_id, yield_qty) VALUES (901,911,10),(902,912,10),(903,913,10),(904,914,10),(905,915,10),(906,916,10);
INSERT INTO bom_items (bom_id, material_id, qty_per_batch) VALUES
  (901,901,2),(901,902,1),(902,903,1),(903,904,1),(904,905,1),(905,906,1),(906,906,1);

DROP PROCEDURE IF EXISTS sp_check_add;
DROP PROCEDURE IF EXISTS sp_self_check;
DELIMITER $$
CREATE PROCEDURE sp_check_add(IN p_test VARCHAR(120), IN p_ok BOOLEAN)
BEGIN
  INSERT INTO check_results (test, result) VALUES (p_test, IF(p_ok, 'PASS', 'FAIL'));
END$$

CREATE PROCEDURE sp_self_check()
BEGIN
  DECLARE v_id, v_id2, v_soon, v_later, v_never, v_expired, v_egg, v_lot, v_fg INT UNSIGNED;
  DECLARE v_state CHAR(5) DEFAULT '00000';
  DECLARE v_msg TEXT DEFAULT '';
  DECLARE v_count INT;
  DECLARE v_real_now DOUBLE DEFAULT UNIX_TIMESTAMP();
  -- Remember the error and go on. '45000' = refused by one of our own rules.
  DECLARE CONTINUE HANDLER FOR SQLEXCEPTION GET DIAGNOSTICS CONDITION 1 v_state = RETURNED_SQLSTATE, v_msg = MESSAGE_TEXT;

  -- ---------- Receiving stock ----------
  SET TIMESTAMP = v_real_now - 5 * 86400;
  CALL sp_receive_stock(901, 'PURCHASE_IN', 100, CURDATE() + INTERVAL 4 DAY, NULL, 1, v_expired);   -- expired yesterday
  CALL sp_receive_stock(903, 'PURCHASE_IN', 100, CURDATE() + INTERVAL 4 DAY, NULL, 1, v_lot);       -- expired yesterday
  SET TIMESTAMP = v_real_now;
  CALL sp_receive_stock(901, 'PURCHASE_IN', 50, NULL, NULL, 1, v_never);
  CALL sp_receive_stock(901, 'PURCHASE_IN', 3, CURDATE() + INTERVAL 10 DAY, NULL, 1, v_later);
  CALL sp_receive_stock(901, 'PURCHASE_IN', 2, CURDATE() + INTERVAL 2 DAY, 'Test delivery', 1, v_soon);
  CALL sp_receive_stock(902, 'OPENING', 100, CURDATE() + INTERVAL 8 DAY, NULL, 1, v_egg);
  CALL sp_receive_stock(904, 'PURCHASE_IN', 5, CURDATE(), NULL, 1, v_lot);
  CALL sp_check_add('Receive stock: creates the lot and its movement', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_soon) = 2
    AND (SELECT COUNT(*) FROM stock_movements WHERE lot_id = v_soon AND movement_type_id = 4 AND moved_by = 1 AND remarks = 'Test delivery') = 1);

  SET v_lot = NULL; CALL sp_receive_stock(911, 'ADJUST_IN', 7, NULL, NULL, 1, v_lot);
  CALL sp_check_add('Receive finished goods without a date: expiry comes from the shelf life',
    (SELECT expiry_date FROM stock_lots WHERE lot_id = v_lot) = CURDATE() + INTERVAL 3 DAY);
  SET v_state = '00000'; CALL sp_receive_stock(901, 'PURCHASE_IN', 1, CURDATE() - INTERVAL 1 DAY, NULL, 1, v_lot);
  CALL sp_check_add('Receive stock that is already expired: refused', v_state = '45000');
  SELECT COUNT(*) INTO v_count FROM stock_lots;
  SET v_state = '00000'; CALL sp_receive_stock(902, 'PURCHASE_IN', 1.5, NULL, NULL, 1, v_lot);
  CALL sp_check_add('Receive half an egg: refused, and no empty lot is left', v_state = '45000' AND v_count = (SELECT COUNT(*) FROM stock_lots));
  SET v_state = '00000'; CALL sp_receive_stock(901, 'SALE_OUT', 1, NULL, NULL, 1, v_lot);
  CALL sp_check_add('Receive with an outgoing type: refused', v_state = '45000');

  CALL sp_check_add('Expired stock is on hand but not available',
    (SELECT qty_on_hand = 155 AND qty_expired = 100 AND qty_available = 55 FROM v_item_stock WHERE item_id = 901));

  -- ---------- A production from start to end ----------
  SET v_state = '00000'; CALL sp_create_production(911, 24, CURDATE(), 'Self-check', 1, v_id);
  CALL sp_check_add('Create a production record', v_state = '00000' AND (SELECT status_id FROM production_orders WHERE production_id = v_id) = 1);
  SET v_state = '00000'; CALL sp_create_production(911, 0, CURDATE(), NULL, 1, v_id2);
  CALL sp_check_add('Create with quantity 0: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_create_production(911, 1.5, CURDATE(), NULL, 1, v_id2);
  CALL sp_check_add('Create with quantity 1.5: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('Planned production cannot be completed', v_state = '45000');
  SET v_state = '00000'; CALL sp_start_production(v_id, 1);
  CALL sp_check_add('Start production', v_state = '00000');
  CALL sp_check_add('Started production sets materials aside',
    (SELECT qty_committed = 4.8 AND qty_available = 50.2 FROM v_item_stock WHERE item_id = 901));
  SET v_state = '00000'; CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('Cannot complete with no output', v_state = '45000');
  SET v_state = '00000'; CALL sp_record_output(v_id, 25, 0, 1);
  CALL sp_check_add('More good pieces than planned: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_record_output(v_id, 20, 1, 1); CALL sp_record_output(v_id, 3, 0, 1);
  CALL sp_check_add('Record output twice: 23 good and 1 rejected, stock unchanged', v_state = '00000'
    AND (SELECT good_qty = 23 AND rejected_qty = 1 FROM v_production_orders WHERE production_id = v_id)
    AND (SELECT qty_on_hand FROM v_item_stock WHERE item_id = 901) = 155);

  -- 24 made need 4.8 kg flour: 2 from the first lot, 2.8 from the next
  SET v_state = '00000'; CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('Complete production', v_state = '00000' AND (SELECT status_id FROM production_orders WHERE production_id = v_id) = 3);
  CALL sp_check_add('The lot that expires first is used first', (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_soon) = 0);
  CALL sp_check_add('One material taken from two lots (2 kg and 2.8 kg)',
    (SELECT COUNT(*) = 2 AND SUM(m.quantity) = 4.8 FROM stock_movements m JOIN stock_lots l ON l.lot_id = m.lot_id
      WHERE m.production_id = v_id AND l.item_id = 901)
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_later) = 0.2);
  CALL sp_check_add('Lots with no expiry date go last', (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_never) = 50);
  CALL sp_check_add('Expired lots are skipped', (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_expired) = 100);
  CALL sp_check_add('Eggs deducted in whole pieces (2.4 becomes 3)', (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_egg) = 97);
  SELECT MAX(lot_id) INTO v_fg FROM stock_movements WHERE production_id = v_id AND movement_type_id = 3;
  CALL sp_check_add('Finished goods: only the 23 good pieces are added', (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_fg) = 23);
  CALL sp_check_add('Finished goods get an expiry date: today + shelf life',
    (SELECT expiry_date FROM stock_lots WHERE lot_id = v_fg) = CURDATE() + INTERVAL 3 DAY);

  SELECT COUNT(*) INTO v_count FROM stock_movements;
  SET v_state = '00000'; CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('Completing twice is refused, stock unchanged', v_state = '45000' AND v_count = (SELECT COUNT(*) FROM stock_movements));
  SET v_state = '00000'; INSERT INTO production_status_history (production_id, status_id, changed_by) VALUES (v_id, 3, 1);
  CALL sp_check_add('The history itself refuses a second completion', v_state = '23000');

  -- ---------- Expiry rules when starting and completing ----------
  CALL sp_create_production(912, 10, CURDATE(), NULL, 1, v_id);
  SET v_state = '00000', v_msg = ''; CALL sp_start_production(v_id, 1);
  CALL sp_check_add('Start with only expired stock left: refused, names the material',
    v_state = '45000' AND v_msg LIKE '%Test old milk (need 1, available 0 kg)%');

  CALL sp_create_production(913, 10, CURDATE(), NULL, 1, v_id);
  SET v_state = '00000'; CALL sp_start_production(v_id, 1); CALL sp_record_output(v_id, 10, 0, 1); CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('A lot can still be used on its expiry date', v_state = '00000');

  SET TIMESTAMP = v_real_now - 86400;
  CALL sp_receive_stock(905, 'PURCHASE_IN', 1, CURDATE(), NULL, 1, v_lot);
  CALL sp_create_production(914, 10, CURDATE(), NULL, 1, v_id);
  SET v_state = '00000'; CALL sp_start_production(v_id, 1);
  SET TIMESTAMP = v_real_now;
  CALL sp_record_output(v_id, 10, 0, 1); CALL sp_complete_production(v_id, 1);
  CALL sp_check_add('Started before midnight, completed after: the lot is still usable', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_lot) = 0);

  CALL sp_receive_stock(906, 'PURCHASE_IN', 1.5, NULL, NULL, 1, v_lot);
  CALL sp_create_production(915, 10, CURDATE(), NULL, 1, v_id); CALL sp_create_production(916, 10, CURDATE(), NULL, 1, v_id2);
  CALL sp_start_production(v_id, 1);
  SET v_state = '00000', v_msg = ''; CALL sp_start_production(v_id2, 1);
  CALL sp_check_add('Materials set aside cannot be claimed again', v_state = '45000' AND v_msg LIKE '%Test last flour (need 1, available 0.5 kg)%');
  SET v_state = '00000'; CALL sp_cancel_production(v_id, ' ', 1);
  CALL sp_check_add('Cancel without a reason: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_cancel_production(v_id, 'Self-check', 1); CALL sp_start_production(v_id2, 1);
  CALL sp_check_add('Cancel with a reason: the materials are free again', v_state = '00000');
  CALL sp_cancel_production(v_id2, 'Self-check', 1);

  -- ---------- Expiry states ----------
  INSERT INTO stock_lots (item_id, received_date, expiry_date) VALUES (904, CURDATE(), CURDATE() + INTERVAL 7 DAY), (904, CURDATE(), CURDATE() + INTERVAL 8 DAY),
    (913, CURDATE(), CURDATE() + INTERVAL 1 DAY), (912, CURDATE(), CURDATE() + INTERVAL 2 DAY);
  SET v_lot = LAST_INSERT_ID();
  INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by) VALUES (v_lot,5,1,1),(v_lot+1,5,1,1),(v_lot+2,5,1,1),(v_lot+3,5,1,1);
  CALL sp_check_add('Expiring soon: 7 days for materials, 1 day for finished products',
    (SELECT GROUP_CONCAT(state_code ORDER BY lot_id) FROM v_stock_lots WHERE lot_id BETWEEN v_lot AND v_lot + 3) = 'EXPIRING_SOON,OK,EXPIRING_SOON,OK'
    AND (SELECT state_code = 'EXPIRED' AND days_left = -1 FROM v_stock_lots WHERE lot_id = v_expired)
    AND (SELECT state_code = 'OK' AND days_left IS NULL FROM v_stock_lots WHERE lot_id = v_never));

  -- ---------- Write-off ----------
  SET v_state = '00000'; CALL sp_write_off_stock(v_expired, 40, '  ', 2);
  CALL sp_check_add('Write off without a reason: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_write_off_stock(v_expired, 101, 'Expired', 2);
  CALL sp_check_add('Write off more than what is left: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_write_off_stock(v_expired, 40, 'Expired', 2);
  CALL sp_check_add('Write off: stock drops, movement shows who and why', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_expired) = 60
    AND (SELECT COUNT(*) FROM stock_movements WHERE lot_id = v_expired AND movement_type_id = 8 AND quantity = 40 AND moved_by = 2 AND remarks = 'Expired') = 1);

  -- ---------- Protection ----------
  SET v_state = '00000'; INSERT INTO stock_movements (lot_id, movement_type_id, quantity, moved_by) VALUES (v_egg, 6, 9999, 1);
  CALL sp_check_add('Stock cannot go below zero', v_state <> '00000' AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_egg) = 97);
  SET v_state = '00000'; UPDATE stock_movements SET quantity = 1 WHERE lot_id = v_egg;
  CALL sp_check_add('Stock movements cannot be edited', v_state = '45000');
  SET v_state = '00000'; DELETE FROM stock_movements WHERE lot_id = v_egg;
  CALL sp_check_add('Stock movements cannot be deleted', v_state = '45000');
  SET v_state = '00000'; INSERT INTO bom_items (bom_id, material_id, qty_per_batch) VALUES (902, 911, 1);
  CALL sp_check_add('BOM refuses a finished product as material', v_state = '45000');
  SET v_state = '00000'; UPDATE bom_items SET qty_per_batch = 9 WHERE bom_id = 901;
  CALL sp_check_add('A recipe already used cannot be edited', v_state = '45000');
  SET v_state = '00000'; INSERT INTO items (item_code, item_name, item_type, unit_id) VALUES ('T-X', 'No shelf life', 'FINISHED', 1);
  CALL sp_check_add('A finished product needs a shelf life', v_state <> '00000');
  SET v_state = '00000'; CALL sp_create_production(911, 10, CURDATE(), REPEAT('x', 300), 1, v_id);
  CALL sp_check_add('Text that is too long is refused, not cut', v_state = '22001');

  CALL sp_record_login('self-check', 0); CALL sp_record_login('self-check', 1);
  CALL sp_check_add('Sign-in tries are recorded, wrong and right',
    (SELECT GROUP_CONCAT(was_successful ORDER BY attempt_id) FROM login_attempts WHERE username = 'self-check') = '0,1');

  SELECT COUNT(*) INTO v_count FROM v_stock_mismatch;
  CALL sp_check_add('Stock balance matches the movement history', v_count = 0);
END$$

CREATE PROCEDURE sp_revision_check()
BEGIN
  DECLARE v_id, v_id2, v_prod, v_lot, v_old, v_new, v_item, v_user INT UNSIGNED;
  DECLARE v_deleted TINYINT;
  DECLARE v_state CHAR(5) DEFAULT '00000';
  DECLARE v_msg TEXT DEFAULT '';
  DECLARE v_count INT;
  DECLARE CONTINUE HANDLER FOR SQLEXCEPTION GET DIAGNOSTICS CONDITION 1 v_state = RETURNED_SQLSTATE, v_msg = MESSAGE_TEXT;

  -- ---------- Customer orders ----------
  SET v_state = '00000'; CALL sp_create_order('Test customer', '', 911, 10, CURDATE(), NULL, 1, v_id);
  CALL sp_check_add('Order for a product without a price: refused', v_state = '45000' AND v_msg LIKE '%no price%');
  UPDATE items SET unit_price = 12.50 WHERE item_id = 911;
  SET v_state = '00000'; CALL sp_create_order('  ', '', 911, 10, CURDATE(), NULL, 1, v_id);
  CALL sp_check_add('Order without a customer: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_create_order('Test customer', '', 911, 1.5, CURDATE(), NULL, 1, v_id);
  CALL sp_check_add('Order for 1.5 pieces: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_create_order('Test customer', '', 911, 10, CURDATE() - INTERVAL 1 DAY, NULL, 1, v_id);
  CALL sp_check_add('Order due in the past: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_create_order('Test customer', '1', 911, 40, CURDATE(), NULL, 1, v_id); CALL sp_create_order('Test customer', '1', 911, 5, CURDATE(), NULL, 1, v_id2);
  CALL sp_check_add('Two orders of one customer: the customer is saved once', v_state = '00000'
    AND (SELECT COUNT(*) FROM customers WHERE full_name = 'Test customer') = 1);
  UPDATE items SET unit_price = 99 WHERE item_id = 911;
  CALL sp_check_add('A new price does not change an old order', (SELECT unit_price = 12.5 AND total = 500 FROM v_customer_orders WHERE order_id = v_id));
  SET v_state = '00000'; CALL sp_complete_order(v_id, 1);
  CALL sp_check_add('A pending order cannot be completed', v_state = '45000');

  -- 30 are on hand (7 received, 23 baked), and one more lot that is expired
  SET v_state = '00000'; CALL sp_create_order_production(v_id, 10, CURDATE(), NULL, 1, v_prod);
  CALL sp_check_add('Production for an order: linked, and the order is confirmed', v_state = '00000'
    AND (SELECT type_code = 'ORDER' AND order_id = v_id FROM v_production_types WHERE production_id = v_prod)
    AND (SELECT status_code = 'CONFIRMED' AND production_id = v_prod AND can_produce = 0 FROM v_customer_orders WHERE order_id = v_id));
  SET v_state = '00000'; CALL sp_create_order_production(v_id, 10, CURDATE(), NULL, 1, v_item);
  CALL sp_check_add('A second open production for the same order: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_cancel_order(v_id, 'Self-check', 1);
  CALL sp_check_add('Cancel an order while its production is open: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_complete_order(v_id, 1);
  CALL sp_check_add('Complete an order while its production is open: refused', v_state = '45000');
  CALL sp_start_production(v_prod, 1); CALL sp_record_output(v_prod, 9, 1, 1); CALL sp_complete_production(v_prod, 1);
  SET TIMESTAMP = UNIX_TIMESTAMP() - 5 * 86400;
  CALL sp_receive_stock(911, 'ADJUST_IN', 50, CURDATE() + INTERVAL 1 DAY, NULL, 1, v_old);
  SET TIMESTAMP = DEFAULT;
  SET v_state = '00000', v_msg = ''; CALL sp_complete_order(v_id, 1);
  CALL sp_check_add('Not enough finished products: refused, expired stock does not count',
    v_state = '45000' AND v_msg = 'Not enough finished products: need 40, available 39.');
  CALL sp_check_add('The order can be produced again when the first bake was too small',
    (SELECT can_produce = 1 FROM v_customer_orders WHERE order_id = v_id));
  CALL sp_receive_stock(911, 'ADJUST_IN', 6, CURDATE() + INTERVAL 30 DAY, NULL, 1, v_new);
  SET v_state = '00000'; CALL sp_complete_order(v_id, 1);
  CALL sp_check_add('Complete an order: stock out by expiry date, order closed', v_state = '00000'
    AND (SELECT status_code FROM v_customer_orders WHERE order_id = v_id) = 'COMPLETED'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_new) = 5 AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_old) = 50
    AND (SELECT SUM(quantity) FROM stock_movements WHERE movement_type_id = 7 AND remarks = CONCAT('Order ORD-', LPAD(v_id, 6, '0'))) = 40);
  SELECT COUNT(*) INTO v_count FROM stock_movements;
  SET v_state = '00000'; CALL sp_complete_order(v_id, 1);
  CALL sp_check_add('Complete an order twice: refused, stock unchanged', v_state = '45000' AND v_count = (SELECT COUNT(*) FROM stock_movements));
  SET v_state = '00000'; CALL sp_cancel_order(v_id2, ' ', 1);
  CALL sp_check_add('Cancel an order without a reason: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_cancel_order(v_id2, 'Self-check', 1);
  CALL sp_check_add('Cancel an order with a reason', v_state = '00000' AND (SELECT cancel_reason FROM v_customer_orders WHERE order_id = v_id2) = 'Self-check');

  -- ---------- Ingredients and products ----------
  SELECT MAX(CAST(SUBSTRING(item_code, 4) AS UNSIGNED)) INTO v_count FROM items WHERE item_code LIKE 'RM-%';
  SET v_state = '00000'; CALL sp_save_item(NULL, 'RAW', 'Self-check cocoa', 2, 1.5, NULL, NULL, 1, v_item);
  CALL sp_check_add('Add an ingredient: it gets the next code', v_state = '00000'
    AND (SELECT item_code FROM items WHERE item_id = v_item) = CONCAT('RM-', LPAD(v_count + 1, 3, '0')));
  SET v_state = '00000'; CALL sp_save_item(NULL, 'RAW', 'Self-check cocoa', 2, 1, NULL, NULL, 1, v_id);
  CALL sp_check_add('Add the same name twice: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_item(NULL, 'FINISHED', 'Self-check cake', 1, 0, 3, 0, 1, v_id);
  CALL sp_check_add('Add a product with price 0: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_item(NULL, 'FINISHED', 'Self-check bread by weight', 2, 0, 3, 10, 1, v_id);
  CALL sp_check_add('A finished product counted in kilograms: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_item(901, 'RAW', 'Test flour', 1, 0, NULL, NULL, 1, v_id);
  CALL sp_check_add('Change the unit of an ingredient with stock: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_remove_item(901, 1, v_deleted);
  CALL sp_check_add('Remove an ingredient that still has stock: refused', v_state = '45000');
  SET v_state = '00000', v_msg = ''; CALL sp_remove_item(906, 1, v_deleted);
  CALL sp_check_add('Remove an ingredient that is in a recipe: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_remove_item(v_item, 1, v_deleted);
  CALL sp_check_add('Remove an ingredient that was never used: deleted', v_state = '00000' AND v_deleted = 1 AND NOT EXISTS (SELECT 1 FROM items WHERE item_id = v_item));
  SET v_state = '00000'; CALL sp_remove_item(916, 1, v_deleted);
  CALL sp_check_add('Remove a product with history: kept, but out of use', v_state = '00000' AND v_deleted = 0 AND (SELECT is_active FROM items WHERE item_id = 916) = 0);
  SET v_state = '00000'; CALL sp_use_item_again(916, 1);
  CALL sp_check_add('Put a product back in use', v_state = '00000' AND (SELECT is_active FROM items WHERE item_id = 916) = 1);

  -- ---------- Settings ----------
  SET v_state = '00000'; CALL sp_save_user(NULL, 'selfcheck', 'Self Check', 2, 1, REPEAT('x', 60), 1, v_user);
  CALL sp_check_add('Add a user', v_state = '00000' AND EXISTS (SELECT 1 FROM users WHERE user_id = v_user AND username = 'selfcheck'));
  SET v_state = '00000'; CALL sp_save_user(NULL, 'SelfCheck', 'Somebody', 2, 1, REPEAT('x', 60), 1, v_id);
  CALL sp_check_add('Add a username that is taken: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_user(v_user, 'selfcheck', 'Self Checked', 3, 1, NULL, 1, v_id);
  CALL sp_check_add('Change a user without a new password: the password stays', v_state = '00000'
    AND (SELECT password_hash = REPEAT('x', 60) AND role_id = 3 FROM users WHERE user_id = v_user));
  SET v_state = '00000'; CALL sp_save_user(1, 'admin', 'System Administrator', 1, 0, NULL, 1, v_id);
  CALL sp_check_add('Switch off your own account: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_user(1, 'admin', 'System Administrator', 2, 1, NULL, 1, v_id);
  CALL sp_check_add('Change your own role: refused', v_state = '45000' AND v_msg = 'You cannot change your own role.');
  SET v_state = '00000'; CALL sp_save_user(1, 'admin', 'System Administrator', 2, 1, NULL, 2, v_id);
  CALL sp_check_add('Take the role from the last administrator: refused', v_state = '45000' AND (SELECT role_id FROM users WHERE user_id = 1) = 1);
  SET v_state = '00000'; CALL sp_save_company('  ', '', '', '', 1);
  CALL sp_check_add('Company without a name: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_save_company('Test shop', 'Street 1', '123', 'a@b.c', 1);
  CALL sp_check_add('Save the company information', v_state = '00000' AND (SELECT shop_name FROM company_info) = 'Test shop');
  CALL sp_check_add('The system log shows sign-ins, productions, orders, stock and settings',
    (SELECT COUNT(DISTINCT kind) FROM v_system_log) = 5 AND (SELECT COUNT(*) = COUNT(DISTINCT log_key) FROM v_system_log));

  CALL sp_check_add('Revision: stock balance still matches the movement history', (SELECT COUNT(*) FROM v_stock_mismatch) = 0);
END$$

CREATE PROCEDURE sp_stock_check()
BEGIN
  DECLARE v_old, v_soon, v_never, v_lot, v_item, v_order INT UNSIGNED;
  DECLARE v_state CHAR(5) DEFAULT '00000';
  DECLARE v_msg TEXT DEFAULT '';
  DECLARE v_count INT;
  DECLARE v_real_now DOUBLE DEFAULT UNIX_TIMESTAMP();
  DECLARE CONTINUE HANDLER FOR SQLEXCEPTION GET DIAGNOSTICS CONDITION 1 v_state = RETURNED_SQLSTATE, v_msg = MESSAGE_TEXT;

  -- An ingredient with 2 expired, 3 that expire soon and 5 that do not expire
  CALL sp_save_item(NULL, 'RAW', 'Self-check stock', 2, 1, NULL, NULL, 1, v_item);
  SET TIMESTAMP = v_real_now - 5 * 86400;
  CALL sp_receive_stock(v_item, 'PURCHASE_IN', 2, CURDATE() + INTERVAL 1 DAY, NULL, 1, v_old);
  SET TIMESTAMP = v_real_now;
  CALL sp_receive_stock(v_item, 'PURCHASE_IN', 5, NULL, NULL, 1, v_never);
  CALL sp_receive_stock(v_item, 'PURCHASE_IN', 3, CURDATE() + INTERVAL 5 DAY, NULL, 1, v_soon);

  -- ---------- Stock out ----------
  SET v_state = '00000'; CALL sp_stock_out(v_item, 1, '  ', 2);
  CALL sp_check_add('Stock out without a reason: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_stock_out(v_item, 0, 'Wet', 2);
  CALL sp_check_add('Stock out of 0: refused', v_state = '45000');
  SET v_state = '00000', v_msg = ''; CALL sp_stock_out(v_item, 10.5, 'Wet', 2);
  CALL sp_check_add('Stock out of more than there is: refused, says how much', v_state = '45000' AND v_msg = 'Only 10 on hand. Type that or less.');
  SET v_state = '00000'; CALL sp_stock_out(v_item, 2.5, 'Wet', 2);
  CALL sp_check_add('Stock out: the expired lot goes first, then what expires next', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_old) = 0 AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_soon) = 2.5
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_never) = 5);
  CALL sp_check_add('Stock out: the movements show who and why',
    (SELECT COUNT(*) = 2 AND SUM(m.quantity) = 2.5 FROM stock_movements m JOIN stock_lots l ON l.lot_id = m.lot_id
      WHERE l.item_id = v_item AND m.movement_type_id = 8 AND m.moved_by = 2 AND m.remarks = 'Wet'));

  -- ---------- Correct count ----------
  SET v_state = '00000'; CALL sp_correct_count(v_item, 7.5, 8, ' ', 2);
  CALL sp_check_add('Correct the count without a reason: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_correct_count(v_item, 7.5, -1, 'Counted', 2);
  CALL sp_check_add('Correct the count to less than zero: refused', v_state = '45000');
  SET v_state = '00000'; CALL sp_correct_count(v_item, 7.5, 7.5, 'Counted', 2);
  CALL sp_check_add('Correct the count to the same number: refused', v_state = '45000');
  SET v_state = '00000', v_msg = ''; CALL sp_correct_count(v_item, 10, 8, 'Counted', 2);
  CALL sp_check_add('Correct a count that is old by now: refused', v_state = '45000' AND v_msg LIKE 'The stock changed%');
  SET v_state = '00000'; CALL sp_correct_count(v_item, 7.5, 8, 'Counted', 2);
  CALL sp_check_add('Counted more: added to the good lot that expires first', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_soon) = 3
    AND (SELECT COUNT(*) FROM stock_movements WHERE lot_id = v_soon AND movement_type_id = 5 AND quantity = 0.5 AND moved_by = 2 AND remarks = 'Counted') = 1);
  SET v_state = '00000'; CALL sp_correct_count(v_item, 8, 4, 'Counted', 2);
  CALL sp_check_add('Counted less: taken out over two lots', v_state = '00000'
    AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_soon) = 0 AND (SELECT qty_on_hand FROM stock_lots WHERE lot_id = v_never) = 4);
  SET v_state = '00000'; CALL sp_correct_count(v_item, 4, 0, 'Counted', 2);
  CALL sp_check_add('Counted nothing: the stock is zero', v_state = '00000' AND (SELECT qty_on_hand FROM v_item_stock WHERE item_id = v_item) = 0);
  SET v_state = '00000', v_msg = ''; CALL sp_correct_count(v_item, 0, 5, 'Counted', 2);
  CALL sp_check_add('Counted more when nothing is left: refused, asks for Stock in', v_state = '45000' AND v_msg LIKE '%Use Stock in%');
  SET v_count = (SELECT COUNT(*) FROM stock_movements), v_lot = (SELECT qty_on_hand FROM v_item_stock WHERE item_id = 902);
  SET v_state = '00000'; CALL sp_correct_count(902, v_lot, v_lot - 0.5, 'Counted', 2);
  CALL sp_check_add('Correct the count to half an egg: refused, nothing changed', v_state = '45000' AND v_count = (SELECT COUNT(*) FROM stock_movements));

  -- ---------- A product that is not in use ----------
  UPDATE items SET unit_price = 1 WHERE item_id = 914;
  CALL sp_create_order('Test customer', '1', 914, 500, CURDATE(), NULL, 1, v_order);
  SET v_count = (SELECT can_produce FROM v_customer_orders WHERE order_id = v_order);
  UPDATE items SET is_active = 0 WHERE item_id = 914;
  CALL sp_check_add('An order for a product that is not in use cannot be produced', v_count = 1 AND (SELECT can_produce FROM v_customer_orders WHERE order_id = v_order) = 0);
  SET v_state = '00000'; CALL sp_stock_out(914, 1, 'Not sold any more', 1);
  CALL sp_check_add('What is left of a product that is not in use can be taken out', v_state = '00000');

  -- ---------- The client's products ----------
  CALL sp_check_add('Client products: 31 in use, each with a price, a photo, a shelf life and a recipe',
    (SELECT COUNT(*) = 31 AND SUM(i.unit_price > 0 AND i.image_file LIKE '%.jpg' AND i.shelf_life_days > 0
        AND EXISTS (SELECT 1 FROM boms b JOIN bom_items x ON x.bom_id = b.bom_id WHERE b.product_id = i.item_id AND b.is_active = 1)) = 31
       FROM items i WHERE i.item_type = 'FINISHED' AND i.is_active = 1 AND i.item_code LIKE 'FG-%'));
  CALL sp_check_add('Client products: the five samples are out of use, their records are kept',
    (SELECT COUNT(*) FROM items WHERE item_code IN ('FG-001','FG-002','FG-003','FG-005','FG-006') AND is_active = 0) = 5
    AND (SELECT COUNT(*) FROM production_orders p JOIN items i ON i.item_id = p.product_id WHERE i.item_code = 'FG-001') > 0);

  CALL sp_check_add('Client products: the shop has its own name',
    EXISTS (SELECT 1 FROM activity_log WHERE action = 'Changed company information' AND detail = 'Test shop') AND @shop_before = 'CJTEN''S Bakeshop');

  CALL sp_check_add('Stock management: stock balance still matches the movement history', (SELECT COUNT(*) FROM v_stock_mismatch) = 0);
END$$
DELIMITER ;
SET @shop_before = (SELECT shop_name FROM company_info WHERE company_id = 1);
CALL sp_self_check();
SET TIMESTAMP = DEFAULT;
CALL sp_revision_check();
SET TIMESTAMP = DEFAULT;
CALL sp_stock_check();
SET TIMESTAMP = DEFAULT;
DROP PROCEDURE sp_self_check;
DROP PROCEDURE sp_revision_check;
DROP PROCEDURE sp_stock_check;
SELECT test, result FROM check_results ORDER BY no;
