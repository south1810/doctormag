-- =====================================================================
--  Медицинский центр — информационная система
--  Демонстрационный экзамен, Сессия 1 (задание 4)
--  СУБД: MySQL 8.0
--  Схема: isp-45_dolgih_ka_clinic
--  Структура приведена к третьей нормальной форме (3НФ)
-- =====================================================================

DROP DATABASE IF EXISTS `isp-45_dolgih_ka_clinic`;
CREATE DATABASE `isp-45_dolgih_ka_clinic`
    CHARACTER SET utf8mb4
    COLLATE utf8mb4_unicode_ci;
USE `isp-45_dolgih_ka_clinic`;

-- ---------------------------------------------------------------------
-- Роли пользователей системы
-- ---------------------------------------------------------------------
CREATE TABLE role (
    id_role INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name    VARCHAR(50)  NOT NULL,
    CONSTRAINT pk_role PRIMARY KEY (id_role),
    CONSTRAINT uq_role_name UNIQUE (name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Пользователи-сотрудники центра (учётные записи регистратуры и т. д.)
-- ---------------------------------------------------------------------
CREATE TABLE employee (
    id_employee INT UNSIGNED NOT NULL AUTO_INCREMENT,
    full_name   VARCHAR(150) NOT NULL,
    position    VARCHAR(80)  NOT NULL,
    login       VARCHAR(50)  NOT NULL,
    password    VARCHAR(100) NOT NULL,
    id_role     INT UNSIGNED NOT NULL,
    CONSTRAINT pk_employee PRIMARY KEY (id_employee),
    CONSTRAINT uq_employee_login UNIQUE (login),
    CONSTRAINT fk_employee_role FOREIGN KEY (id_role)
        REFERENCES role (id_role) ON UPDATE CASCADE ON DELETE RESTRICT
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Пациенты (клиенты центра). Логин — фамилия, пароль — номер полиса ОМС.
-- ---------------------------------------------------------------------
CREATE TABLE patient (
    id_patient    INT UNSIGNED NOT NULL AUTO_INCREMENT,
    full_name     VARCHAR(150) NOT NULL,
    phone         VARCHAR(30)  NOT NULL,
    policy_number VARCHAR(20)  NOT NULL,
    birth_date    DATE         NOT NULL,
    email         VARCHAR(100) NULL,
    CONSTRAINT pk_patient PRIMARY KEY (id_patient),
    CONSTRAINT uq_patient_policy UNIQUE (policy_number)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Смены работы сотрудников центра
-- ---------------------------------------------------------------------
CREATE TABLE shift (
    id_shift   INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name       VARCHAR(30)  NOT NULL,
    start_time TIME         NOT NULL,
    end_time   TIME         NOT NULL,
    CONSTRAINT pk_shift PRIMARY KEY (id_shift),
    CONSTRAINT uq_shift_name UNIQUE (name),
    CONSTRAINT chk_shift_hours CHECK (start_time < end_time)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Статус сотрудника на рабочем месте
-- ---------------------------------------------------------------------
CREATE TABLE doctor_status (
    id_status    INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name         VARCHAR(50)  NOT NULL,
    is_available TINYINT(1)   NOT NULL,
    CONSTRAINT pk_doctor_status PRIMARY KEY (id_status),
    CONSTRAINT uq_doctor_status_name UNIQUE (name),
    CONSTRAINT chk_doctor_status_flag CHECK (is_available IN (0, 1))
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Тип посещения (вид оплаты / основание приёма)
-- ---------------------------------------------------------------------
CREATE TABLE visit_type (
    id_visit_type INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name          VARCHAR(50)  NOT NULL,
    CONSTRAINT pk_visit_type PRIMARY KEY (id_visit_type),
    CONSTRAINT uq_visit_type_name UNIQUE (name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Статус записи на посещение
-- ---------------------------------------------------------------------
CREATE TABLE visit_status (
    id_visit_status INT UNSIGNED NOT NULL AUTO_INCREMENT,
    name            VARCHAR(50)  NOT NULL,
    CONSTRAINT pk_visit_status PRIMARY KEY (id_visit_status),
    CONSTRAINT uq_visit_status_name UNIQUE (name)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Сотрудники центра (врачи) — карточки витрины
-- ---------------------------------------------------------------------
CREATE TABLE doctor (
    id_doctor     INT UNSIGNED NOT NULL AUTO_INCREMENT,
    full_name     VARCHAR(150) NOT NULL,
    position      VARCHAR(80)  NOT NULL,
    image_path    VARCHAR(255) NULL,
    id_shift      INT UNSIGNED NOT NULL,
    id_visit_type INT UNSIGNED NOT NULL,
    id_status     INT UNSIGNED NOT NULL,
    CONSTRAINT pk_doctor PRIMARY KEY (id_doctor),
    CONSTRAINT uq_doctor_name UNIQUE (full_name),
    CONSTRAINT fk_doctor_shift FOREIGN KEY (id_shift)
        REFERENCES shift (id_shift) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_doctor_visit_type FOREIGN KEY (id_visit_type)
        REFERENCES visit_type (id_visit_type) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_doctor_status FOREIGN KEY (id_status)
        REFERENCES doctor_status (id_status) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_doctor_shift (id_shift),
    INDEX ix_doctor_position (position)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Записи на посещение
-- ---------------------------------------------------------------------
CREATE TABLE visit (
    id_visit         INT UNSIGNED NOT NULL AUTO_INCREMENT,
    id_patient       INT UNSIGNED NOT NULL,
    id_doctor        INT UNSIGNED NOT NULL,
    id_employee      INT UNSIGNED NULL,
    record_date      DATE         NULL,
    visit_date       DATE         NOT NULL,
    visit_time       TIME         NOT NULL,
    id_visit_type    INT UNSIGNED NULL,
    is_primary       TINYINT(1)   NOT NULL DEFAULT 1,
    id_visit_status  INT UNSIGNED NOT NULL,
    comment          VARCHAR(255) NULL,
    CONSTRAINT pk_visit PRIMARY KEY (id_visit),
    CONSTRAINT chk_visit_primary CHECK (is_primary IN (0, 1)),
    CONSTRAINT uq_visit_slot UNIQUE (id_doctor, visit_date, visit_time),
    CONSTRAINT fk_visit_patient FOREIGN KEY (id_patient)
        REFERENCES patient (id_patient) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_visit_doctor FOREIGN KEY (id_doctor)
        REFERENCES doctor (id_doctor) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_visit_employee FOREIGN KEY (id_employee)
        REFERENCES employee (id_employee) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_visit_type FOREIGN KEY (id_visit_type)
        REFERENCES visit_type (id_visit_type) ON UPDATE CASCADE ON DELETE RESTRICT,
    CONSTRAINT fk_visit_status FOREIGN KEY (id_visit_status)
        REFERENCES visit_status (id_visit_status) ON UPDATE CASCADE ON DELETE RESTRICT,
    INDEX ix_visit_patient (id_patient),
    INDEX ix_visit_doctor (id_doctor),
    INDEX ix_visit_date (visit_date)
) ENGINE = InnoDB;

-- ---------------------------------------------------------------------
-- Представление: карточка сотрудника для витрины
-- ---------------------------------------------------------------------
CREATE VIEW v_doctor_card AS
SELECT d.id_doctor,
       d.full_name,
       d.position,
       d.image_path,
       sh.name                                   AS shift_name,
       sh.start_time,
       sh.end_time,
       TIME_FORMAT(sh.start_time, '%H:%i')        AS start_text,
       TIME_FORMAT(sh.end_time, '%H:%i')          AS end_text,
       vt.name                                   AS visit_type,
       ds.name                                   AS status_name,
       ds.is_available,
       CONCAT(TIME_FORMAT(sh.start_time, '%H:%i'), '–',
              TIME_FORMAT(sh.end_time, '%H:%i'))  AS work_hours
FROM doctor d
         JOIN shift sh ON sh.id_shift = d.id_shift
         JOIN visit_type vt ON vt.id_visit_type = d.id_visit_type
         JOIN doctor_status ds ON ds.id_status = d.id_status;

-- ---------------------------------------------------------------------
-- Представление: записи на посещение с расшифровкой
-- ---------------------------------------------------------------------
CREATE VIEW v_visit_summary AS
SELECT v.id_visit,
       v.record_date,
       v.visit_date,
       v.visit_time,
       v.is_primary,
       v.comment,
       p.id_patient,
       p.full_name                AS patient_name,
       p.policy_number,
       p.phone                    AS patient_phone,
       d.id_doctor,
       d.full_name                AS doctor_name,
       d.position                 AS doctor_position,
       sh.name                    AS shift_name,
       TIME_FORMAT(sh.start_time, '%H:%i') AS start_text,
       TIME_FORMAT(sh.end_time, '%H:%i')   AS end_text,
       COALESCE(e.full_name, '—') AS employee_name,
       COALESCE(vt.name, '—')     AS visit_type,
       vs.name                    AS status_name,
       CASE WHEN v.is_primary = 1 THEN 'Первичное' ELSE 'Повторное' END AS primary_text
FROM visit v
         JOIN patient p ON p.id_patient = v.id_patient
         JOIN doctor d ON d.id_doctor = v.id_doctor
         JOIN shift sh ON sh.id_shift = d.id_shift
         JOIN visit_status vs ON vs.id_visit_status = v.id_visit_status
         LEFT JOIN employee e ON e.id_employee = v.id_employee
         LEFT JOIN visit_type vt ON vt.id_visit_type = v.id_visit_type;
