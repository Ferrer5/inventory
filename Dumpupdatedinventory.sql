-- MySQL dump 10.13  Distrib 8.0.43, for Win64 (x86_64)
--
-- Host: 127.0.0.1    Database: inventory
-- ------------------------------------------------------
-- Server version	8.0.43

/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!50503 SET NAMES utf8 */;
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
  `userid` int DEFAULT NULL,
  `password` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `accounts_ibfk_1` (`userid`),
  CONSTRAINT `accounts_ibfk_1` FOREIGN KEY (`userid`) REFERENCES `studentinfo` (`studentid`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `activity_log`
--

DROP TABLE IF EXISTS `activity_log`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `activity_log` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `description` longtext NOT NULL,
  `time` datetime DEFAULT NULL,
  `action` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=189 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `avrs`
--

DROP TABLE IF EXISTS `avrs`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `avrs` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `avrs_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `avrs_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `avrs_ibfk_4` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb3;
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
  `item_id` int DEFAULT NULL,
  `quantity` int DEFAULT NULL,
  `borrowstatus` int DEFAULT NULL,
  `datecreated` timestamp NOT NULL DEFAULT CURRENT_TIMESTAMP,
  `duedate` timestamp NULL DEFAULT NULL,
  `record_id` int DEFAULT NULL,
  `returnReason` int DEFAULT NULL,
  `defectReason` int unsigned DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `record_id` (`record_id`),
  KEY `borrowstatus` (`borrowstatus`),
  KEY `itemid` (`item_id`),
  KEY `borrow_relation_3` (`returnReason`),
  KEY `borrow_relation_4` (`defectReason`),
  CONSTRAINT `borrow_ibfk_1` FOREIGN KEY (`borrowstatus`) REFERENCES `bstatus` (`id`),
  CONSTRAINT `borrow_ibfk_2` FOREIGN KEY (`item_id`) REFERENCES `borrowlist` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=11 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `borrowlist`
--

DROP TABLE IF EXISTS `borrowlist`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `borrowlist` (
  `id` int NOT NULL AUTO_INCREMENT,
  `name` varchar(255) DEFAULT NULL,
  `pic` longblob,
  `quantity` int DEFAULT NULL,
  `availability` tinyint(1) DEFAULT NULL,
  `display_name` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  UNIQUE KEY `uq_borrowlist_name` (`name`)
) ENGINE=InnoDB AUTO_INCREMENT=261 DEFAULT CHARSET=utf8mb3;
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb3;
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=16 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `defective_info`
--

DROP TABLE IF EXISTS `defective_info`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `defective_info` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `date` timestamp NULL DEFAULT NULL,
  `text` text,
  `type` varchar(255) DEFAULT NULL,
  `itemid` int DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb3;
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=5 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `hdmi`
--

DROP TABLE IF EXISTS `hdmi`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `hdmi` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `hdmi_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `hdmi_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `hdmi_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb3;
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=1828 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `keyboard`
--

DROP TABLE IF EXISTS `keyboard`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `keyboard` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `keyboard_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `keyboard_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `keyboard_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `lan`
--

DROP TABLE IF EXISTS `lan`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `lan` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `lan_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `lan_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `lan_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `loc`
--

DROP TABLE IF EXISTS `loc`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `loc` (
  `id` int NOT NULL AUTO_INCREMENT,
  `buildingid` int DEFAULT NULL,
  `roomid` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `buildingid` (`buildingid`),
  KEY `roomid` (`roomid`),
  CONSTRAINT `loc_ibfk_1` FOREIGN KEY (`buildingid`) REFERENCES `building` (`id`),
  CONSTRAINT `loc_ibfk_2` FOREIGN KEY (`roomid`) REFERENCES `room` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=21 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `monitor`
--

DROP TABLE IF EXISTS `monitor`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `monitor` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `monitor_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `monitor_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `monitor_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=4 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `mouse`
--

DROP TABLE IF EXISTS `mouse`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `mouse` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `mouse_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `mouse_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `mouse_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `notifications`
--

DROP TABLE IF EXISTS `notifications`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `notifications` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `notif` varchar(500) DEFAULT NULL,
  `read` tinyint(1) DEFAULT NULL,
  `date` datetime DEFAULT NULL,
  `studentid` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `notifications_relation_1` (`studentid`),
  CONSTRAINT `notifications_relation_1` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON DELETE CASCADE ON UPDATE CASCADE
) ENGINE=InnoDB AUTO_INCREMENT=13 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `peripernalia`
--

DROP TABLE IF EXISTS `peripernalia`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `peripernalia` (
  `id` int NOT NULL AUTO_INCREMENT,
  `avr_id` int DEFAULT NULL,
  `lan_id` int DEFAULT NULL,
  `hdmi_id` int DEFAULT NULL,
  `powercord_id` int DEFAULT NULL,
  `powercordcpu_id` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `avr_id` (`avr_id`),
  KEY `lan_id` (`lan_id`),
  KEY `hdmi_id` (`hdmi_id`),
  KEY `powercord_id` (`powercord_id`),
  KEY `powercordcpu_id` (`powercordcpu_id`),
  CONSTRAINT `peripernalia_ibfk_1` FOREIGN KEY (`avr_id`) REFERENCES `avrs` (`id`),
  CONSTRAINT `peripernalia_ibfk_2` FOREIGN KEY (`lan_id`) REFERENCES `lan` (`id`),
  CONSTRAINT `peripernalia_ibfk_3` FOREIGN KEY (`hdmi_id`) REFERENCES `hdmi` (`id`),
  CONSTRAINT `peripernalia_ibfk_4` FOREIGN KEY (`powercord_id`) REFERENCES `powercord` (`id`),
  CONSTRAINT `peripernalia_ibfk_5` FOREIGN KEY (`powercordcpu_id`) REFERENCES `powercordcpu` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `powercord`
--

DROP TABLE IF EXISTS `powercord`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `powercord` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `powercord_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `powercord_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `powercord_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=9 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `powercordcpu`
--

DROP TABLE IF EXISTS `powercordcpu`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `powercordcpu` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `fk_powercordcpu_status` (`status_id`),
  KEY `fk_powercordcpu_loc` (`locid`),
  KEY `fk_powercordcpu_from` (`from`),
  CONSTRAINT `fk_powercordcpu_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  CONSTRAINT `fk_powercordcpu_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `fk_powercordcpu_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `record`
--

DROP TABLE IF EXISTS `record`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `record` (
  `id` int unsigned NOT NULL AUTO_INCREMENT,
  `borrowid` int DEFAULT NULL,
  `dateissued` timestamp NULL DEFAULT NULL,
  `datereturned` timestamp NULL DEFAULT NULL,
  `releasedby` varchar(255) DEFAULT NULL,
  `borrowitem` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `borrowid` (`borrowid`),
  KEY `borrowitem` (`borrowitem`),
  CONSTRAINT `record_ibfk_1` FOREIGN KEY (`borrowid`) REFERENCES `borrow` (`id`),
  CONSTRAINT `record_ibfk_2` FOREIGN KEY (`borrowitem`) REFERENCES `record_items` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb3;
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
  `table_name` varchar(255) NOT NULL,
  `item_id` int NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `record_id` (`record_id`),
  CONSTRAINT `record_items_ibfk_1` FOREIGN KEY (`record_id`) REFERENCES `borrow` (`record_id`)
) ENGINE=InnoDB AUTO_INCREMENT=10 DEFAULT CHARSET=utf8mb3;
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
  `nuc_or_intel` int DEFAULT NULL,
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb3;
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
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=20 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `status`
--

DROP TABLE IF EXISTS `status`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `status` (
  `id` int NOT NULL AUTO_INCREMENT,
  `status` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=16 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `studentinfo`
--

DROP TABLE IF EXISTS `studentinfo`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `studentinfo` (
  `studentid` int NOT NULL,
  `studentfname` varchar(255) DEFAULT NULL,
  `mobilenum` varchar(20) DEFAULT NULL,
  `email` varchar(255) DEFAULT NULL,
  `yearandsection` int DEFAULT NULL,
  `studentmname` varchar(255) DEFAULT NULL,
  `studentlname` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`studentid`),
  KEY `fk_yearsec` (`yearandsection`),
  CONSTRAINT `fk_yearsec` FOREIGN KEY (`yearandsection`) REFERENCES `yands` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `sysunit`
--

DROP TABLE IF EXISTS `sysunit`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `sysunit` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `fk_sysunit_status` (`status_id`),
  KEY `fk_sysunit_loc` (`locid`),
  KEY `fk_sysunit_from` (`from`),
  CONSTRAINT `fk_sysunit_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  CONSTRAINT `fk_sysunit_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `fk_sysunit_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=3 DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_0900_ai_ci;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `template_new_assets`
--

DROP TABLE IF EXISTS `template_new_assets`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `template_new_assets` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `serial_no` varchar(255) DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  CONSTRAINT `template_new_assets_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `type_peri`
--

DROP TABLE IF EXISTS `type_peri`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `type_peri` (
  `id` int NOT NULL AUTO_INCREMENT,
  `type` varchar(255) DEFAULT NULL,
  `display_name` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=24 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `units`
--

DROP TABLE IF EXISTS `units`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `units` (
  `id` int NOT NULL AUTO_INCREMENT,
  `tag` varchar(255) DEFAULT 'NULL',
  `sysunit_id` int DEFAULT NULL,
  `monitor_id` int DEFAULT NULL,
  `keyboard_id` int DEFAULT NULL,
  `mouse_id` int DEFAULT NULL,
  `peri_id` int DEFAULT NULL,
  `status_id` int DEFAULT NULL,
  `locid` int DEFAULT NULL,
  `from` int DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `monitor_id` (`monitor_id`),
  KEY `keyboard_id` (`keyboard_id`),
  KEY `mouse_id` (`mouse_id`),
  KEY `peri_id` (`peri_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  KEY `status_id` (`status_id`),
  KEY `sysunit_id` (`sysunit_id`),
  CONSTRAINT `units_ibfk_1` FOREIGN KEY (`monitor_id`) REFERENCES `monitor` (`id`),
  CONSTRAINT `units_ibfk_2` FOREIGN KEY (`keyboard_id`) REFERENCES `keyboard` (`id`),
  CONSTRAINT `units_ibfk_3` FOREIGN KEY (`mouse_id`) REFERENCES `mouse` (`id`),
  CONSTRAINT `units_ibfk_5` FOREIGN KEY (`peri_id`) REFERENCES `peripernalia` (`id`),
  CONSTRAINT `units_ibfk_6` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `units_ibfk_7` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  CONSTRAINT `units_ibfk_8` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `units_ibfk_9` FOREIGN KEY (`sysunit_id`) REFERENCES `sysunit` (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=6 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Table structure for table `yands`
--

DROP TABLE IF EXISTS `yands`;
/*!40101 SET @saved_cs_client     = @@character_set_client */;
/*!50503 SET character_set_client = utf8mb4 */;
CREATE TABLE `yands` (
  `id` int NOT NULL AUTO_INCREMENT,
  `yearandsection` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB AUTO_INCREMENT=45 DEFAULT CHARSET=utf8mb3;
/*!40101 SET character_set_client = @saved_cs_client */;

--
-- Dumping events for database 'inventory'
--

--
-- Dumping routines for database 'inventory'
--
/*!40103 SET TIME_ZONE=@OLD_TIME_ZONE */;

/*!40101 SET SQL_MODE=@OLD_SQL_MODE */;
/*!40014 SET FOREIGN_KEY_CHECKS=@OLD_FOREIGN_KEY_CHECKS */;
/*!40014 SET UNIQUE_CHECKS=@OLD_UNIQUE_CHECKS */;
/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
/*!40111 SET SQL_NOTES=@OLD_SQL_NOTES */;



-- Dump completed on 2026-05-22 13:34:23

insert into type_peri(type, display_name)
values("avrs","AVR"),("lan","LAN"),("hdmi","HDMI"),("powercord","POWERCORD"),("mouse","Mouse"),("monitor","Monitor"),("keyboard","Keyboard"),("sysunit","Unit"),("powercordcpu","PowercordCPU");

insert into room (id, name)
values(11, "-");

insert into building (id, name)
values(6, "-");

INSERT INTO studentinfo (studentid, studentfname, studentlname, email, yearandsection)VALUES (-1, 'ad', 'min', 'admin@gmail.com', 2);

INSERT INTO accounts (userid, password) VALUES (-1, 'admin123');