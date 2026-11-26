"""Формирование SQL-файла импорта данных медцентра из xlsx заказчика."""
import os
import re
import datetime
import openpyxl

BASE = r"C:\Users\Admin\Desktop\задание 4\Сессия 1"
OUT = r"C:\Users\Admin\Desktop\session_4\db\02_data.sql"

problems = []


def q(value):
    if value is None:
        return "NULL"
    return "'" + str(value).replace("\\", "\\\\").replace("'", "''") + "'"


def s(value):
    if value is None:
        return None
    return re.sub(r"\s+", " ", str(value)).strip() or None


def rows_of(path):
    wb = openpyxl.load_workbook(path, data_only=True)
    ws = wb.worksheets[0]
    data = []
    for row in ws.iter_rows(values_only=True):
        if all(c is None or str(c).strip() == "" for c in row):
            continue
        data.append(row)
    wb.close()
    return data[0], data[1:]


def check(condition, message):
    if not condition:
        problems.append(message)


# ---------------------------------------------------------------- сотрудники
head, rows = rows_of(os.path.join(BASE, "users_import.xlsx"))
employees = []
for r in rows:
    fio, position, login, password = s(r[0]), s(r[1]), s(r[2]), s(r[3])
    employees.append((fio, position, login, password))

ROLE_BY_POSITION = {
    "Сотрудник регистратуры": "Сотрудник регистратуры",
    "Администратор": "Администратор",
    "Главный врач": "Администратор",
    "Заведующая отделения": "Администратор",
    "Секретарь Главного врача": "Сотрудник регистратуры",
}
roles = ["Администратор", "Сотрудник регистратуры"]
for e in employees:
    check(e[1] in ROLE_BY_POSITION, f"неизвестная должность: {e[1]}")

logins = [e[2] for e in employees]
check(len(logins) == len(set(logins)), "дублируются логины сотрудников")

# ---------------------------------------------------------------- пациенты
head, rows = rows_of(os.path.join(BASE, "Пациенты_import.xlsx"))
patients = []
for r in rows:
    fio, phone, policy, birth, email = s(r[0]), s(r[1]), s(r[2]), r[3], s(r[4])
    patients.append({
        "fio": fio, "phone": phone, "policy": policy,
        "birth": birth, "email": email,
    })

policies = [p["policy"] for p in patients]
check(len(policies) == len(set(policies)), "дублируются номера полисов")
duplicate_emails = {e for e in [p["email"] for p in patients] if e and
                    [p["email"] for p in patients].count(e) > 1}
if duplicate_emails:
    print("Повторяющиеся адреса почты пациентов (разрешены схемой):", len(duplicate_emails))

patients_by_name = {p["fio"]: i for i, p in enumerate(patients, 1)}
patients_by_policy = {p["policy"]: i for i, p in enumerate(patients, 1)}

# ---------------------------------------------------------------- врачи
head, rows = rows_of(os.path.join(BASE, "Import", "Врачи_import.xlsx"))

SHIFT_BY_HOURS = {
    ("08:00", "12:00"): ("1 Смена", "08:00:00", "12:00:00"),
    ("12:00", "16:00"): ("2 Смена", "12:00:00", "16:00:00"),
    ("16:00", "20:00"): ("3 Смена", "16:00:00", "20:00:00"),
}
SHIFT_BY_NUMBER = {
    "1": ("1 Смена", "08:00:00", "12:00:00"),
    "2": ("2 Смена", "12:00:00", "16:00:00"),
    "3": ("3 Смена", "16:00:00", "20:00:00"),
}

shifts = {}
statuses = []
visit_types = []
doctors = []
for r in rows:
    fio, position, schedule, visit_type, status, photo = (
        s(r[0]), s(r[1]), s(r[2]), s(r[3]), s(r[4]), s(r[5]))

    schedule = (schedule or "").replace(" ", "")
    hours = re.search(r"(\d{1,2}):(\d{2})-(\d{1,2}):(\d{2})", schedule)
    shift_number = re.search(r"(\d)Смена", schedule)

    if hours:
        key = (f"{int(hours.group(1)):02d}:{hours.group(2)}",
               f"{int(hours.group(3)):02d}:{hours.group(4)}")
        check(key in SHIFT_BY_HOURS, f"неизвестные часы работы: {schedule!r}")
        shift = SHIFT_BY_HOURS.get(key)
    elif shift_number:
        shift = SHIFT_BY_NUMBER.get(shift_number.group(1))
        check(shift is not None, f"неизвестная смена: {schedule!r}")
    else:
        shift = None

    check(shift is not None, f"не разобран режим работы {fio}: {schedule!r}")
    if shift is None:
        shift = SHIFT_BY_NUMBER["1"]

    shifts[shift[0]] = (shift[1], shift[2])
    if visit_type not in visit_types:
        visit_types.append(visit_type)
    if status not in statuses:
        statuses.append(status)

    doctors.append({
        "fio": fio, "position": position, "shift": shift[0],
        "visit_type": visit_type, "status": status, "photo": photo,
    })

