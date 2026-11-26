namespace DoctorMag.Models;

/// <summary>Сотрудник центра (пользователь системы).</summary>
internal sealed record Employee(int Id, string FullName, string Position, string Login, string RoleName)
{
    public bool CanManageVisits =>
        string.Equals(RoleName, "Сотрудник регистратуры", StringComparison.OrdinalIgnoreCase)
        || string.Equals(RoleName, "Администратор", StringComparison.OrdinalIgnoreCase);
}

/// <summary>Пациент (клиент центра).</summary>
internal sealed record Patient(int Id, string FullName, string Phone, string PolicyNumber,
    DateTime BirthDate, string? Email)
{
    public string Surname => FullName.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? FullName;
}

/// <summary>Сотрудник центра в витрине.</summary>
internal sealed record Doctor(
    int Id,
    string FullName,
    string Position,
    string? ImagePath,
    string ShiftName,
    string StartText,
    string EndText,
    string VisitType,
    string StatusName,
    bool IsAvailable)
{
    public bool IsAbsent => !IsAvailable;

    public string WorkHours => $"{StartText}–{EndText}";

    public TimeSpan StartTime => TimeSpan.Parse(StartText);

    public TimeSpan EndTime => TimeSpan.Parse(EndText);

    public string SearchText =>
        $"{FullName} {Position} {ShiftName} {VisitType} {StatusName} {WorkHours}".ToLowerInvariant();
}

internal sealed record Shift(int Id, string Name, TimeSpan Start, TimeSpan End);

internal sealed record DoctorStatus(int Id, string Name, bool IsAvailable);

internal sealed record VisitType(int Id, string Name);

internal sealed record VisitStatus(int Id, string Name);

/// <summary>Запись на посещение в списке.</summary>
internal sealed record VisitSummary(
    int Id,
    DateTime? RecordDate,
    DateTime VisitDate,
    TimeSpan VisitTime,
    bool IsPrimary,
    string PatientName,
    string PolicyNumber,
    string PatientPhone,
    int DoctorId,
    string DoctorName,
    string DoctorPosition,
    string EmployeeName,
    string VisitType,
    string StatusName,
    string? Comment)
{
    public string VisitMoment => $"{VisitDate:dd.MM.yyyy} {VisitTime:hh\\:mm}";

    public string SearchText =>
        $"{Id} {PatientName} {PolicyNumber} {PatientPhone} {DoctorName} {DoctorPosition} " +
        $"{EmployeeName} {VisitType} {StatusName} {VisitMoment} {Comment} " +
        $"{(IsPrimary ? "первичное" : "повторное")}".ToLowerInvariant();
}
