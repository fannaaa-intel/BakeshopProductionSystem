-- ============================================================
-- Database login used by the VB.NET app.
-- It can read, and it can only write through the stored procedures.
-- Change the password here AND in src App.config before real use.
-- ============================================================
SET NAMES utf8mb4;  -- same text settings from phpMyAdmin or the command line
CREATE USER IF NOT EXISTS 'bakeshop_app'@'localhost' IDENTIFIED BY 'change_this_password';
GRANT SELECT, EXECUTE ON bakeshop_db.* TO 'bakeshop_app'@'localhost';
