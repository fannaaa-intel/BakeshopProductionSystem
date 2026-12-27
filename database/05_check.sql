-- ============================================================
-- Self-check. Import after 01 to 04 on a DEVELOPMENT database:
-- it adds one small production (24 dinner rolls) and tests it.
-- Every row of the final result must say PASS.
-- ============================================================
USE bakeshop_db;
DROP PROCEDURE IF EXISTS sp_self_check;
DELIMITER $$
CREATE PROCEDURE sp_self_check()
BEGIN
  DECLARE v_id INT UNSIGNED;
  DECLARE v_err INT DEFAULT 0;
  DECLARE v_flour, v_roll, v_egg, v_flour2, v_roll2, v_egg2 DECIMAL(14,4);
  DECLARE CONTINUE HANDLER FOR SQLEXCEPTION SET v_err = 1;
  CREATE OR REPLACE TEMPORARY TABLE check_results (no INT AUTO_INCREMENT PRIMARY KEY, test VARCHAR(100), result CHAR(4));

  SELECT qty_on_hand INTO v_flour  FROM item_stock WHERE item_id = 1;
  SELECT qty_on_hand INTO v_roll FROM item_stock WHERE item_id = 10;
  SELECT qty_on_hand INTO v_egg FROM item_stock WHERE item_id = 5;

  CALL sp_create_production(10, 24, CURDATE(), 'Self-check', 1, v_id);
  INSERT INTO check_results (test, result) VALUES ('Create a production record', IF(v_err = 0 AND v_id IS NOT NULL, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_complete_production(v_id, 1);
  INSERT INTO check_results (test, result) VALUES ('Planned production cannot be completed', IF(v_err = 1, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_start_production(v_id, 1);
  INSERT INTO check_results (test, result) VALUES ('Start production', IF(v_err = 0, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_complete_production(v_id, 1);
  INSERT INTO check_results (test, result) VALUES ('Cannot complete with no output', IF(v_err = 1, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_record_output(v_id, 23, 1, 1);
  INSERT INTO check_results (test, result) VALUES ('Record 23 good and 1 rejected', IF(v_err = 0, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_complete_production(v_id, 1);
  SELECT qty_on_hand INTO v_flour2  FROM item_stock WHERE item_id = 1;
  SELECT qty_on_hand INTO v_roll2 FROM item_stock WHERE item_id = 10;
  SELECT qty_on_hand INTO v_egg2 FROM item_stock WHERE item_id = 5;
  INSERT INTO check_results (test, result) VALUES
    ('Complete production', IF(v_err = 0, 'PASS', 'FAIL')),
    ('Flour deducted for 24 made (half a batch, 1 kg)', IF(v_flour - v_flour2 = 1, 'PASS', 'FAIL')),
    ('Eggs deducted in whole pieces (2)', IF(v_egg - v_egg2 = 2, 'PASS', 'FAIL')),
    ('23 good rolls added to stock', IF(v_roll2 - v_roll = 23, 'PASS', 'FAIL'));

  SET v_err = 0; CALL sp_complete_production(v_id, 1);
  SELECT qty_on_hand INTO v_flour FROM item_stock WHERE item_id = 1;
  INSERT INTO check_results (test, result) VALUES ('Completing twice is refused, stock unchanged', IF(v_err = 1 AND v_flour = v_flour2, 'PASS', 'FAIL'));

  SET v_err = 0; INSERT INTO stock_movements (item_id, movement_type_id, quantity, moved_by) VALUES (1, 6, 99999999, 1);
  INSERT INTO check_results (test, result) VALUES ('Stock cannot go below zero', IF(v_err = 1, 'PASS', 'FAIL'));

  SET v_err = 0; INSERT INTO bom_items (bom_id, material_id, qty_per_batch) VALUES (1, 10, 1);
  INSERT INTO check_results (test, result) VALUES ('BOM refuses a finished product as material', IF(v_err = 1, 'PASS', 'FAIL'));

  INSERT INTO check_results (test, result)
  SELECT 'Stock balance matches the movement history', IF(COUNT(*) = 0, 'PASS', 'FAIL') FROM v_stock_mismatch;
  SELECT test, result FROM check_results ORDER BY no;
END$$
DELIMITER ;
CALL sp_self_check();
DROP PROCEDURE sp_self_check;
