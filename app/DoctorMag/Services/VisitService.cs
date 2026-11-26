using DoctorMag.Data;
using DoctorMag.Models;
using MySqlConnector;

namespace DoctorMag.Services;

internal static class VisitService
{
    public static List<VisitStatus> GetStatuses()
    {
        var result = new List<VisitStatus>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_visit_status, name FROM visit_status ORDER BY id_visit_status", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new VisitStatus(reader.GetInt32(0), reader.GetString(1)));
        }

        return result;
    }

    public static List<VisitSummary> GetAll(int? patientId = null)
    {
        var sql = """
            SELECT id_visit, record_date, visit_date, visit_time, is_primary,
                   patient_name, policy_number, patient_phone, id_doctor, doctor_name,
                   doctor_position, employee_name, visit_type, status_name, comment
            FROM v_visit_summary
            """;

        if (patientId.HasValue)
        {
            sql += " WHERE id_patient = @patient";
        }

        sql += " ORDER BY id_visit";

        var result = new List<VisitSummary>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        if (patientId.HasValue)
        {
            command.Parameters.AddWithValue("@patient", patientId.Value);
        }

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new VisitSummary(
                reader.GetInt32(0),
                reader.IsDBNull(1) ? null : reader.GetDateTime(1),
                reader.GetDateTime(2),
                (TimeSpan)reader.GetValue(3),
                reader.GetBoolean(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetInt32(8),
                reader.GetString(9),
                reader.GetString(10),
                reader.GetString(11),
                reader.GetString(12),
                reader.GetString(13),
                reader.IsDBNull(14) ? null : reader.GetString(14)));
        }

        return result;
    }

    public static int GetDefaultStatusId()
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_visit_status FROM visit_status WHERE name = 'Запланировано' LIMIT 1", connection);
        var value = command.ExecuteScalar();
        if (value is null)
        {
            throw new InvalidOperationException("В справочнике отсутствует статус «Запланировано».");
        }

        return Convert.ToInt32(value);
    }

    /// <summary>Свободно ли время приёма у сотрудника.</summary>
    public static bool IsSlotTaken(int doctorId, DateTime date, TimeSpan time)
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("""
            SELECT COUNT(*) FROM visit
            WHERE id_doctor = @doctor AND visit_date = @date AND visit_time = @time
            """, connection);
        command.Parameters.AddWithValue("@doctor", doctorId);
        command.Parameters.AddWithValue("@date", date.Date);
        command.Parameters.AddWithValue("@time", time);
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    /// <summary>
    /// Оформление записи. Номер формируется автоматически (+1 к максимальному),
    /// дата и время оформления подставляются в момент сохранения.
    /// </summary>
    public static int Create(int patientId, int doctorId, int employeeId, DateTime visitDate,
        TimeSpan visitTime, int? visitTypeId, bool isPrimary, string? comment)
    {
        using var connection = Database.Open();
        using var transaction = connection.BeginTransaction();

        var id = Convert.ToInt32(new MySqlCommand(
            "SELECT COALESCE(MAX(id_visit), 0) + 1 FROM visit FOR UPDATE",
            connection, transaction).ExecuteScalar());

        var statusId = Convert.ToInt32(new MySqlCommand(
            "SELECT id_visit_status FROM visit_status WHERE name = 'Запланировано' LIMIT 1",
            connection, transaction).ExecuteScalar());

        using (var command = new MySqlCommand("""
                   INSERT INTO visit (id_visit, id_patient, id_doctor, id_employee, record_date,
                                      visit_date, visit_time, id_visit_type, is_primary,
                                      id_visit_status, comment)
                   VALUES (@id, @patient, @doctor, @employee, @record,
                           @visit_date, @visit_time, @type, @primary, @status, @comment)
                   """, connection, transaction))
        {
            command.Parameters.AddWithValue("@id", id);
            command.Parameters.AddWithValue("@patient", patientId);
            command.Parameters.AddWithValue("@doctor", doctorId);
            command.Parameters.AddWithValue("@employee", employeeId);
            command.Parameters.AddWithValue("@record", DateTime.Today);
            command.Parameters.AddWithValue("@visit_date", visitDate.Date);
            command.Parameters.AddWithValue("@visit_time", visitTime);
            command.Parameters.AddWithValue("@type", (object?)visitTypeId ?? DBNull.Value);
            command.Parameters.AddWithValue("@primary", isPrimary ? 1 : 0);
            command.Parameters.AddWithValue("@status", statusId);
            command.Parameters.AddWithValue("@comment", (object?)comment ?? DBNull.Value);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
        return id;
    }
}
