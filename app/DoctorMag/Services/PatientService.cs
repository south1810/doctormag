using DoctorMag.Data;
using DoctorMag.Models;
using MySqlConnector;

namespace DoctorMag.Services;

internal static class PatientService
{
    /// <summary>Поиск пациента по номеру полиса ОМС.</summary>
    public static Patient? FindByPolicy(string policy)
    {
        const string sql = """
            SELECT id_patient, full_name, phone, policy_number, birth_date, email
            FROM patient
            WHERE policy_number = @policy
            LIMIT 1
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@policy", policy.Trim());
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new Patient(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetDateTime(4),
            reader.IsDBNull(5) ? null : reader.GetString(5));
    }

    public static int Count()
    {
        using var connection = Database.Open();
        using var command = new MySqlCommand("SELECT COUNT(*) FROM patient", connection);
        return Convert.ToInt32(command.ExecuteScalar());
    }
}
