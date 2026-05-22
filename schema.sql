-- inventoryweb schema — generated from Data/AppDbContext.cs + controller SQL references

CREATE TABLE IF NOT EXISTS `activity_log` (
  `id`         int(11)      NOT NULL AUTO_INCREMENT,
  `description` text,
  `action`     varchar(255) DEFAULT NULL,
  `time`       datetime     DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `building` (
  `id`   int(11)      NOT NULL AUTO_INCREMENT,
  `name` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `room` (
  `id`   int(11)      NOT NULL AUTO_INCREMENT,
  `name` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `loc` (
  `id`         int(11) NOT NULL AUTO_INCREMENT,
  `buildingid` int(11) DEFAULT NULL,
  `roomid`     int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `buildingid` (`buildingid`),
  KEY `roomid` (`roomid`),
  CONSTRAINT `loc_ibfk_1` FOREIGN KEY (`buildingid`) REFERENCES `building` (`id`),
  CONSTRAINT `loc_ibfk_2` FOREIGN KEY (`roomid`) REFERENCES `room` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `status` (
  `id`     int(11)      NOT NULL AUTO_INCREMENT,
  `status` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `from` (
  `id`     int(11)      NOT NULL AUTO_INCREMENT,
  `source` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `avrs` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `avrs_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `avrs_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `avrs_ibfk_4` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `hdmi` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `hdmi_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `hdmi_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `hdmi_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `keyboard` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `keyboard_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `keyboard_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `keyboard_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `lan` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `lan_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `lan_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `lan_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `monitor` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `monitor_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `monitor_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `monitor_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `mouse` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `mouse_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `mouse_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `mouse_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `powercord` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `powercord_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `powercord_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `powercord_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `powercordcpu` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `powercordcpu_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `powercordcpu_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `powercordcpu_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `sysunit` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `sysunit_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`),
  CONSTRAINT `sysunit_ibfk_2` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `sysunit_ibfk_3` FOREIGN KEY (`from`) REFERENCES `from` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `type_peri` (
  `id`           int(11)      NOT NULL AUTO_INCREMENT,
  `type`         varchar(255) DEFAULT NULL,
  `display_name` varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `peripernalia` (
  `id`          int(11) NOT NULL AUTO_INCREMENT,
  `avr_id`      int(11) DEFAULT NULL,
  `hdmi_id`     int(11) DEFAULT NULL,
  `lan_id`      int(11) DEFAULT NULL,
  `powercord_id`     int(11) DEFAULT NULL,
  `powercordcpu_id`  int(11) DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `avr_id` (`avr_id`),
  KEY `hdmi_id` (`hdmi_id`),
  KEY `lan_id` (`lan_id`),
  KEY `powercord_id` (`powercord_id`),
  KEY `powercordcpu_id` (`powercordcpu_id`),
  CONSTRAINT `peripernalia_ibfk_1` FOREIGN KEY (`avr_id`) REFERENCES `avrs` (`id`),
  CONSTRAINT `peripernalia_ibfk_2` FOREIGN KEY (`lan_id`) REFERENCES `lan` (`id`),
  CONSTRAINT `peripernalia_ibfk_3` FOREIGN KEY (`hdmi_id`) REFERENCES `hdmi` (`id`),
  CONSTRAINT `peripernalia_ibfk_4` FOREIGN KEY (`powercord_id`) REFERENCES `powercord` (`id`),
  CONSTRAINT `peripernalia_ibfk_5` FOREIGN KEY (`powercordcpu_id`) REFERENCES `powercordcpu` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `units` (
  `id`          int(11)      NOT NULL AUTO_INCREMENT,
  `tag`         varchar(255) DEFAULT NULL,
  `sysunit_id`  int(11)      DEFAULT NULL,
  `keyboard_id` int(11)      DEFAULT NULL,
  `monitor_id`  int(11)      DEFAULT NULL,
  `mouse_id`    int(11)      DEFAULT NULL,
  `peri_id`     int(11)      DEFAULT NULL,
  `status_id`   int(11)      DEFAULT NULL,
  `locid`       int(11)      DEFAULT NULL,
  `from`        int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `sysunit_id` (`sysunit_id`),
  KEY `keyboard_id` (`keyboard_id`),
  KEY `monitor_id` (`monitor_id`),
  KEY `mouse_id` (`mouse_id`),
  KEY `peri_id` (`peri_id`),
  KEY `status_id` (`status_id`),
  KEY `locid` (`locid`),
  KEY `from` (`from`),
  CONSTRAINT `units_ibfk_sysunit` FOREIGN KEY (`sysunit_id`) REFERENCES `sysunit` (`id`),
  CONSTRAINT `units_ibfk_1` FOREIGN KEY (`monitor_id`) REFERENCES `monitor` (`id`),
  CONSTRAINT `units_ibfk_2` FOREIGN KEY (`keyboard_id`) REFERENCES `keyboard` (`id`),
  CONSTRAINT `units_ibfk_3` FOREIGN KEY (`mouse_id`) REFERENCES `mouse` (`id`),
  CONSTRAINT `units_ibfk_5` FOREIGN KEY (`peri_id`) REFERENCES `peripernalia` (`id`),
  CONSTRAINT `units_ibfk_6` FOREIGN KEY (`locid`) REFERENCES `loc` (`id`),
  CONSTRAINT `units_ibfk_7` FOREIGN KEY (`from`) REFERENCES `from` (`id`),
  CONSTRAINT `units_ibfk_status` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `yands` (
  `id`              int(10)      NOT NULL AUTO_INCREMENT,
  `yearandsection`  varchar(50)  DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `studentinfo` (
  `studentid`       int(11)      NOT NULL,
  `studentfname`    varchar(255) DEFAULT NULL,
  `studentlname`    varchar(255) DEFAULT NULL,
  `studentmname`    varchar(255) DEFAULT NULL,
  `mobilenum`       varchar(20)  DEFAULT NULL,
  `email`           varchar(255) DEFAULT NULL,
  `yearandsection`  int(10)      DEFAULT NULL,
  PRIMARY KEY (`studentid`),
  KEY `fk_yearsec` (`yearandsection`),
  CONSTRAINT `fk_yearsec` FOREIGN KEY (`yearandsection`) REFERENCES `yands` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `accounts` (
  `id`       int(10) unsigned NOT NULL AUTO_INCREMENT,
  `userid`   int(11)          DEFAULT NULL,
  `password` varchar(255)     DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `accounts_ibfk_1` (`userid`),
  CONSTRAINT `accounts_ibfk_1` FOREIGN KEY (`userid`) REFERENCES `studentinfo` (`studentid`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `notifications` (
  `id`        int(10) unsigned NOT NULL AUTO_INCREMENT,
  `studentid` int(11)          DEFAULT NULL,
  `notif`     varchar(500)     DEFAULT NULL,
  `read`      tinyint(1)       DEFAULT 0,
  `date`      datetime         DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `notifications_relation_1` (`studentid`),
  CONSTRAINT `notifications_relation_1` FOREIGN KEY (`studentid`) REFERENCES `studentinfo` (`studentid`) ON DELETE CASCADE
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `bstatus` (
  `id`  int(11)     NOT NULL AUTO_INCREMENT,
  `sts` varchar(50) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

INSERT IGNORE INTO `bstatus` (`id`, `sts`) VALUES
(1, 'Active'),
(2, 'Returned'),
(3, 'Reserved'),
(4, 'Return Pending'),
(5, 'Borrowed'),
(6, 'Reserved (Other)');

CREATE TABLE IF NOT EXISTS `borrowlist` (
  `id`            int(11)      NOT NULL AUTO_INCREMENT,
  `name`          varchar(255) DEFAULT NULL,
  `display_name`  varchar(255) DEFAULT NULL,
  `quantity`      int(11)      DEFAULT NULL,
  `availability`  tinyint(1)   DEFAULT 0,
  `pic`           longblob     DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `borrow` (
  `id`            int(11)   NOT NULL AUTO_INCREMENT,
  `studentid`     int(11)   DEFAULT NULL,
  `item_id`       int(11)   DEFAULT NULL,
  `quantity`      int(11)   DEFAULT NULL,
  `borrowstatus`  int(11)   DEFAULT NULL,
  `datecreated`   timestamp NULL DEFAULT current_timestamp(),
  `duedate`       timestamp NULL DEFAULT NULL,
  `record_id`     int(11)   DEFAULT NULL,
  `returnReason`  int(11)   DEFAULT NULL,
  `defectReason`  int(11)   DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `borrowstatus` (`borrowstatus`),
  KEY `itemid` (`item_id`),
  CONSTRAINT `borrow_ibfk_1` FOREIGN KEY (`borrowstatus`) REFERENCES `bstatus` (`id`),
  CONSTRAINT `borrow_ibfk_2` FOREIGN KEY (`item_id`) REFERENCES `borrowlist` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `defective_info` (
  `id`      int(11)      NOT NULL AUTO_INCREMENT,
  `date`    datetime     DEFAULT NULL,
  `text`    text,
  `type`    varchar(255) DEFAULT NULL,
  `itemid`  int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `record` (
  `id`            int(11)      NOT NULL AUTO_INCREMENT,
  `borrowid`      int(11)      DEFAULT NULL,
  `dateissued`    timestamp    NULL DEFAULT NULL,
  `datereturned`  timestamp    NULL DEFAULT NULL,
  `releasedby`    varchar(255) DEFAULT NULL,
  `borrowitem`    int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `borrowid` (`borrowid`),
  KEY `borrowitem` (`borrowitem`),
  CONSTRAINT `record_ibfk_1` FOREIGN KEY (`borrowid`) REFERENCES `borrow` (`id`),
  CONSTRAINT `record_ibfk_borrowitem` FOREIGN KEY (`borrowitem`) REFERENCES `borrowlist` (`id`) ON DELETE SET NULL
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `record_items` (
  `id`         int(11) NOT NULL AUTO_INCREMENT,
  `record_id`  int(11) NOT NULL,
  `table_name` varchar(255) DEFAULT NULL,
  `item_id`    int(11) NOT NULL,
  PRIMARY KEY (`id`),
  KEY `record_id` (`record_id`),
  CONSTRAINT `record_items_ibfk_1` FOREIGN KEY (`record_id`) REFERENCES `record` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `report` (
  `id`            int(11) NOT NULL AUTO_INCREMENT,
  `room`          int(11) DEFAULT NULL,
  `unit`          int(11) DEFAULT NULL,
  `keyboard`      int(11) DEFAULT NULL,
  `monitor`       int(11) DEFAULT NULL,
  `avr`           int(11) DEFAULT NULL,
  `mouse`         int(11) DEFAULT NULL,
  `router`        int(11) DEFAULT NULL,
  `camera`        int(11) DEFAULT NULL,
  `switch`        int(11) DEFAULT NULL,
  `speaker`       int(11) DEFAULT NULL,
  `powersupply`   int(11) DEFAULT NULL,
  `powercord`     int(11) DEFAULT NULL,
  `cpufans`       int(11) DEFAULT NULL,
  `nuc_or_intel`  int(11) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `template_new_assets` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `serialno`  varchar(255) DEFAULT NULL,
  `status_id` int(11)      DEFAULT NULL,
  `locid`     int(11)      DEFAULT NULL,
  `from`      int(11)      DEFAULT NULL,
  PRIMARY KEY (`id`),
  KEY `status_id` (`status_id`),
  CONSTRAINT `template_new_assets_ibfk_1` FOREIGN KEY (`status_id`) REFERENCES `status` (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;

CREATE TABLE IF NOT EXISTS `import` (
  `id`        int(11)      NOT NULL AUTO_INCREMENT,
  `tag`       varchar(255) DEFAULT NULL,
  `type`      varchar(255) DEFAULT NULL,
  `serial_no` varchar(255) DEFAULT NULL,
  `status`    varchar(255) DEFAULT NULL,
  `building`  varchar(255) DEFAULT NULL,
  `room`      varchar(255) DEFAULT NULL,
  `from`      varchar(255) DEFAULT NULL,
  PRIMARY KEY (`id`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
