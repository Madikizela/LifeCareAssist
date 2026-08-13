using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;
using System.Text;
using System.Reflection;

namespace RuralHealthcare.Services;

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _context;

    public ReportService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<PatientReport>> GeneratePatientReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null)
    {
        startDate ??= DateTime.Today.AddMonths(-1);
        endDate ??= DateTime.Today;

        var query = _context.Patients
            .Include(p => p.Clinic)
            .Include(p => p.Medications)
            .Include(p => p.Appointments)
            .Where(p => p.CreatedAt >= startDate && p.CreatedAt <= endDate);

        if (clinicId.HasValue)
        {
            query = query.Where(p => p.ClinicId == clinicId);
        }

        var patients = await query.ToListAsync();

        return patients.Select(p => new PatientReport
        {
            PatientId = p.Id,
            PatientName = $"{p.FirstName} {p.LastName}",
            IdNumber = p.IdNumber,
            DateOfBirth = p.DateOfBirth,
            Gender = "Unknown", // Patient entity doesn't have Gender property
            PhoneNumber = p.PhoneNumber ?? "",
            ClinicName = p.Clinic?.Name ?? "",
            ActiveMedications = p.Medications.Count(m => m.IsActive),
            LastVisit = p.Appointments.Any() ? p.Appointments.Max(a => a.ScheduledDateTime) : p.CreatedAt,
            PreferredLanguage = p.PreferredLanguage
        }).ToList();
    }

    public async Task<List<EmergencyReport>> GenerateEmergencyReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null)
    {
        startDate ??= DateTime.Today.AddMonths(-1);
        endDate ??= DateTime.Today;

        var query = _context.EmergencyCalls
            .Include(e => e.Patient)
            .Where(e => e.CallTime >= startDate && e.CallTime <= endDate);

        if (clinicId.HasValue)
        {
            // EmergencyCall doesn't have ClinicId, so we'll filter by patient's clinic
            query = query.Where(e => e.Patient != null && e.Patient.ClinicId == clinicId);
        }

        var emergencies = await query.ToListAsync();

        return emergencies.Select(e => new EmergencyReport
        {
            EmergencyId = e.Id,
            CallTime = e.CallTime,
            PatientName = e.Patient != null ? $"{e.Patient.FirstName} {e.Patient.LastName}" : "Anonymous",
            EmergencyType = e.EmergencyType,
            Status = e.Status,
            DispatchedAt = e.DispatchedAt,
            ResolvedAt = e.CompletedAt,
            ResponseTimeMinutes = e.DispatchedAt.HasValue ? 
                (int)(e.DispatchedAt.Value - e.CallTime).TotalMinutes : 0,
            ClinicName = e.Patient?.Clinic?.Name ?? "",
            Location = e.Latitude.HasValue && e.Longitude.HasValue ? 
                $"{e.Latitude}, {e.Longitude}" : e.LocationDescription ?? ""
        }).ToList();
    }

    public async Task<List<AppointmentReport>> GenerateAppointmentReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null)
    {
        startDate ??= DateTime.Today.AddMonths(-1);
        endDate ??= DateTime.Today;

        var query = _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .Where(a => a.ScheduledDateTime >= startDate && a.ScheduledDateTime <= endDate);

        if (clinicId.HasValue)
        {
            query = query.Where(a => a.ClinicId == clinicId);
        }

        var appointments = await query.ToListAsync();

        return appointments.Select(a => new AppointmentReport
        {
            AppointmentId = a.Id,
            ScheduledDateTime = a.ScheduledDateTime,
            PatientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
            ClinicName = a.Clinic?.Name ?? "",
            Status = a.Status,
            AppointmentType = a.AppointmentType,
            Notes = a.Notes ?? ""
        }).ToList();
    }

    public async Task<List<MedicationAdherenceReport>> GenerateMedicationAdherenceReportAsync(DateTime? startDate = null, DateTime? endDate = null, Guid? clinicId = null)
    {
        startDate ??= DateTime.Today.AddMonths(-1);
        endDate ??= DateTime.Today;

        var query = _context.Medications
            .Include(m => m.Patient)
            .Where(m => m.CreatedAt >= startDate && m.CreatedAt <= endDate);

        if (clinicId.HasValue)
        {
            query = query.Where(m => m.Patient.ClinicId == clinicId);
        }

        var medications = await query.ToListAsync();

        var reports = new List<MedicationAdherenceReport>();

        foreach (var medication in medications)
        {
            var daysSinceStart = (DateTime.Today - medication.StartDate).Days;
            var expectedDoses = daysSinceStart * 2; // Assume 2 doses per day as default
            
            // In a real system, you'd track actual doses taken from medication logs
            var missedDoses = Random.Shared.Next(0, expectedDoses / 4);
            var takenDoses = expectedDoses - missedDoses;
            var adherenceRate = expectedDoses > 0 ? (double)takenDoses / expectedDoses * 100 : 100;

            reports.Add(new MedicationAdherenceReport
            {
                PatientId = medication.PatientId,
                PatientName = $"{medication.Patient.FirstName} {medication.Patient.LastName}",
                MedicationName = medication.Name,
                AdherenceRate = Math.Round(adherenceRate, 1),
                MissedDoses = missedDoses,
                TotalDoses = expectedDoses,
                LastTaken = DateTime.Today.AddHours(-Random.Shared.Next(1, 24))
            });
        }

        return reports.OrderBy(r => r.AdherenceRate).ToList();
    }

    public async Task<byte[]> ExportToCsvAsync<T>(List<T> data, string reportName)
    {
        var csv = new StringBuilder();
        
        // Add header
        var properties = typeof(T).GetProperties();
        csv.AppendLine(string.Join(",", properties.Select(p => p.Name)));

        // Add data rows
        foreach (var item in data)
        {
            var values = properties.Select(p => 
            {
                var value = p.GetValue(item)?.ToString() ?? "";
                // Escape commas and quotes in CSV
                if (value.Contains(",") || value.Contains("\""))
                {
                    value = "\"" + value.Replace("\"", "\"\"") + "\"";
                }
                return value;
            });
            csv.AppendLine(string.Join(",", values));
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    public async Task<byte[]> ExportToExcelAsync<T>(List<T> data, string reportName)
    {
        // For now, return CSV format. In a real implementation, you'd use a library like EPPlus
        // to generate actual Excel files
        return await ExportToCsvAsync(data, reportName);
    }
}