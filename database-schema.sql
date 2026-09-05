-- MySQL dump 10.13  Distrib 8.4.11, for Linux (x86_64)
--
-- Host: localhost    Database: inventorywebdb
-- ------------------------------------------------------
-- Server version	8.4.11

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8mb4 */;
/*!40103 SET @OLD_TIME_ZONE=@@TIME_ZONE */;
/*!40103 SET TIME_ZONE='+00:00' */;
/*!40014 SET @OLD_UNIQUE_CHECKS=@@UNIQUE_CHECKS, UNIQUE_CHECKS=0 */;
/*!40014 SET @OLD_FOREIGN_KEY_CHECKS=@@FOREIGN_KEY_CHECKS, FOREIGN_KEY_CHECKS=0 */;
/*!40101 SET @OLD_SQL_MODE=@@SQL_MODE, SQL_MODE='NO_AUTO_VALUE_ON_ZERO' */;
/*!40111 SET @OLD_SQL_NOTES=@@SQL_NOTES, SQL_NOTES=0 */;

--
-- Table structure for table `accounts`
--

DROP TABLE IF EXISTS `accounts`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `accounts` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `userid` int NOT NULL,
  `password` varchar(255) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_accounts_userid` (`userid`),
  CONSTRAINT `fk_accounts_student` FOREIGN KEY (`userid`) REFERENCES `studentinfo` (`studentid`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `activity_log`
--

DROP TABLE IF EXISTS `activity_log`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `activity_log` (
  `id` int NOT NULL AUTO_INCREMENT,
  `description` text NOT NULL,
  `action` varchar(50) NOT NULL,
  `time` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `ix_activity_log_time` (`time`),
  KEY `ix_activity_log_action` (`action`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `avrs`
--

DROP TABLE IF EXISTS `avrs`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `avrs` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_avrs_tag` (`tag`),
  KEY `ix_avrs_status` (`status_id`),
  KEY `ix_avrs_loc` (`locid`),
  KEY `ix_avrs_from` (`from`),
  CONSTRAINT `fk_avrs_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_avrs_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_avrs_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `borrow`
--

DROP TABLE IF EXISTS `borrow`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `borrow` (
  `id` int NOT NULL AUTO_INCREMENT,
  `studentid` int NOT NULL,
  `item_id` int NOT NULL,
  `quantity` int NOT NULL,
  `borrowstatus` int NOT NULL DEFAULT '3',
  `datecreated` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `duedate` timestamp NULL DEFAULT NULL,
  `record_id` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_borrow_student` (`studentid`),
  KEY `ix_borrow_item` (`item_id`),
  KEY `ix_borrow_status` (`borrowstatus`),
  KEY `ix_borrow_record_compat` (`record_id`),
  KEY `ix_borrow_due_status` (`borrowstatus`,`duedate`),
  CONSTRAINT `fk_borrow_item` FOREIGN KEY (`item_id`) REFERENCES `borrowlist` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_borrow_status` FOREIGN KEY (`borrowstatus`) REFERENCES `bstatus` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_borrow_student` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `chk_borrow_quantity` CHECK ((`quantity` > 0))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `borrowlist`
--

