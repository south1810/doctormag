using DoctorMag.Data;
using DoctorMag.Models;
using MySqlConnector;

namespace DoctorMag.Services;

internal static class AuthService
{
    /// <summary>Вход сотрудника центра по логину и паролю.</summary>
    public static Employee? AuthenticateEmployee(string login, string password)
    {
        const string sql = """
            SELECT e.id_employee, e.full_name, e.position, e.login, r.name
            FROM employee e
                     JOIN role r ON r.id_role = e.id_role
            WHERE e.login = @login AND e.password = @password
            LIMIT 1
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@login", login.Trim());
        command.Parameters.AddWithValue("@password", password);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new Employee(reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.GetString(3), reader.GetString(4));
    }

    /// <summary>Вход пациента: логин — фамилия, пароль — номер полиса ОМС.</summary>
    public static Patient? AuthenticatePatient(string surname, string policy)
    {
        const string sql = """
            SELECT id_patient, full_name, phone, policy_number, birth_date, email
            FROM patient
            WHERE policy_number = @policy
              AND full_name LIKE CONCAT(@surname, '%')
            LIMIT 1
            """;

        using var connection = Database.Open();
        using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@surname", surname.Trim());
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
}
