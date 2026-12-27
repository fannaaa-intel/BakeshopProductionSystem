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
