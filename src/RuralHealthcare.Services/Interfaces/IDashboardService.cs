using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Services.Interfaces;

public class DashboardStats
{
    public int TotalPatients { get; set; }
    public int ActiveClinics { get; set; }
    public int TodayAppointments { get; set; }
    public int PendingEmergencies { get; set; }
    public double MedicationAdherenceRate { get; set; }
    public int MissedAppointmentsToday { get; set; }
    public int NewPatientsThisWeek { get; set; }
    public List<EmergencyCall> RecentEmergencies { get; set; } = new();
    public List<Patient> RecentPatients { get; set; } = new();
    public Dictionary<string, int> AppointmentsByDay { get; set; } = new();
    public Dictionary<string, int> EmergenciesByType { get; set; } = new();
}

public class MedicationAdherenceReport
{
    public Guid PatientId { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string MedicationName { get; set; } = string.Empty;
    public double AdherenceRate { get; set; }
    public int MissedDoses { get; set; }
    public int TotalDoses { get; set; }
    public DateTime LastTaken { get; set; }
}

public class ClinicPerformanceReport
{
    public Guid ClinicId { get; set; }
    public string ClinicName { get; set; } = string.Empty;
    public int TotalPatients { get; set; }
    public int AppointmentsThisMonth { get; set; }
    public double AverageWaitTime { get; set; }
    public int EmergencyCallsHandled { get; set; }
    public double PatientSatisfactionScore { get; set; }
}

public interface IDashboardService
{
    Task<DashboardStats> GetDashboardStatsAsync(Guid? clinicId = null);
    Task<List<MedicationAdherenceReport>> GetMedicationAdherenceReportAsync(DateTime? startDate = null, DateTime? endDate = null);
    Task<List<ClinicPerformanceReport>> GetClinicPerformanceReportAsync();
    Task<Dictionary<string, object>> GetEmergencyResponseAnalyticsAsync();
    Task<Dictionary<string, object>> GetPatientEngagementAnalyticsAsync();
}