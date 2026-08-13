namespace RuralHealthcare.Services.Interfaces;

public class PatientReport
{
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public int ActiveMedications { get; set; }
    public DateTime LastVisit { get; set; }
    public string PreferredLanguage { get; set; } = string.Empty;
}

public class EmergencyReport
{
    public Guid EmergencyId { get; set; }
    public DateTime CallTime { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string EmergencyType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? DispatchedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public int ResponseTimeMinutes { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
}

public class AppointmentReport
{
    public Guid AppointmentId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string ClinicName { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string AppointmentType { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
}

public interface IReportService
{
    Task<List<PatientReport>> GeneratePatientReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null);
    Task<List<EmergencyReport>> GenerateEmergencyReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null);
    Task<List<AppointmentReport>> GenerateAppointmentReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null);
    Task<List<MedicationAdherenceReport>> GenerateMedicationAdherenceReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null);
    Task<byte[]> ExportToCsvAsync<T>(List<T> data, string reportName);
    Task<byte[]> ExportToExcelAsync<T>(List<T> data, string reportName);
}