DROP TABLE IF EXISTS `borrowlist`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `borrowlist` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(64) NOT NULL,
  `display_name` varchar(255) NOT NULL,
  `quantity` int NOT NULL DEFAULT '0',
  `availability` tinyint(1) NOT NULL DEFAULT '0',
  `pic` longblob,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_borrowlist_name` (`name`),
  CONSTRAINT `chk_borrowlist_availability` CHECK ((`availability` in (0,1))),
  CONSTRAINT `chk_borrowlist_quantity` CHECK ((`quantity` >= 0))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `bstatus`
--

DROP TABLE IF EXISTS `bstatus`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `bstatus` (
  `id` int NOT NULL AUTO_INCREMENT,
  `sts` varchar(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_bstatus_name` (`sts`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `building`
--

DROP TABLE IF EXISTS `building`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `building` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(255) NOT NULL,
  `building_name` varchar(255) GENERATED ALWAYS AS (`name`) VIRTUAL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_building_name` (`name`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `defective_info`
--

DROP TABLE IF EXISTS `defective_info`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `defective_info` (
  `id` int NOT NULL AUTO_INCREMENT,
  `date` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `text` text NOT NULL,
  `type` varchar(64) NOT NULL,
  `itemid` int NOT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_defective_info_item` (`type`,`itemid`,`date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `from`
--

DROP TABLE IF EXISTS `from`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `from` (
  `id` int NOT NULL AUTO_INCREMENT,
  `source` varchar(255) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_from_source` (`source`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `hdmi`
--

DROP TABLE IF EXISTS `hdmi`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `hdmi` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_hdmi_tag` (`tag`),
  KEY `ix_hdmi_status` (`status_id`),
  KEY `ix_hdmi_loc` (`locid`),
  KEY `ix_hdmi_from` (`from`),
  CONSTRAINT `fk_hdmi_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_hdmi_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_hdmi_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `import`
--

DROP TABLE IF EXISTS `import`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `import` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `type` varchar(255) DEFAULT NULL,
  `serial_no` varchar(255) DEFAULT NULL,
  `status` varchar(255) DEFAULT NULL,
  `building` varchar(255) DEFAULT NULL,
  `room` varchar(255) DEFAULT NULL,
  `from` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `ix_import_type` (`type`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `keyboard`
--

DROP TABLE IF EXISTS `keyboard`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `keyboard` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_keyboard_tag` (`tag`),
  KEY `ix_keyboard_status` (`status_id`),
  KEY `ix_keyboard_loc` (`locid`),
  KEY `ix_keyboard_from` (`from`),
  CONSTRAINT `fk_keyboard_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_keyboard_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_keyboard_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `lan`
--

DROP TABLE IF EXISTS `lan`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `lan` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_lan_tag` (`tag`),
  KEY `ix_lan_status` (`status_id`),
  KEY `ix_lan_loc` (`locid`),
  KEY `ix_lan_from` (`from`),
  CONSTRAINT `fk_lan_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_lan_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_lan_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `loc`
--

DROP TABLE IF EXISTS `loc`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `loc` (
  `id` int NOT NULL AUTO_INCREMENT,
  `buildingid` int NOT NULL,
  `roomid` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_loc_building_room` (`buildingid`,`roomid`),
  KEY `ix_loc_room` (`roomid`),
  CONSTRAINT `fk_loc_building` FOREIGN KEY (`buildingid`) REFERENCES `building` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE,
  CONSTRAINT `fk_loc_room` FOREIGN KEY (`roomid`) REFERENCES `room` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `monitor`
--

DROP TABLE IF EXISTS `monitor`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `monitor` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_monitor_tag` (`tag`),
  KEY `ix_monitor_status` (`status_id`),
  KEY `ix_monitor_loc` (`locid`),
  KEY `ix_monitor_from` (`from`),
  CONSTRAINT `fk_monitor_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_monitor_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_monitor_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `mouse`
--

DROP TABLE IF EXISTS `mouse`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `mouse` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_mouse_tag` (`tag`),
  KEY `ix_mouse_status` (`status_id`),
  KEY `ix_mouse_loc` (`locid`),
  KEY `ix_mouse_from` (`from`),
  CONSTRAINT `fk_mouse_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_mouse_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_mouse_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `notifications`
--

DROP TABLE IF EXISTS `notifications`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `notifications` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `studentid` int NOT NULL,
  `notif` varchar(500) NOT NULL,
  `read` tinyint(1) NOT NULL DEFAULT '0',
  `date` datetime NOT NULL DEFAULT CURRENT_TIMESTAMP,
  PRIMARY KEY (`id`),
  KEY `ix_notifications_student_read_date` (`studentid`,`read`,`date`),
  CONSTRAINT `fk_notifications_student` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `chk_notifications_read` CHECK ((`read` in (0,1)))
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `powercord`
--

DROP TABLE IF EXISTS `powercord`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `powercord` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_powercord_tag` (`tag`),
  KEY `ix_powercord_status` (`status_id`),
  KEY `ix_powercord_loc` (`locid`),
  KEY `ix_powercord_from` (`from`),
  CONSTRAINT `fk_powercord_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_powercord_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_powercord_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `powercordcpu`
--

DROP TABLE IF EXISTS `powercordcpu`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `powercordcpu` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_powercordcpu_tag` (`tag`),
  KEY `ix_powercordcpu_status` (`status_id`),
  KEY `ix_powercordcpu_loc` (`locid`),
  KEY `ix_powercordcpu_from` (`from`),
  CONSTRAINT `fk_powercordcpu_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_powercordcpu_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_powercordcpu_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `record`
--

DROP TABLE IF EXISTS `record`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `record` (
  `id` int NOT NULL AUTO_INCREMENT,
  `borrowid` int NOT NULL,
  `dateissued` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `datereturned` timestamp NULL DEFAULT NULL,
  `releasedby` varchar(255) DEFAULT NULL,
  `borrowitem` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_record_borrow` (`borrowid`),
  KEY `ix_record_borrowitem_compat` (`borrowitem`),
  CONSTRAINT `fk_record_borrow` FOREIGN KEY (`borrowid`) REFERENCES `borrow` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `record_items`
--

DROP TABLE IF EXISTS `record_items`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `record_items` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `table_name` varchar(64) NOT NULL,
  `item_id` int NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_record_items_record_table_item` (`record_id`,`table_name`,`item_id`),
  KEY `ix_record_items_table_item` (`table_name`,`item_id`),
  CONSTRAINT `fk_record_items_record` FOREIGN KEY (`record_id`) REFERENCES `record` (`id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `report`
--

DROP TABLE IF EXISTS `report`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `report` (
  `id` int NOT NULL AUTO_INCREMENT,
  `room` int DEFAULT NULL,
  `unit` int DEFAULT NULL,
  `keyboard` int DEFAULT NULL,
  `monitor` int DEFAULT NULL,
  `avr` int DEFAULT NULL,
  `mouse` int DEFAULT NULL,
  `router` int DEFAULT NULL,
  `camera` int DEFAULT NULL,
  `switch` int DEFAULT NULL,
  `speaker` int DEFAULT NULL,
  `powersupply` int DEFAULT NULL,
  `powercord` int DEFAULT NULL,
  `cpufans` int DEFAULT NULL,
  `nuc_or_intel` int DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `room`
--

DROP TABLE IF EXISTS `room`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `room` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(255) NOT NULL,
  `room_name` varchar(255) GENERATED ALWAYS AS (`name`) VIRTUAL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_room_name` (`name`)
) ENGINE=InnoDB AUTO_INCREMENT=2 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `status`
--

DROP TABLE IF EXISTS `status`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `status` (
  `id` int NOT NULL AUTO_INCREMENT,
  `status` varchar(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_status_name` (`status`)
) ENGINE=InnoDB AUTO_INCREMENT=7 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `studentinfo`
--

DROP TABLE IF EXISTS `studentinfo`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `studentinfo` (
  `studentid` int NOT NULL,
  `studentfname` varchar(255) NOT NULL,
  `studentlname` varchar(255) NOT NULL,
  `studentmname` varchar(255) DEFAULT NULL,
  `mobilenum` varchar(20) DEFAULT NULL,
  `email` varchar(255) NOT NULL,
  `yearandsection` int DEFAULT NULL,
  PRIMARY KEY (`studentid`),
  UNIQUE KEY `uq_studentinfo_email` (`email`),
  KEY `ix_studentinfo_yearandsection` (`yearandsection`),
  CONSTRAINT `fk_studentinfo_yearandsection` FOREIGN KEY (`yearandsection`) REFERENCES `yands` (`id`) ON DELETE SET NULL ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `sysunit`
--

DROP TABLE IF EXISTS `sysunit`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `sysunit` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_sysunit_tag` (`tag`),
  KEY `ix_sysunit_status` (`status_id`),
  KEY `ix_sysunit_loc` (`locid`),
  KEY `ix_sysunit_from` (`from`),
  CONSTRAINT `fk_sysunit_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_sysunit_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_sysunit_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `template_new_assets`
--

DROP TABLE IF EXISTS `template_new_assets`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `template_new_assets` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `serial_number` varchar(255) GENERATED ALWAYS AS (`serialno`) VIRTUAL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_template_new_assets_tag` (`tag`),
  KEY `ix_template_new_assets_status` (`status_id`),
  KEY `ix_template_new_assets_loc` (`locid`),
  KEY `ix_template_new_assets_from` (`from`),
  CONSTRAINT `fk_template_new_assets_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_template_new_assets_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_template_new_assets_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `type_peri`
--

DROP TABLE IF EXISTS `type_peri`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `type_peri` (
  `id` int NOT NULL AUTO_INCREMENT,
  `type` varchar(64) NOT NULL,
  `display_name` varchar(255) NOT NULL,
  `iscoretype` tinyint(1) NOT NULL DEFAULT '0',
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_type_peri_type` (`type`),
  CONSTRAINT `chk_type_peri_iscoretype` CHECK ((`iscoretype` in (0,1)))
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `uavrs`
--

DROP TABLE IF EXISTS `uavrs`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `uavrs` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_uavrs_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_uavrs_item` (`item_id`),
  CONSTRAINT `fk_uavrs_item` FOREIGN KEY (`item_id`) REFERENCES `avrs` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_uavrs_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`avrs_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `uhdmi`
--

DROP TABLE IF EXISTS `uhdmi`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `uhdmi` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_uhdmi_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_uhdmi_item` (`item_id`),
  CONSTRAINT `fk_uhdmi_item` FOREIGN KEY (`item_id`) REFERENCES `hdmi` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_uhdmi_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`hdmi_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `ukeyboard`
--

DROP TABLE IF EXISTS `ukeyboard`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `ukeyboard` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ukeyboard_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_ukeyboard_item` (`item_id`),
  CONSTRAINT `fk_ukeyboard_item` FOREIGN KEY (`item_id`) REFERENCES `keyboard` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_ukeyboard_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`keyboard_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `ulan`
--

DROP TABLE IF EXISTS `ulan`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `ulan` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_ulan_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_ulan_item` (`item_id`),
  CONSTRAINT `fk_ulan_item` FOREIGN KEY (`item_id`) REFERENCES `lan` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_ulan_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`lan_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `umonitor`
--

DROP TABLE IF EXISTS `umonitor`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `umonitor` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_umonitor_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_umonitor_item` (`item_id`),
  CONSTRAINT `fk_umonitor_item` FOREIGN KEY (`item_id`) REFERENCES `monitor` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_umonitor_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`monitor_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `umouse`
--

DROP TABLE IF EXISTS `umouse`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `umouse` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_umouse_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_umouse_item` (`item_id`),
  CONSTRAINT `fk_umouse_item` FOREIGN KEY (`item_id`) REFERENCES `mouse` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_umouse_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`mouse_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `units`
--

DROP TABLE IF EXISTS `units`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `units` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) NOT NULL,
  `status_id` int DEFAULT '2',
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  `sysunit_id` int DEFAULT NULL,
  `monitor_id` int DEFAULT NULL,
  `keyboard_id` int DEFAULT NULL,
  `mouse_id` int DEFAULT NULL,
  `avrs_id` int DEFAULT NULL,
  `lan_id` int DEFAULT NULL,
  `hdmi_id` int DEFAULT NULL,
  `powercord_id` int DEFAULT NULL,
  `powercordcpu_id` int DEFAULT NULL,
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
  CONSTRAINT `fk_units_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_units_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`) ON DELETE SET NULL ON UPDATE CASCADE,
  CONSTRAINT `fk_units_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`) ON DELETE RESTRICT ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `upowercord`
--

DROP TABLE IF EXISTS `upowercord`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `upowercord` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_upowercord_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_upowercord_item` (`item_id`),
  CONSTRAINT `fk_upowercord_item` FOREIGN KEY (`item_id`) REFERENCES `powercord` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_upowercord_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`powercord_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `upowercordcpu`
--

DROP TABLE IF EXISTS `upowercordcpu`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `upowercordcpu` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_upowercordcpu_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_upowercordcpu_item` (`item_id`),
  CONSTRAINT `fk_upowercordcpu_item` FOREIGN KEY (`item_id`) REFERENCES `powercordcpu` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_upowercordcpu_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`powercordcpu_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `usysunit`
--

DROP TABLE IF EXISTS `usysunit`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `usysunit` (
  `id` int NOT NULL AUTO_INCREMENT,
  `record_id` int NOT NULL,
  `item_id` int NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_usysunit_record_item` (`record_id`,`item_id`),
  UNIQUE KEY `uq_usysunit_item` (`item_id`),
  CONSTRAINT `fk_usysunit_item` FOREIGN KEY (`item_id`) REFERENCES `sysunit` (`id`) ON DELETE CASCADE ON UPDATE CASCADE,
  CONSTRAINT `fk_usysunit_unit_slot` FOREIGN KEY (`record_id`) REFERENCES `units` (`sysunit_id`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `yands`
--

DROP TABLE IF EXISTS `yands`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `yands` (
  `id` int NOT NULL AUTO_INCREMENT,
  `yearandsection` varchar(50) NOT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_yands_value` (`yearandsection`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;

-- Dump completed on 2026-09-05 11:27:43
