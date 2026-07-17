-- InventoryWeb one-time database setup
-- Target: MySQL 8.4
--
-- Run on a fresh MySQL instance with an administrative account:
--   mysql -u root -p < database-setup.sql
--
-- The application defaults to DB_NAME=inventorywebdb. If deployment uses a
-- different DB_NAME, change the database identifier in the next two statements.
-- This is a fresh-install script, not a migration for an existing drifted schema.

CREATE DATABASE IF NOT EXISTS `inventorywebdb`
  CHARACTER SET utf8mb4
  COLLATE utf8mb4_0900_ai_ci;

USE `inventorywebdb`;

SET NAMES utf8mb4;

-- -----------------------------------------------------------------------------
-- Reference and location data
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `status` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `status` VARCHAR(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_status_name` (`status`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `bstatus` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `sts` VARCHAR(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_bstatus_name` (`sts`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `from` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `source` VARCHAR(255) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_from_source` (`source`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `building` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  -- Compatibility alias used by DashboardController.GetFullInventory.
  `building_name` VARCHAR(255) GENERATED ALWAYS AS (`name`) VIRTUAL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_building_name` (`name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `room` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(255) NOT NULL,
  -- Compatibility alias used by DashboardController.GetFullInventory.
  `room_name` VARCHAR(255) GENERATED ALWAYS AS (`name`) VIRTUAL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_room_name` (`name`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `yands` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `yearandsection` VARCHAR(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_yands_value` (`yearandsection`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `type_peri` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `type` VARCHAR(64) NOT NULL,
  `display_name` VARCHAR(255) NOT NULL,
  `iscoretype` TINYINT(1) NOT NULL DEFAULT 0,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_type_peri_type` (`type`),
  CONSTRAINT `chk_type_peri_iscoretype` CHECK (`iscoretype` IN (0, 1))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `loc` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `buildingid` INT NOT NULL,
  `roomid` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_loc_building_room` (`buildingid`, `roomid`),
  KEY `ix_loc_room` (`roomid`),
  CONSTRAINT `fk_loc_building`
    FOREIGN KEY (`buildingid`) REFERENCES `building` (`id`)
    ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_loc_room`
    FOREIGN KEY (`roomid`) REFERENCES `room` (`id`)
    ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `activity_log` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `description` TEXT NOT NULL,
  `action` VARCHAR(50) NOT NULL,
  `time` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `ix_activity_log_time` (`time`),
  KEY `ix_activity_log_action` (`action`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Physical inventory tables
-- All core and dynamically cloned asset tables use this column convention.
-- serial_number is a read-only compatibility alias for one legacy dashboard query.
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `avrs` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_avrs_tag` (`tag`),
  KEY `ix_avrs_status` (`status_id`),
  KEY `ix_avrs_loc` (`locid`),
  KEY `ix_avrs_from` (`from`),
  CONSTRAINT `fk_avrs_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_avrs_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_avrs_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `hdmi` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_hdmi_tag` (`tag`),
  KEY `ix_hdmi_status` (`status_id`),
  KEY `ix_hdmi_loc` (`locid`),
  KEY `ix_hdmi_from` (`from`),
  CONSTRAINT `fk_hdmi_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_hdmi_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_hdmi_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `keyboard` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_keyboard_tag` (`tag`),
  KEY `ix_keyboard_status` (`status_id`),
  KEY `ix_keyboard_loc` (`locid`),
  KEY `ix_keyboard_from` (`from`),
  CONSTRAINT `fk_keyboard_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_keyboard_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_keyboard_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `lan` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_lan_tag` (`tag`),
  KEY `ix_lan_status` (`status_id`),
  KEY `ix_lan_loc` (`locid`),
  KEY `ix_lan_from` (`from`),
  CONSTRAINT `fk_lan_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_lan_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_lan_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `monitor` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_monitor_tag` (`tag`),
  KEY `ix_monitor_status` (`status_id`),
  KEY `ix_monitor_loc` (`locid`),
  KEY `ix_monitor_from` (`from`),
  CONSTRAINT `fk_monitor_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_monitor_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_monitor_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `mouse` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_mouse_tag` (`tag`),
  KEY `ix_mouse_status` (`status_id`),
  KEY `ix_mouse_loc` (`locid`),
  KEY `ix_mouse_from` (`from`),
  CONSTRAINT `fk_mouse_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_mouse_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_mouse_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `powercord` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_powercord_tag` (`tag`),
  KEY `ix_powercord_status` (`status_id`),
  KEY `ix_powercord_loc` (`locid`),
  KEY `ix_powercord_from` (`from`),
  CONSTRAINT `fk_powercord_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_powercord_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_powercord_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `powercordcpu` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_powercordcpu_tag` (`tag`),
  KEY `ix_powercordcpu_status` (`status_id`),
  KEY `ix_powercordcpu_loc` (`locid`),
  KEY `ix_powercordcpu_from` (`from`),
  CONSTRAINT `fk_powercordcpu_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_powercordcpu_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_powercordcpu_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `sysunit` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_sysunit_tag` (`tag`),
  KEY `ix_sysunit_status` (`status_id`),
  KEY `ix_sysunit_loc` (`locid`),
  KEY `ix_sysunit_from` (`from`),
  CONSTRAINT `fk_sysunit_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_sysunit_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_sysunit_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- ImportController clones this table for new inventory-only categories.
CREATE TABLE IF NOT EXISTS `template_new_assets` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `serialno` VARCHAR(255) NULL,
  `serial_number` VARCHAR(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_template_new_assets_tag` (`tag`),
  KEY `ix_template_new_assets_status` (`status_id`),
  KEY `ix_template_new_assets_loc` (`locid`),
  KEY `ix_template_new_assets_from` (`from`),
  CONSTRAINT `fk_template_new_assets_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_template_new_assets_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_template_new_assets_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Unit composition
-- Slot columns are unique tokens referenced by the u{type} mapping tables.
-- They intentionally do not reference the physical asset tables directly.
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `units` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NOT NULL,
  `status_id` INT NULL DEFAULT 2,
  `locid` INT NULL,
  `from` INT NULL,
  `sysunit_id` INT NULL,
  `monitor_id` INT NULL,
  `keyboard_id` INT NULL,
  `mouse_id` INT NULL,
  `avrs_id` INT NULL,
  `lan_id` INT NULL,
  `hdmi_id` INT NULL,
  `powercord_id` INT NULL,
  `powercordcpu_id` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_units_tag` (`tag`),
  UNIQUE KEY `uq_units_sysunit_slot` (`sysunit_id`),
  UNIQUE KEY `uq_units_monitor_slot` (`monitor_id`),
  UNIQUE KEY `uq_units_keyboard_slot` (`keyboard_id`),
  UNIQUE KEY `uq_units_mouse_slot` (`mouse_id`),
  UNIQUE KEY `uq_units_avrs_slot` (`avrs_id`),
  UNIQUE KEY `uq_units_lan_slot` (`lan_id`),
  UNIQUE KEY `uq_units_hdmi_slot` (`hdmi_id`),
  UNIQUE KEY `uq_units_powercord_slot` (`powercord_id`),
  UNIQUE KEY `uq_units_powercordcpu_slot` (`powercordcpu_id`),
  KEY `ix_units_status` (`status_id`),
  KEY `ix_units_loc` (`locid`),
  KEY `ix_units_from` (`from`),
  CONSTRAINT `fk_units_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_units_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON UPDATE CASCADE ON DELETE SET NULL,
  CONSTRAINT `fk_units_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `usysunit` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_usysunit_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_usysunit_item` (`item_id`),
  CONSTRAINT `fk_usysunit_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`sysunit_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_usysunit_item` FOREIGN KEY (`item_id`) REFERENCES `sysunit` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `umonitor` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_umonitor_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_umonitor_item` (`item_id`),
  CONSTRAINT `fk_umonitor_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`monitor_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_umonitor_item` FOREIGN KEY (`item_id`) REFERENCES `monitor` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ukeyboard` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ukeyboard_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_ukeyboard_item` (`item_id`),
  CONSTRAINT `fk_ukeyboard_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`keyboard_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_ukeyboard_item` FOREIGN KEY (`item_id`) REFERENCES `keyboard` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `umouse` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_umouse_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_umouse_item` (`item_id`),
  CONSTRAINT `fk_umouse_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`mouse_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_umouse_item` FOREIGN KEY (`item_id`) REFERENCES `mouse` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `uavrs` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_uavrs_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_uavrs_item` (`item_id`),
  CONSTRAINT `fk_uavrs_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`avrs_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_uavrs_item` FOREIGN KEY (`item_id`) REFERENCES `avrs` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `ulan` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ulan_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_ulan_item` (`item_id`),
  CONSTRAINT `fk_ulan_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`lan_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_ulan_item` FOREIGN KEY (`item_id`) REFERENCES `lan` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `uhdmi` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_uhdmi_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_uhdmi_item` (`item_id`),
  CONSTRAINT `fk_uhdmi_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`hdmi_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_uhdmi_item` FOREIGN KEY (`item_id`) REFERENCES `hdmi` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `upowercord` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_upowercord_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_upowercord_item` (`item_id`),
  CONSTRAINT `fk_upowercord_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`powercord_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_upowercord_item` FOREIGN KEY (`item_id`) REFERENCES `powercord` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `upowercordcpu` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `item_id` INT NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_upowercordcpu_record_item` (`record_id`, `item_id`),
  UNIQUE KEY `uq_upowercordcpu_item` (`item_id`),
  CONSTRAINT `fk_upowercordcpu_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`powercordcpu_id`) ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `fk_upowercordcpu_item` FOREIGN KEY (`item_id`) REFERENCES `powercordcpu` (`id`) ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Users and notifications
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `studentinfo` (
  `studentid` INT NOT NULL,
  `studentfname` VARCHAR(255) NOT NULL,
  `studentlname` VARCHAR(255) NOT NULL,
  `studentmname` VARCHAR(255) NULL,
  `mobilenum` VARCHAR(20) NULL,
  `email` VARCHAR(255) NOT NULL,
  `yearandsection` INT NULL,
  PRIMARY KEY (`studentid`),
  UNIQUE KEY `uq_studentinfo_email` (`email`),
  KEY `ix_studentinfo_yearandsection` (`yearandsection`),
  CONSTRAINT `fk_studentinfo_yearandsection`
    FOREIGN KEY (`yearandsection`) REFERENCES `yands` (`id`)
    ON UPDATE CASCADE ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `accounts` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `userid` INT NOT NULL,
  `password` VARCHAR(255) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_accounts_userid` (`userid`),
  CONSTRAINT `fk_accounts_student`
    FOREIGN KEY (`userid`) REFERENCES `studentinfo` (`studentid`)
    ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `notifications` (
  `id` INT UNSIGNED NOT NULL AUTO_INCREMENT,
  `studentid` INT NOT NULL,
  `notif` VARCHAR(500) NOT NULL,
  `read` TINYINT(1) NOT NULL DEFAULT 0,
  `date` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `ix_notifications_student_read_date` (`studentid`, `read`, `date`),
  CONSTRAINT `fk_notifications_student`
    FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`)
    ON UPDATE CASCADE ON DELETE CASCADE,
  CONSTRAINT `chk_notifications_read` CHECK (`read` IN (0, 1))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Borrowing, records, and defect tracking
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `borrowlist` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `name` VARCHAR(64) NOT NULL,
  `display_name` VARCHAR(255) NOT NULL,
  `quantity` INT NOT NULL DEFAULT 0,
  `availability` TINYINT(1) NOT NULL DEFAULT 0,
  `pic` LONGBLOB NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_borrowlist_name` (`name`),
  CONSTRAINT `chk_borrowlist_quantity` CHECK (`quantity` >= 0),
  CONSTRAINT `chk_borrowlist_availability` CHECK (`availability` IN (0, 1))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `borrow` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `studentid` INT NOT NULL,
  `item_id` INT NOT NULL,
  `quantity` INT NOT NULL,
  `borrowstatus` INT NOT NULL DEFAULT 3,
  `datecreated` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `duedate` TIMESTAMP NULL DEFAULT NULL,
  -- Compatibility field used temporarily by BorrowActionController.
  -- It cannot have an FK because approval first stores the borrow ID here.
  `record_id` INT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_borrow_student` (`studentid`),
  KEY `ix_borrow_item` (`item_id`),
  KEY `ix_borrow_status` (`borrowstatus`),
  KEY `ix_borrow_record_compat` (`record_id`),
  KEY `ix_borrow_due_status` (`borrowstatus`, `duedate`),
  CONSTRAINT `fk_borrow_student` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_borrow_item` FOREIGN KEY (`item_id`) REFERENCES `borrowlist` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `fk_borrow_status` FOREIGN KEY (`borrowstatus`) REFERENCES `bstatus` (`id`) ON UPDATE CASCADE ON DELETE RESTRICT,
  CONSTRAINT `chk_borrow_quantity` CHECK (`quantity` > 0)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `record` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `borrowid` INT NOT NULL,
  `dateissued` TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `datereturned` TIMESTAMP NULL DEFAULT NULL,
  `releasedby` VARCHAR(255) NULL,
  -- Compatibility field mapped by the current EF model but not used by workflows.
  `borrowitem` INT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_record_borrow` (`borrowid`),
  KEY `ix_record_borrowitem_compat` (`borrowitem`),
  CONSTRAINT `fk_record_borrow`
    FOREIGN KEY (`borrowid`) REFERENCES `borrow` (`id`)
    ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `record_items` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `record_id` INT NOT NULL,
  `table_name` VARCHAR(64) NOT NULL,
  `item_id` INT NOT NULL,
  `tag` VARCHAR(255) NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_record_items_record_table_item` (`record_id`, `table_name`, `item_id`),
  KEY `ix_record_items_table_item` (`table_name`, `item_id`),
  CONSTRAINT `fk_record_items_record`
    FOREIGN KEY (`record_id`) REFERENCES `record` (`id`)
    ON UPDATE CASCADE ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

CREATE TABLE IF NOT EXISTS `defective_info` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `date` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `text` TEXT NOT NULL,
  `type` VARCHAR(64) NOT NULL,
  `itemid` INT NOT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_defective_info_item` (`type`, `itemid`, `date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Import staging and EF compatibility table
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS `import` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `tag` VARCHAR(255) NULL,
  `type` VARCHAR(255) NULL,
  `serial_no` VARCHAR(255) NULL,
  `status` VARCHAR(255) NULL,
  `building` VARCHAR(255) NULL,
  `room` VARCHAR(255) NULL,
  `from` VARCHAR(255) NULL,
  PRIMARY KEY (`id`),
  KEY `ix_import_type` (`type`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- The current DbContext maps this table even though no controller presently uses it.
CREATE TABLE IF NOT EXISTS `report` (
  `id` INT NOT NULL AUTO_INCREMENT,
  `room` INT NULL,
  `unit` INT NULL,
  `keyboard` INT NULL,
  `monitor` INT NULL,
  `avr` INT NULL,
  `mouse` INT NULL,
  `router` INT NULL,
  `camera` INT NULL,
  `switch` INT NULL,
  `speaker` INT NULL,
  `powersupply` INT NULL,
  `powercord` INT NULL,
  `cpufans` INT NULL,
  `nuc_or_intel` INT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;

-- -----------------------------------------------------------------------------
-- Required default data
-- -----------------------------------------------------------------------------

INSERT INTO `status` (`id`, `status`) VALUES
  (1, 'Active'),
  (2, 'Inactive'),
  (3, 'Defect'),
  (4, 'Borrowed'),
  (6, 'Lost')
ON DUPLICATE KEY UPDATE `status` = VALUES(`status`);

INSERT INTO `bstatus` (`id`, `sts`) VALUES
  (1, 'Borrowed'),
  (2, 'Returned'),
  (3, 'Reserved'),
  (4, 'ReturnPending'),
  (5, 'RequestPending'),
  (6, 'ToBeClaimed'),
  (7, 'Lost'),
  (8, 'Resolved'),
  (9, 'Damaged')
ON DUPLICATE KEY UPDATE `sts` = VALUES(`sts`);

INSERT INTO `from` (`id`, `source`) VALUES
  (1, 'LGU'),
  (2, 'CTU')
ON DUPLICATE KEY UPDATE `source` = VALUES(`source`);

INSERT INTO `type_peri` (`type`, `display_name`, `iscoretype`) VALUES
  ('avrs', 'AVR', 1),
  ('hdmi', 'HDMI', 1),
  ('keyboard', 'Keyboard', 1),
  ('lan', 'LAN', 1),
  ('monitor', 'Monitor', 1),
  ('mouse', 'Mouse', 1),
  ('powercord', 'Powercord', 1),
  ('powercordcpu', 'PowercordCPU', 1),
  ('sysunit', 'Unit', 1)
ON DUPLICATE KEY UPDATE
  `display_name` = VALUES(`display_name`),
  `iscoretype` = VALUES(`iscoretype`);

-- BorrowController sends administrator notifications to studentid = -1.
-- No database password is seeded; administrator authentication stays in runtime config.
INSERT INTO `studentinfo`
  (`studentid`, `studentfname`, `studentlname`, `studentmname`, `mobilenum`, `email`, `yearandsection`)
VALUES
  (-1, 'System', 'Administrator', NULL, NULL, 'admin@inventoryweb.local', NULL)
ON DUPLICATE KEY UPDATE
  `studentfname` = VALUES(`studentfname`),
  `studentlname` = VALUES(`studentlname`);
