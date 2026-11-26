USE `isp-45_dolgih_ka_clinic`;

SELECT '--- ТАБЛИЦЫ СХЕМЫ ---' AS section;
SELECT TABLE_NAME, TABLE_TYPE, TABLE_ROWS
FROM information_schema.TABLES
WHERE TABLE_SCHEMA = 'isp-45_dolgih_ka_clinic'
ORDER BY TABLE_TYPE, TABLE_NAME;

SELECT '--- СОТРУДНИКИ (ПОЛЬЗОВАТЕЛИ) ---' AS section;
SELECT e.id_employee, e.full_name, e.position, r.name AS role_name, e.login, e.password
FROM employee e JOIN role r ON r.id_role = e.id_role ORDER BY e.id_employee;

SELECT '--- СМЕНЫ И СТАТУСЫ ---' AS section;
SELECT (SELECT GROUP_CONCAT(CONCAT(name, ' ', TIME_FORMAT(start_time, '%H:%i'), '-',
        TIME_FORMAT(end_time, '%H:%i')) SEPARATOR '; ') FROM shift) AS shifts,
       (SELECT GROUP_CONCAT(CONCAT(name, ' (доступен: ', IF(is_available, 'да', 'нет'), ')')
        SEPARATOR '; ') FROM doctor_status) AS statuses,
       (SELECT GROUP_CONCAT(name SEPARATOR '; ') FROM visit_type) AS visit_types,
       (SELECT GROUP_CONCAT(name SEPARATOR '; ') FROM visit_status) AS visit_statuses;

SELECT '--- СОТРУДНИКИ ЦЕНТРА: СВОДКА ---' AS section;
SELECT COUNT(*) AS doctors,
       SUM(is_available) AS available,
       COUNT(*) - SUM(is_available) AS absent,
       SUM(image_path IS NOT NULL) AS with_photo,
       COUNT(DISTINCT position) AS directions
FROM v_doctor_card;

SELECT '--- ЗАПИСИ НА ПОСЕЩЕНИЕ ---' AS section;
SELECT id_visit, patient_name, doctor_name, doctor_position, visit_date, visit_time,
       visit_type, primary_text, status_name, employee_name
FROM v_visit_summary ORDER BY id_visit;

SELECT '--- ПРОВЕРКА ЦЕЛОСТНОСТИ ---' AS section;
SELECT (SELECT COUNT(*) FROM employee e LEFT JOIN role r ON r.id_role=e.id_role WHERE r.id_role IS NULL) AS emp_no_role,
       (SELECT COUNT(*) FROM doctor d LEFT JOIN shift s ON s.id_shift=d.id_shift WHERE s.id_shift IS NULL) AS doctor_no_shift,
       (SELECT COUNT(*) FROM doctor d LEFT JOIN doctor_status ds ON ds.id_status=d.id_status WHERE ds.id_status IS NULL) AS doctor_no_status,
       (SELECT COUNT(*) FROM doctor d LEFT JOIN visit_type vt ON vt.id_visit_type=d.id_visit_type WHERE vt.id_visit_type IS NULL) AS doctor_no_type,
       (SELECT COUNT(*) FROM visit v LEFT JOIN patient p ON p.id_patient=v.id_patient WHERE p.id_patient IS NULL) AS visit_no_patient,
       (SELECT COUNT(*) FROM visit v LEFT JOIN doctor d ON d.id_doctor=v.id_doctor WHERE d.id_doctor IS NULL) AS visit_no_doctor,
       (SELECT COUNT(*) FROM visit v LEFT JOIN visit_status s ON s.id_visit_status=v.id_visit_status WHERE s.id_visit_status IS NULL) AS visit_no_status;

SELECT '--- ПАЦИЕНТЫ (первые 5) ---' AS section;
SELECT id_patient, full_name, phone, policy_number, birth_date FROM patient ORDER BY id_patient LIMIT 5;

SELECT '--- ВНЕШНИЕ КЛЮЧИ ---' AS section;
SELECT k.TABLE_NAME, k.CONSTRAINT_NAME, k.REFERENCED_TABLE_NAME, r.DELETE_RULE
FROM information_schema.KEY_COLUMN_USAGE k
         JOIN information_schema.REFERENTIAL_CONSTRAINTS r
              ON r.CONSTRAINT_NAME = k.CONSTRAINT_NAME AND r.CONSTRAINT_SCHEMA = k.TABLE_SCHEMA
WHERE k.TABLE_SCHEMA = 'isp-45_dolgih_ka_clinic' AND k.REFERENCED_TABLE_NAME IS NOT NULL
ORDER BY k.TABLE_NAME, k.CONSTRAINT_NAME;