check(len({d["fio"] for d in doctors}) == len(doctors), "дублируются ФИО врачей")

STATUS_AVAILABLE = {"Присутствует": 1, "В отпуске": 0, "В командировке": 0}

# ---------------------------------------------------------------- посещения
head, rows = rows_of(os.path.join(BASE, "Посещение_import.xlsx"))
VISIT_TYPES = ["По полису ОМС", "По направлению", "Платное", "Срочное"]

visits = []
today = datetime.date.today()
for r in rows:
    patient, doctor, record_date, visit_date, visit_time, visit_type = (
        s(r[0]), s(r[1]), r[2], r[3], r[4], s(r[5]))

    check(patient in patients_by_name, f"пациент не найден: {patient!r}")
    doctor_names = {d["fio"] for d in doctors}
    check(doctor in doctor_names, f"врач не найден: {doctor!r}")

    is_primary = 1
    type_name = None
    if visit_type:
        parts = [p.strip() for p in visit_type.split(",") if p.strip()]
        for part in parts:
            low = part.lower()
            if low == "первичное":
                is_primary = 1
            elif low == "повторное":
                is_primary = 0
            elif part.lower() in [t.lower() for t in VISIT_TYPES]:
                type_name = next(t for t in VISIT_TYPES if t.lower() == part.lower())
            else:
                problems.append(f"неизвестный тип посещения: {part!r}")

    if isinstance(visit_date, datetime.datetime):
        visit_date = visit_date.date()
    status = "Завершено" if visit_date < today else "Запланировано"

    visits.append({
        "patient": patient,
        "doctor": doctor,
        "record_date": record_date,
        "visit_date": visit_date,
        "visit_time": visit_time,
        "visit_type": type_name,
        "is_primary": is_primary,
        "status": status,
    })

if problems:
    print("НАЙДЕНЫ ПРОБЛЕМЫ:")
    for p in problems[:30]:
        print("  -", p)
    raise SystemExit("импорт остановлен")

# ---------------------------------------------------------------- SQL
lines = []
add = lines.append
add("-- =====================================================================")
add("--  Импорт данных заказчика в схему isp-45_dolgih_ka_clinic")
add("--  Источники: users_import.xlsx, Пациенты_import.xlsx,")
add("--             Import/Врачи_import.xlsx, Посещение_import.xlsx")
add(f"--  Сформировано: {datetime.datetime.now():%d.%m.%Y %H:%M}")
add("-- =====================================================================")
add("USE `isp-45_dolgih_ka_clinic`;")
add("START TRANSACTION;")
add("")

add("-- Роли")
add("INSERT INTO role (id_role, name) VALUES")
add(",\n".join(f"    ({i + 1}, {q(n)})" for i, n in enumerate(roles)) + ";")
add("")

add("-- Сотрудники (пользователи системы)")
add("INSERT INTO employee (id_employee, full_name, position, login, password, id_role) VALUES")
values = []
for i, (fio, position, login, password) in enumerate(employees, 1):
    role_id = roles.index(ROLE_BY_POSITION[position]) + 1
    values.append(f"    ({i}, {q(fio)}, {q(position)}, {q(login)}, {q(password)}, {role_id})")
add(",\n".join(values) + ";")
add("")

add("-- Пациенты")
add("INSERT INTO patient (id_patient, full_name, phone, policy_number, birth_date, email) VALUES")
values = []
for i, p in enumerate(patients, 1):
    birth = p["birth"]
    birth = birth.strftime("%Y-%m-%d") if isinstance(birth, (datetime.datetime, datetime.date)) else str(birth)[:10]
    values.append(f"    ({i}, {q(p['fio'])}, {q(p['phone'])}, {q(p['policy'])}, '{birth}', {q(p['email'])})")
add(",\n".join(values) + ";")
add("")

shift_order = ["1 Смена", "2 Смена", "3 Смена"]
shift_order = [s for s in shift_order if s in shifts] + [s for s in shifts if s not in shift_order]
add("-- Смены работы")
add("INSERT INTO shift (id_shift, name, start_time, end_time) VALUES")
values = []
for i, name in enumerate(shift_order, 1):
    start, end = shifts[name]
    values.append(f"    ({i}, {q(name)}, '{start}', '{end}')")
