-- phpMyAdmin SQL Dump
-- version 5.2.3
-- https://www.phpmyadmin.net/
--
-- Host: localhost:3306
-- Generation Time: May 07, 2026 at 11:20 AM
-- Server version: 10.5.29-MariaDB-log
-- PHP Version: 8.4.19

SET SQL_MODE = "NO_AUTO_VALUE_ON_ZERO";
START TRANSACTION;
SET time_zone = "+00:00";


/*!40101 SET @OLD_CHARACTER_SET_CLIENT=@@CHARACTER_SET_CLIENT */;
/*!40101 SET @OLD_CHARACTER_SET_RESULTS=@@CHARACTER_SET_RESULTS */;
/*!40101 SET @OLD_COLLATION_CONNECTION=@@COLLATION_CONNECTION */;
/*!40101 SET NAMES utf8mb4 */;

--
-- Database: `sphinx0945_inventory`
--

-- --------------------------------------------------------

--
-- Table structure for table `accounts`
--

CREATE TABLE `accounts` (
  `id` int(10) UNSIGNED NOT NULL,
  `userid` int(11) DEFAULT NULL,
  `password` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `accounts`:
--   `userid`
--       `studentinfo` -> `studentid`
--

-- --------------------------------------------------------

--
-- Table structure for table `activity_log`
--

CREATE TABLE `activity_log` (
  `id` int(10) UNSIGNED NOT NULL,
  `description` longtext NOT NULL,
  `time` datetime DEFAULT NULL,
  `action` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `activity_log`:
--

-- --------------------------------------------------------

--
-- Table structure for table `asd`
--

CREATE TABLE `asd` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `name` varchar(255) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

--
-- RELATIONSHIPS FOR TABLE `asd`:
--   `from`
--       `from` -> `id`
--   `locid`
--       `loc` -> `id`
--   `status_id`
--       `status` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `avrs`
--

CREATE TABLE `avrs` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `avrs`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `borrow`
--

CREATE TABLE `borrow` (
  `id` int(11) NOT NULL,
  `studentid` int(11) NOT NULL,
  `item_id` int(11) DEFAULT NULL,
  `quantity` int(11) DEFAULT NULL,
  `borrowstatus` int(11) DEFAULT NULL,
  `datecreated` timestamp NOT NULL DEFAULT current_timestamp(),
  `duedate` timestamp NULL DEFAULT NULL,
  `record_id` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `borrow`:
--   `borrowstatus`
--       `bstatus` -> `id`
--   `item_id`
--       `borrowlist` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `borrowlist`
--

CREATE TABLE `borrowlist` (
  `id` int(11) NOT NULL,
  `name` varchar(255) DEFAULT NULL,
  `pic` longblob DEFAULT NULL,
  `quantity` int(11) DEFAULT NULL,
  `availability` tinyint(1) DEFAULT NULL,
  `display_name` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `borrowlist`:
--

-- --------------------------------------------------------

--
-- Table structure for table `bstatus`
--

CREATE TABLE `bstatus` (
  `id` int(11) NOT NULL,
  `sts` varchar(50) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `bstatus`:
--

--
-- Dumping data for table `bstatus`
--

INSERT INTO `bstatus` (`id`, `sts`) VALUES
(1, 'Borrowed'),
(2, 'Returned'),
(3, 'Reserved'),
(4, 'returnpending'),
(5, 'requestpending'),
(6, 'ToBeClaimed');

-- --------------------------------------------------------

--
-- Table structure for table `building`
--

CREATE TABLE `building` (
  `id` int(11) NOT NULL,
  `name` varchar(255) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `building`:
--

--
-- Dumping data for table `building`
--

INSERT INTO `building` (`id`, `name`) VALUES
(6, '-'),
(8, 'neww');

-- --------------------------------------------------------

--
-- Table structure for table `defective_info`
--

CREATE TABLE `defective_info` (
  `id` int(10) UNSIGNED NOT NULL,
  `date` timestamp NULL DEFAULT NULL,
  `text` text DEFAULT NULL,
  `type` varchar(255) DEFAULT NULL,
  `itemid` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `defective_info`:
--

-- --------------------------------------------------------

--
-- Table structure for table `from`
--

CREATE TABLE `from` (
  `id` int(11) NOT NULL,
  `source` varchar(255) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `from`:
--

-- --------------------------------------------------------

--
-- Table structure for table `hdmi`
--

CREATE TABLE `hdmi` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `hdmi`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `import`
--

CREATE TABLE `import` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `type` varchar(255) DEFAULT NULL,
  `serial_no` varchar(255) DEFAULT NULL,
  `status` varchar(255) DEFAULT NULL,
  `building` varchar(255) DEFAULT NULL,
  `room` varchar(255) DEFAULT NULL,
  `from` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `import`:
--

-- --------------------------------------------------------

--
-- Table structure for table `keyboard`
--

CREATE TABLE `keyboard` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `keyboard`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `lan`
--

CREATE TABLE `lan` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `lan`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `loc`
--

CREATE TABLE `loc` (
  `id` int(11) NOT NULL,
  `buildingid` int(11) DEFAULT NULL,
  `roomid` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `loc`:
--   `buildingid`
--       `building` -> `id`
--   `roomid`
--       `room` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `monitor`
--

CREATE TABLE `monitor` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `monitor`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `mouse`
--

CREATE TABLE `mouse` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `mouse`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `notifications`
--

CREATE TABLE `notifications` (
  `id` int(10) UNSIGNED NOT NULL,
  `notif` varchar(500) DEFAULT NULL,
  `read` tinyint(1) DEFAULT NULL,
  `date` datetime DEFAULT NULL,
  `studentid` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `notifications`:
--   `studentid`
--       `studentinfo` -> `studentid`
--

-- --------------------------------------------------------

--
-- Table structure for table `peripernalia`
--

CREATE TABLE `peripernalia` (
  `id` int(11) NOT NULL,
  `avr_id` int(11) DEFAULT NULL,
  `lan_id` int(11) DEFAULT NULL,
  `hdmi_id` int(11) DEFAULT NULL,
  `powercord_id` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `peripernalia`:
--   `avr_id`
--       `avrs` -> `id`
--   `lan_id`
--       `lan` -> `id`
--   `hdmi_id`
--       `hdmi` -> `id`
--   `powercord_id`
--       `powercord` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `powercord`
--

CREATE TABLE `powercord` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `powercord`:
--   `status_id`
--       `status` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `record`
--

CREATE TABLE `record` (
  `id` int(10) UNSIGNED NOT NULL,
  `borrowid` int(11) DEFAULT NULL,
  `dateissued` timestamp NULL DEFAULT NULL,
  `datereturned` timestamp NULL DEFAULT NULL,
  `releasedby` varchar(255) DEFAULT NULL,
  `borrowitem` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `record`:
--   `borrowid`
--       `borrow` -> `id`
--   `borrowitem`
--       `record_items` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `record_items`
--

CREATE TABLE `record_items` (
  `id` int(11) NOT NULL,
  `record_id` int(11) NOT NULL,
  `table_name` varchar(255) NOT NULL,
  `item_id` int(11) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `record_items`:
--   `record_id`
--       `borrow` -> `record_id`
--

-- --------------------------------------------------------

--
-- Table structure for table `report`
--

CREATE TABLE `report` (
  `id` int(11) NOT NULL,
  `room` int(11) DEFAULT NULL,
  `unit` int(11) DEFAULT NULL,
  `keyboard` int(11) DEFAULT NULL,
  `nuc_or_intel` int(11) DEFAULT NULL,
  `monitor` int(11) DEFAULT NULL,
  `avr` int(11) DEFAULT NULL,
  `mouse` int(11) DEFAULT NULL,
  `router` int(11) DEFAULT NULL,
  `camera` int(11) DEFAULT NULL,
  `switch` int(11) DEFAULT NULL,
  `speaker` int(11) DEFAULT NULL,
  `powersupply` int(11) DEFAULT NULL,
  `powercord` int(11) DEFAULT NULL,
  `cpufans` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `report`:
--

-- --------------------------------------------------------

--
-- Table structure for table `room`
--

CREATE TABLE `room` (
  `id` int(11) NOT NULL,
  `name` varchar(255) NOT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `room`:
--

--
-- Dumping data for table `room`
--

INSERT INTO `room` (`id`, `name`) VALUES
(11, '-'),
(12, 'new1');

-- --------------------------------------------------------

--
-- Table structure for table `status`
--

CREATE TABLE `status` (
  `id` int(11) NOT NULL,
  `status` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `status`:
--

--
-- Dumping data for table `status`
--

INSERT INTO `status` (`id`, `status`) VALUES
(1, 'Active'),
(2, 'Inactive'),
(3, 'Defect'),
(4, 'Borrowed');

-- --------------------------------------------------------

--
-- Table structure for table `studentinfo`
--

CREATE TABLE `studentinfo` (
  `studentid` int(11) NOT NULL,
  `studentfname` varchar(255) DEFAULT NULL,
  `mobilenum` varchar(20) DEFAULT NULL,
  `email` varchar(255) DEFAULT NULL,
  `yearandsection` int(10) DEFAULT NULL,
  `studentmname` varchar(255) DEFAULT NULL,
  `studentlname` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `studentinfo`:
--   `yearandsection`
--       `yands` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `template_new_assets`
--

CREATE TABLE `template_new_assets` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `name` varchar(255) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `template_new_assets`:
--   `status_id`
--       `status` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `tv`
--

CREATE TABLE `tv` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `name` varchar(255) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL,
  `serialno` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_general_ci;

--
-- RELATIONSHIPS FOR TABLE `tv`:
--   `from`
--       `from` -> `id`
--   `locid`
--       `loc` -> `id`
--   `status_id`
--       `status` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `type_peri`
--

CREATE TABLE `type_peri` (
  `id` int(11) NOT NULL,
  `type` varchar(255) DEFAULT NULL,
  `display_name` varchar(255) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `type_peri`:
--

-- --------------------------------------------------------

--
-- Table structure for table `units`
--

CREATE TABLE `units` (
  `id` int(11) NOT NULL,
  `tag` varchar(255) DEFAULT 'NULL',
  `monitor_id` int(11) DEFAULT NULL,
  `keyboard_id` int(11) DEFAULT NULL,
  `mouse_id` int(11) DEFAULT NULL,
  `peri_id` int(11) DEFAULT NULL,
  `status_id` int(11) DEFAULT NULL,
  `locid` int(11) DEFAULT NULL,
  `from` int(11) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `units`:
--   `monitor_id`
--       `monitor` -> `id`
--   `keyboard_id`
--       `keyboard` -> `id`
--   `mouse_id`
--       `mouse` -> `id`
--   `peri_id`
--       `peripernalia` -> `id`
--   `locid`
--       `loc` -> `id`
--   `from`
--       `from` -> `id`
--   `status_id`
--       `status` -> `id`
--

-- --------------------------------------------------------

--
-- Table structure for table `yands`
--

CREATE TABLE `yands` (
  `id` int(10) NOT NULL,
  `yearandsection` varchar(50) DEFAULT NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8 COLLATE=utf8_general_ci;

--
-- RELATIONSHIPS FOR TABLE `yands`:
--

--
-- Dumping data for table `yands`
--

INSERT INTO `yands` (`id`, `yearandsection`) VALUES
(1, 'BSIT - 1A'),
(2, 'BSIT - 2A'),
(3, 'BSIT - 3A'),
(4, 'BSIT - 4A'),
(5, 'BIT-CT - 1A'),
(6, 'BIT-CT - 1B'),
(7, 'BIT-CT - 2A'),
(8, 'BIT-CT - 2B'),
(9, 'BIT-CT - 3A'),
(10, 'BIT-CT - 4A');

--
-- Indexes for dumped tables
--

--
-- Indexes for table `accounts`
--
ALTER TABLE `accounts`
  ADD PRIMARY KEY (`id`),
  ADD KEY `accounts_ibfk_1` (`userid`);

--
-- Indexes for table `activity_log`
--
ALTER TABLE `activity_log`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `asd`
--
ALTER TABLE `asd`
  ADD PRIMARY KEY (`id`),
  ADD KEY `fk_asd_status` (`status_id`),
  ADD KEY `fk_asd_loc` (`locid`),
  ADD KEY `fk_asd_from` (`from`);

--
-- Indexes for table `avrs`
--
ALTER TABLE `avrs`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `borrow`
--
ALTER TABLE `borrow`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `record_id` (`record_id`),
  ADD KEY `borrowstatus` (`borrowstatus`),
  ADD KEY `itemid` (`item_id`);

--
-- Indexes for table `borrowlist`
--
ALTER TABLE `borrowlist`
  ADD PRIMARY KEY (`id`),
  ADD UNIQUE KEY `uq_borrowlist_name` (`name`);

--
-- Indexes for table `bstatus`
--
ALTER TABLE `bstatus`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `building`
--
ALTER TABLE `building`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `defective_info`
--
ALTER TABLE `defective_info`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `from`
--
ALTER TABLE `from`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `hdmi`
--
ALTER TABLE `hdmi`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `import`
--
ALTER TABLE `import`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `keyboard`
--
ALTER TABLE `keyboard`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `lan`
--
ALTER TABLE `lan`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `loc`
--
ALTER TABLE `loc`
  ADD PRIMARY KEY (`id`),
  ADD KEY `buildingid` (`buildingid`),
  ADD KEY `roomid` (`roomid`);

--
-- Indexes for table `monitor`
--
ALTER TABLE `monitor`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `mouse`
--
ALTER TABLE `mouse`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `notifications`
--
ALTER TABLE `notifications`
  ADD PRIMARY KEY (`id`),
  ADD KEY `notifications_relation_1` (`studentid`);

--
-- Indexes for table `peripernalia`
--
ALTER TABLE `peripernalia`
  ADD PRIMARY KEY (`id`),
  ADD KEY `avr_id` (`avr_id`),
  ADD KEY `lan_id` (`lan_id`),
  ADD KEY `hdmi_id` (`hdmi_id`),
  ADD KEY `powercord_id` (`powercord_id`);

--
-- Indexes for table `powercord`
--
ALTER TABLE `powercord`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`);

--
-- Indexes for table `record`
--
ALTER TABLE `record`
  ADD PRIMARY KEY (`id`),
  ADD KEY `borrowid` (`borrowid`),
  ADD KEY `borrowitem` (`borrowitem`);

--
-- Indexes for table `record_items`
--
ALTER TABLE `record_items`
  ADD PRIMARY KEY (`id`),
  ADD KEY `record_id` (`record_id`);

--
-- Indexes for table `report`
--
ALTER TABLE `report`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `room`
--
ALTER TABLE `room`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `status`
--
ALTER TABLE `status`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `studentinfo`
--
ALTER TABLE `studentinfo`
  ADD PRIMARY KEY (`studentid`),
  ADD KEY `fk_yearsec` (`yearandsection`);

--
-- Indexes for table `template_new_assets`
--
ALTER TABLE `template_new_assets`
  ADD PRIMARY KEY (`id`),
  ADD KEY `status_id` (`status_id`);

--
-- Indexes for table `tv`
--
ALTER TABLE `tv`
  ADD PRIMARY KEY (`id`),
  ADD KEY `fk_tv_status` (`status_id`),
  ADD KEY `fk_tv_loc` (`locid`),
  ADD KEY `fk_tv_from` (`from`);

--
-- Indexes for table `type_peri`
--
ALTER TABLE `type_peri`
  ADD PRIMARY KEY (`id`);

--
-- Indexes for table `units`
--
ALTER TABLE `units`
  ADD PRIMARY KEY (`id`),
  ADD KEY `monitor_id` (`monitor_id`),
  ADD KEY `keyboard_id` (`keyboard_id`),
  ADD KEY `mouse_id` (`mouse_id`),
  ADD KEY `peri_id` (`peri_id`),
  ADD KEY `locid` (`locid`),
  ADD KEY `from` (`from`),
  ADD KEY `status_id` (`status_id`);

--
-- Indexes for table `yands`
--
ALTER TABLE `yands`
  ADD PRIMARY KEY (`id`);

--
-- AUTO_INCREMENT for dumped tables
--

--
-- AUTO_INCREMENT for table `accounts`
--
ALTER TABLE `accounts`
  MODIFY `id` int(10) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `activity_log`
--
ALTER TABLE `activity_log`
  MODIFY `id` int(10) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `asd`
--
ALTER TABLE `asd`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `avrs`
--
ALTER TABLE `avrs`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `borrow`
--
ALTER TABLE `borrow`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `borrowlist`
--
ALTER TABLE `borrowlist`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `bstatus`
--
ALTER TABLE `bstatus`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=7;

--
-- AUTO_INCREMENT for table `building`
--
ALTER TABLE `building`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=9;

--
-- AUTO_INCREMENT for table `defective_info`
--
ALTER TABLE `defective_info`
  MODIFY `id` int(10) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `from`
--
ALTER TABLE `from`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `hdmi`
--
ALTER TABLE `hdmi`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `import`
--
ALTER TABLE `import`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `keyboard`
--
ALTER TABLE `keyboard`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `lan`
--
ALTER TABLE `lan`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `loc`
--
ALTER TABLE `loc`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `monitor`
--
ALTER TABLE `monitor`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `mouse`
--
ALTER TABLE `mouse`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `notifications`
--
ALTER TABLE `notifications`
  MODIFY `id` int(10) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `peripernalia`
--
ALTER TABLE `peripernalia`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `powercord`
--
ALTER TABLE `powercord`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `record`
--
ALTER TABLE `record`
  MODIFY `id` int(10) UNSIGNED NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `record_items`
--
ALTER TABLE `record_items`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `report`
--
ALTER TABLE `report`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `room`
--
ALTER TABLE `room`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=13;

--
-- AUTO_INCREMENT for table `status`
--
ALTER TABLE `status`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=14;

--
-- AUTO_INCREMENT for table `template_new_assets`
--
ALTER TABLE `template_new_assets`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `tv`
--
ALTER TABLE `tv`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `type_peri`
--
ALTER TABLE `type_peri`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `units`
--
ALTER TABLE `units`
  MODIFY `id` int(11) NOT NULL AUTO_INCREMENT;

--
-- AUTO_INCREMENT for table `yands`
--
ALTER TABLE `yands`
  MODIFY `id` int(10) NOT NULL AUTO_INCREMENT, AUTO_INCREMENT=11;

--
-- Constraints for dumped tables
--

--
-- Constraints for table `accounts`
--
ALTER TABLE `accounts`
  ADD CONSTRAINT `accounts_ibfk_1` FOREIGN KEY (`userid`) REFERENCES `studentinfo` (`studentid`);

--
-- Constraints for table `asd`
--
ALTER TABLE `asd`
  ADD CONSTRAINT `fk_asd_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  ADD CONSTRAINT `fk_asd_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `fk_asd_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`);

--
-- Constraints for table `avrs`
--
ALTER TABLE `avrs`
  ADD CONSTRAINT `avrs_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `avrs_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `avrs_ibfk_4` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `borrow`
--
ALTER TABLE `borrow`
  ADD CONSTRAINT `borrow_ibfk_1` FOREIGN KEY (`borrowstatus`) REFERENCES `bstatus` (`id`),
  ADD CONSTRAINT `borrow_ibfk_2` FOREIGN KEY (`item_id`) REFERENCES `borrowlist` (`id`);

--
-- Constraints for table `hdmi`
--
ALTER TABLE `hdmi`
  ADD CONSTRAINT `hdmi_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `hdmi_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `hdmi_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `keyboard`
--
ALTER TABLE `keyboard`
  ADD CONSTRAINT `keyboard_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `keyboard_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `keyboard_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `lan`
--
ALTER TABLE `lan`
  ADD CONSTRAINT `lan_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `lan_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `lan_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `loc`
--
ALTER TABLE `loc`
  ADD CONSTRAINT `loc_ibfk_1` FOREIGN KEY (`buildingid`) REFERENCES `building` (`id`),
  ADD CONSTRAINT `loc_ibfk_2` FOREIGN KEY (`roomid`) REFERENCES `room` (`id`);

--
-- Constraints for table `monitor`
--
ALTER TABLE `monitor`
  ADD CONSTRAINT `monitor_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `monitor_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `monitor_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `mouse`
--
ALTER TABLE `mouse`
  ADD CONSTRAINT `mouse_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `mouse_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `mouse_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `notifications`
--
ALTER TABLE `notifications`
  ADD CONSTRAINT `notifications_relation_1` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON DELETE CASCADE ON UPDATE CASCADE;

--
-- Constraints for table `peripernalia`
--
ALTER TABLE `peripernalia`
  ADD CONSTRAINT `peripernalia_ibfk_1` FOREIGN KEY (`avr_id`) REFERENCES `avrs` (`id`),
  ADD CONSTRAINT `peripernalia_ibfk_2` FOREIGN KEY (`lan_id`) REFERENCES `lan` (`id`),
  ADD CONSTRAINT `peripernalia_ibfk_3` FOREIGN KEY (`hdmi_id`) REFERENCES `hdmi` (`id`),
  ADD CONSTRAINT `peripernalia_ibfk_4` FOREIGN KEY (`powercord_id`) REFERENCES `powercord` (`id`);

--
-- Constraints for table `powercord`
--
ALTER TABLE `powercord`
  ADD CONSTRAINT `powercord_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  ADD CONSTRAINT `powercord_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `powercord_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`);

--
-- Constraints for table `record`
--
ALTER TABLE `record`
  ADD CONSTRAINT `record_ibfk_1` FOREIGN KEY (`borrowid`) REFERENCES `borrow` (`id`),
  ADD CONSTRAINT `record_ibfk_2` FOREIGN KEY (`borrowitem`) REFERENCES `record_items` (`id`);

--
-- Constraints for table `record_items`
--
ALTER TABLE `record_items`
  ADD CONSTRAINT `record_items_ibfk_1` FOREIGN KEY (`record_id`) REFERENCES `borrow` (`record_id`);

--
-- Constraints for table `studentinfo`
--
ALTER TABLE `studentinfo`
  ADD CONSTRAINT `fk_yearsec` FOREIGN KEY (`yearandsection`) REFERENCES `yands` (`id`);

--
-- Constraints for table `template_new_assets`
--
ALTER TABLE `template_new_assets`
  ADD CONSTRAINT `template_new_assets_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`);

--
-- Constraints for table `tv`
--
ALTER TABLE `tv`
  ADD CONSTRAINT `fk_tv_from` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  ADD CONSTRAINT `fk_tv_loc` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `fk_tv_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`);

--
-- Constraints for table `units`
--
ALTER TABLE `units`
  ADD CONSTRAINT `units_ibfk_1` FOREIGN KEY (`monitor_id`) REFERENCES `monitor` (`id`),
  ADD CONSTRAINT `units_ibfk_2` FOREIGN KEY (`keyboard_id`) REFERENCES `keyboard` (`id`),
  ADD CONSTRAINT `units_ibfk_3` FOREIGN KEY (`mouse_id`) REFERENCES `mouse` (`id`),
  ADD CONSTRAINT `units_ibfk_5` FOREIGN KEY (`peri_id`) REFERENCES `peripernalia` (`id`),
  ADD CONSTRAINT `units_ibfk_6` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  ADD CONSTRAINT `units_ibfk_7` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  ADD CONSTRAINT `units_ibfk_8` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`);
COMMIT;

/*!40101 SET CHARACTER_SET_CLIENT=@OLD_CHARACTER_SET_CLIENT */;
/*!40101 SET CHARACTER_SET_RESULTS=@OLD_CHARACTER_SET_RESULTS */;
/*!40101 SET COLLATION_CONNECTION=@OLD_COLLATION_CONNECTION */;
