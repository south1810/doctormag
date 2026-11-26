using DoctorMag.Data;
using DoctorMag.Models;
using MySqlConnector;

namespace DoctorMag.Services;

/// <summary>Справочники и витрина сотрудников центра.</summary>
internal static class DoctorService
{
    public static List<Doctor> GetAll()
    {
        const string sql = """
            SELECT id_doctor, full_name, position, image_path, shift_name,
                   start_text, end_text, visit_type, status_name, is_available
            FROM v_doctor_card
            ORDER BY id_doctor
            """;

        var result = new List<Doctor>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Doctor(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetString(7),
                reader.GetString(8),
                reader.GetBoolean(9)));
        }

        return result;
    }

    public static List<Shift> GetShifts()
    {
        var result = new List<Shift>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_shift, name, start_time, end_time FROM shift ORDER BY start_time", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new Shift(reader.GetInt32(0), reader.GetString(1),
                (TimeSpan)reader.GetValue(2), (TimeSpan)reader.GetValue(3)));
        }

        return result;
    }

    public static List<DoctorStatus> GetStatuses()
    {
        var result = new List<DoctorStatus>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_status, name, is_available FROM doctor_status ORDER BY id_status", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new DoctorStatus(reader.GetInt32(0), reader.GetString(1), reader.GetBoolean(2)));
        }

        return result;
    }

    public static List<VisitType> GetVisitTypes()
    {
        var result = new List<VisitType>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT id_visit_type, name FROM visit_type ORDER BY id_visit_type", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new VisitType(reader.GetInt32(0), reader.GetString(1)));
        }

        return result;
    }

    /// <summary>Направления (должности) сотрудников для фильтра.</summary>
    public static List<string> GetPositions()
    {
        var result = new List<string>();
        using var connection = Database.Open();
        using var command = new MySqlCommand(
            "SELECT DISTINCT position FROM doctor ORDER BY position", connection);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }
}
