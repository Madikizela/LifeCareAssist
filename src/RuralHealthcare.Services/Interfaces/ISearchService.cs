using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Services.Interfaces;

public class SearchResult<T>
{
    public List<T> Results { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}

public class PatientSearchCriteria
{
    public string? Name { get; set; }
    public string? IdNumber { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Gender { get; set; }
    public DateTime? DateOfBirthFrom { get; set; }
    public DateTime? DateOfBirthTo { get; set; }
    public Guid? ClinicId { get; set; }
    public string? PreferredLanguage { get; set; }
    public List<string>? MedicalConditions { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class MedicationSearchCriteria
{
    public string? Name { get; set; }
    public string? PatientName { get; set; }
    public bool? IsActive { get; set; }
    public DateTime? StartDateFrom { get; set; }
    public DateTime? StartDateTo { get; set; }
    public Guid? ClinicId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class AppointmentSearchCriteria
{
    public string? PatientName { get; set; }
    public string? Status { get; set; }
    public string? AppointmentType { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public Guid? ClinicId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ClinicSearchCriteria
{
    public string? Name { get; set; }
    public string? Address { get; set; }
    public List<string>? Services { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? RadiusKm { get; set; }
    public bool? IsActive { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public interface ISearchService
{
    Task<SearchResult<Patient>> SearchPatientsAsync(PatientSearchCriteria criteria);
    Task<SearchResult<Medication>> SearchMedicationsAsync(MedicationSearchCriteria criteria);
    Task<SearchResult<Appointment>> SearchAppointmentsAsync(AppointmentSearchCriteria criteria);
    Task<SearchResult<Clinic>> SearchClinicsAsync(ClinicSearchCriteria criteria);
    Task<List<Patient>> QuickSearchPatientsAsync(string query, int limit = 10);
    Task<List<Clinic>> FindNearestClinicsAsync(double latitude, double longitude, int limit = 10);
    Task<List<Clinic>> FindClinicsWithMedicationAsync(string medicationName, double? latitude = null, double? longitude = null);
}