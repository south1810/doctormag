namespace DoctorMag.Data;

/// <summary>Активная сессия: сотрудник, пациент или гость.</summary>
internal static class Session
{
    public static Models.Employee? Employee { get; private set; }

    public static Models.Patient? Patient { get; private set; }

    public static bool IsGuest => Employee is null && Patient is null;

    public static bool IsStaff => Employee is not null;

    public static void SignInEmployee(Models.Employee employee)
    {
        Employee = employee;
        Patient = null;
    }

    public static void SignInPatient(Models.Patient patient)
    {
        Patient = patient;
        Employee = null;
    }

    public static void SignInAsGuest()
    {
        Employee = null;
        Patient = null;
    }

    public static void SignOut()
    {
        Employee = null;
        Patient = null;
    }

    /// <summary>Подпись пользователя для правого верхнего угла.</summary>
    public static string Caption => Employee is not null
        ? $"{Employee.FullName}\n{Employee.RoleName}"
        : Patient is not null
            ? $"{Patient.FullName}\nПациент"
            : "Гость\nпросмотр сотрудников";
}
