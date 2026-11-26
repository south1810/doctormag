using DoctorMag.Data;
using DoctorMag.Services;
using MySqlConnector;

namespace DoctorMag.Tools;

/// <summary>
/// Сквозная проверка сценария «оформление записи на посещение»:
/// создаёт запись, читает её обратно, сверяет данные и удаляет тестовую запись.
/// Запуск: DoctorMag.exe --selftest &lt;файл-отчёта&gt;.
/// </summary>
internal static class SelfTest
{
    public static void Run(string reportPath)
    {
        var report = new List<string>();
        void Log(string message)
        {
            report.Add(message);
            Console.WriteLine(message);
        }

        var employee = AuthService.AuthenticateEmployee("Boge", "GlaS6F");
        if (employee is null)
        {
            Log("ОШИБКА: авторизация сотрудника регистратуры не выполнена.");
            return;
        }

        Log($"Авторизация: {employee.FullName}, роль {employee.RoleName}");

        var doctors = DoctorService.GetAll();
        var available = doctors.Where(d => d.IsAvailable).ToList();
        var doctor = available.First();
        var patient = PatientService.FindByPolicy("4827673995134360");
        if (patient is null)
        {
            Log("ОШИБКА: пациент не найден.");
            return;
        }

        var before = VisitService.GetAll();
        Log($"Записей до теста: {before.Count}");
        Log($"Сотрудник центра: {doctor.FullName}, {doctor.ShiftName} {doctor.WorkHours}");
        Log($"Пациент: {patient.FullName}, полис {patient.PolicyNumber}");

        var date = DateTime.Today.AddDays(3);
        var time = doctor.StartTime;
        if (VisitService.IsSlotTaken(doctor.Id, date, time))
        {
            time = doctor.StartTime.Add(TimeSpan.FromMinutes(30));
        }

        var type = DoctorService.GetVisitTypes().First(t => t.Name == doctor.VisitType);
        var id = VisitService.Create(patient.Id, doctor.Id, employee.Id, date, time, type.Id,
            true, "Автотест: оформление записи");
        Log($"Создана запись №{id} на {date:dd.MM.yyyy} {time:hh\\:mm}");

        var created = VisitService.GetAll().FirstOrDefault(v => v.Id == id);
        if (created is null)
        {
            Log("ОШИБКА: созданная запись не найдена в представлении v_visit_summary.");
            return;
        }

        Log($"Прочитано: {created.PatientName}, {created.DoctorName}, {created.DoctorPosition}, " +
            $"{created.VisitMoment}, тип {created.VisitType}, {(created.IsPrimary ? "первичное" : "повторное")}, " +
            $"статус {created.StatusName}, оформил {created.EmployeeName}");

        var checks = new (string Name, bool Ok)[]
        {
            ("Номер записи = максимальный + 1", created.Id == before.Max(v => v.Id) + 1),
            ("Пациент сохранён", created.PatientName == patient.FullName),
            ("Сотрудник центра сохранён", created.DoctorName == doctor.FullName),
            ("Дата посещения сохранена", created.VisitDate == date.Date),
            ("Время посещения сохранено", created.VisitTime == time),
            ("Тип посещения сохранён", created.VisitType == type.Name),
            ("Признак первичности сохранён", created.IsPrimary),
            ("Статус записи «Запланировано»", created.StatusName == "Запланировано"),
            ("Оформивший сотрудник сохранён", created.EmployeeName == employee.FullName),
            ("Занятое время определяется", VisitService.IsSlotTaken(doctor.Id, date, time))
        };

        foreach (var (name, ok) in checks)
        {
            Log($"{(ok ? "OK  " : "FAIL")} {name}");
        }

        Delete(id);
        Log($"Тестовая запись №{id} удалена. Записей после теста: {VisitService.GetAll().Count}");

        File.WriteAllLines(reportPath, report);
        Application.Exit();
    }

    private static void Delete(int id)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("DELETE FROM visit WHERE id_visit = @id", connection);
        command.Parameters.AddWithValue("@id", id);
        command.ExecuteNonQuery();
    }
}
