-- 1. Add columns and set initial flags
ALTER TABLE type_peri 
  ADD COLUMN iscoretype TINYINT DEFAULT 0;

ALTER TABLE borrowlist 
  ADD COLUMN iscoretype TINYINT DEFAULT 0;

UPDATE type_peri 
  SET iscoretype = 1;

UPDATE borrowlist 
  SET iscoretype = 1;


-- 2. Break old relationships and clean up tables
ALTER TABLE units
  DROP FOREIGN KEY units_ibfk_5;

ALTER TABLE peripernalia
  DROP FOREIGN KEY peripernalia_ibfk_1,
  DROP FOREIGN KEY peripernalia_ibfk_2,
  DROP FOREIGN KEY peripernalia_ibfk_3,
  DROP FOREIGN KEY peripernalia_ibfk_4,
  DROP FOREIGN KEY peripernalia_ibfk_5;

Truncate table units;
Truncate table peripernalia;

DROP TABLE peripernalia;

ALTER TABLE units
  DROP COLUMN peri_id;

alter table units 
  add column avr_id int,
  add column hdmi_id int,
  add column lan_id int,
  add column powercord_id int,
  add column powercordcpu_id int;


alter table units 
  drop foreign key units_ibfk_1,
  drop foreign key units_ibfk_2,
  drop foreign key units_ibfk_3,
  drop foreign key units_ibfk_9;


alter table units
  add constraint unique (avr_id),
  add constraint unique (lan_id),
  add constraint unique (hdmi_id),
  add constraint unique (powercord_id),
  add constraint unique (powercordcpu_id),
  add constraint unique (sysunit_id),
  add constraint unique (monitor_id),
  add constraint unique (keyboard_id),
  add constraint unique (mouse_id),
  add constraint unique (monitor_id);


-- 3. Create mapping tables with valid auto-increment keys and constraints

-- UAVR
CREATE TABLE uavr(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE uavr
  ADD FOREIGN KEY (item_id) REFERENCES avrs(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(avr_id);

-- ULAN
CREATE TABLE ulan(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE ulan
  ADD FOREIGN KEY (item_id) REFERENCES lan(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(lan_id);

-- UHDMI
CREATE TABLE uhdmi(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE uhdmi
  ADD FOREIGN KEY (item_id) REFERENCES hdmi(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(hdmi_id);

-- UPOWERCORD
CREATE TABLE upowercord(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE upowercord
  ADD FOREIGN KEY (item_id) REFERENCES powercord(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(powercord_id);

-- USYSUNIT
CREATE TABLE usysunit(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE usysunit
  ADD FOREIGN KEY (item_id) REFERENCES sysunit(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(sysunit_id);

-- UMONITOR
CREATE TABLE umonitor(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE umonitor
  ADD FOREIGN KEY (item_id) REFERENCES monitor(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(monitor_id);

-- UKEYBOARD
CREATE TABLE ukeyboard(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE ukeyboard
  ADD FOREIGN KEY (item_id) REFERENCES keyboard(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(keyboard_id);

-- UMOUSE
CREATE TABLE umouse(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE umouse
  ADD FOREIGN KEY (item_id) REFERENCES mouse(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(mouse_id);

-- UPOWERCORDCPU
CREATE TABLE upowercordcpu(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);
ALTER TABLE upowercordcpu
  ADD FOREIGN KEY (item_id) REFERENCES powercordcpu(id),
  ADD FOREIGN KEY (record_id) REFERENCES units(powercordcpu_id);



CREATE TABLE template_new_record(
  id INT AUTO_INCREMENT,
  record_id INT,
  item_id INT,
  PRIMARY KEY (id)
);


RENAME TABLE uavr TO uavrs;

ALTER TABLE units RENAME COLUMN avr_id TO avrs_id;