add(",\n".join(values) + ";")
add("")

status_order = ["Присутствует", "В отпуске", "В командировке"]
status_order = [s for s in status_order if s in statuses] + [s for s in statuses if s not in status_order]
add("-- Статусы сотрудников на рабочем месте")
add("INSERT INTO doctor_status (id_status, name, is_available) VALUES")
values = []
for i, name in enumerate(status_order, 1):
    values.append(f"    ({i}, {q(name)}, {STATUS_AVAILABLE.get(name, 0)})")
add(",\n".join(values) + ";")
add("")

type_order = [t for t in VISIT_TYPES if t in visit_types] + [t for t in visit_types if t not in VISIT_TYPES]
add("-- Типы посещения")
add("INSERT INTO visit_type (id_visit_type, name) VALUES")
add(",\n".join(f"    ({i + 1}, {q(n)})" for i, n in enumerate(type_order)) + ";")
add("")

add("-- Статусы записей на посещение")
visit_statuses = ["Запланировано", "Завершено", "Отменено"]
add("INSERT INTO visit_status (id_visit_status, name) VALUES")
add(",\n".join(f"    ({i + 1}, {q(n)})" for i, n in enumerate(visit_statuses)) + ";")
add("")

add("-- Врачи (сотрудники центра)")
add("INSERT INTO doctor (id_doctor, full_name, position, image_path, id_shift, id_visit_type, id_status) VALUES")
values = []
for i, d in enumerate(doctors, 1):
    values.append(
        f"    ({i}, {q(d['fio'])}, {q(d['position'])}, {q(d['photo'])}, "
        f"{shift_order.index(d['shift']) + 1}, {type_order.index(d['visit_type']) + 1}, "
        f"{status_order.index(d['status']) + 1})")
add(",\n".join(values) + ";")
add("")

add("-- Записи на посещение")
add("INSERT INTO visit (id_visit, id_patient, id_doctor, id_employee, record_date,")
add("                   visit_date, visit_time, id_visit_type, is_primary, id_visit_status, comment) VALUES")
values = []
doctor_index = {d["fio"]: i for i, d in enumerate(doctors, 1)}
for i, v in enumerate(visits, 1):
    record = v["record_date"]
    if isinstance(record, (datetime.datetime, datetime.date)):
        record = "'" + record.strftime("%Y-%m-%d") + "'"
    elif record in (None, ""):
        record = "NULL"
    else:
        record = "'" + str(record)[:10] + "'"

    visit_date = v["visit_date"]
    visit_date = visit_date.strftime("%Y-%m-%d") if isinstance(visit_date, (datetime.datetime, datetime.date)) else str(visit_date)[:10]

    time = v["visit_time"]
    if isinstance(time, (datetime.time, datetime.datetime)):
        time = time.strftime("%H:%M:%S")
    else:
        time = str(time)

    visit_type_id = type_order.index(v["visit_type"]) + 1 if v["visit_type"] else "NULL"
    status_id = visit_statuses.index(v["status"]) + 1

    values.append(
        f"    ({i}, {patients_by_name[v['patient']]}, {doctor_index[v['doctor']]}, NULL, {record}, "
        f"'{visit_date}', '{time}', {visit_type_id}, {v['is_primary']}, {status_id}, NULL)")
add(",\n".join(values) + ";")
add("")

add("COMMIT;")
add("")
add("-- Контрольные суммы импорта")
add("SELECT 'role' AS entity, COUNT(*) AS rows_loaded FROM role")
add("UNION ALL SELECT 'employee', COUNT(*) FROM employee")
add("UNION ALL SELECT 'patient', COUNT(*) FROM patient")
add("UNION ALL SELECT 'shift', COUNT(*) FROM shift")
add("UNION ALL SELECT 'doctor_status', COUNT(*) FROM doctor_status")
add("UNION ALL SELECT 'visit_type', COUNT(*) FROM visit_type")
add("UNION ALL SELECT 'visit_status', COUNT(*) FROM visit_status")
add("UNION ALL SELECT 'doctor', COUNT(*) FROM doctor")
add("UNION ALL SELECT 'visit', COUNT(*) FROM visit;")

with open(OUT, "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(lines) + "\n")

print("сотрудники:", len(employees))
print("пациенты:", len(patients))
print("смены:", shift_order, shifts)
print("статусы:", status_order)
print("типы посещения:", type_order)
print("врачи:", len(doctors), "| без фото:", sum(1 for d in doctors if not d["photo"]))
print("посещения:", len(visits), "| первичных:", sum(v["is_primary"] for v in visits))
print("SQL записан:", OUT)
