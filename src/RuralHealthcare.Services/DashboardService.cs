using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class DashboardService : IDashboardService
{
    private readonly ApplicationDbContext _context;

    public DashboardService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<DashboardStats> GetDashboardStatsAsync(Guid? clinicId = null)
    {
        var today = DateTime.Today;
        var weekAgo = today.AddDays(-7);

        var patientsQuery = _context.Patients.AsQueryable();
        var appointmentsQuery = _context.Appointments.AsQueryable();
        var emergenciesQuery = _context.EmergencyCalls.AsQueryable();

        if (clinicId.HasValue)
        {
            patientsQuery = patientsQuery.Where(p => p.ClinicId == clinicId);
            appointmentsQuery = appointmentsQuery.Where(a => a.ClinicId == clinicId);
            // EmergencyCall doesn't have ClinicId, filter by patient's clinic
            emergenciesQuery = emergenciesQuery.Where(e => e.Patient != null && e.Patient.ClinicId == clinicId);
        }

        var stats = new DashboardStats
        {
            TotalPatients = await patientsQuery.CountAsync(),
            ActiveClinics = await _context.Clinics.CountAsync(c => c.IsActive),
            TodayAppointments = await appointmentsQuery
                .CountAsync(a => a.ScheduledDateTime.Date == today),
            PendingEmergencies = await emergenciesQuery
                .CountAsync(e => e.Status == "pending" || e.Status == "dispatched"),
            NewPatientsThisWeek = await patientsQuery
                .CountAsync(p => p.CreatedAt >= weekAgo),
            MissedAppointmentsToday = await appointmentsQuery
                .CountAsync(a => a.ScheduledDateTime.Date == today && a.Status == "missed")
        };

        // Calculate medication adherence rate
        var totalMedications = await _context.Medications.CountAsync();
        if (totalMedications > 0)
        {
            // This is a simplified calculation - in reality you'd track actual medication taking
            var adherentMedications = await _context.Medications
                .CountAsync(m => m.IsActive); // Assuming active means being taken
            stats.MedicationAdherenceRate = (double)adherentMedications / totalMedications * 100;
        }

        // Recent emergencies
        stats.RecentEmergencies = await emergenciesQuery
            .OrderByDescending(e => e.CallTime)
            .Take(5)
            .ToListAsync();

        // Recent patients
        stats.RecentPatients = await patientsQuery
            .OrderByDescending(p => p.CreatedAt)
            .Take(5)
            .ToListAsync();

        // Appointments by day (last 7 days)
        for (int i = 6; i >= 0; i--)
        {
            var date = today.AddDays(-i);
            var count = await appointmentsQuery
                .CountAsync(a => a.ScheduledDateTime.Date == date);
            stats.AppointmentsByDay[date.ToString("MMM dd")] = count;
        }

        // Emergencies by type
        var emergencyTypes = await emergenciesQuery
            .GroupBy(e => e.EmergencyType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();

        foreach (var type in emergencyTypes)
        {
            stats.EmergenciesByType[type.Type] = type.Count;
        }

        return stats;
    }

    public async Task<List<MedicationAdherenceReport>> GetMedicationAdherenceReportAsync(DateTime? startDate = null, DateTime? endDate = null)
    {
        startDate ??= DateTime.Today.AddDays(-30);
        endDate ??= DateTime.Today;

        var medications = await _context.Medications
            .Include(m => m.Patient)
            .Where(m => m.CreatedAt >= startDate && m.CreatedAt <= endDate)
            .ToListAsync();

        var reports = new List<MedicationAdherenceReport>();

        foreach (var medication in medications)
        {
            // This is a simplified calculation - in a real system you'd track actual doses taken
            var daysSinceStart = (DateTime.Today - medication.StartDate).Days;
            var expectedDoses = daysSinceStart * 2; // Assume 2 doses per day as default
            var missedDoses = Random.Shared.Next(0, expectedDoses / 4); // Simulate missed doses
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

    public async Task<List<ClinicPerformanceReport>> GetClinicPerformanceReportAsync()
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .ToListAsync();

        var reports = new List<ClinicPerformanceReport>();
        var thisMonth = DateTime.Today.AddDays(-30);

        foreach (var clinic in clinics)
        {
            var patientCount = await _context.Patients
                .CountAsync(p => p.ClinicId == clinic.Id);

            var appointmentsThisMonth = await _context.Appointments
                .CountAsync(a => a.ClinicId == clinic.Id && a.ScheduledDateTime >= thisMonth);

            var emergencyCallsHandled = await _context.EmergencyCalls
                .CountAsync(e => e.Patient != null && e.Patient.ClinicId == clinic.Id && e.CallTime >= thisMonth);

            reports.Add(new ClinicPerformanceReport
            {
                ClinicId = clinic.Id,
                ClinicName = clinic.Name,
                TotalPatients = patientCount,
                AppointmentsThisMonth = appointmentsThisMonth,
                AverageWaitTime = Random.Shared.Next(15, 45), // Simulate wait time
                EmergencyCallsHandled = emergencyCallsHandled,
                PatientSatisfactionScore = Math.Round(Random.Shared.NextDouble() * 2 + 3, 1) // 3-5 rating
            });
        }

        return reports.OrderByDescending(r => r.PatientSatisfactionScore).ToList();
    }

    public async Task<Dictionary<string, object>> GetEmergencyResponseAnalyticsAsync()
    {
        var lastMonth = DateTime.Today.AddDays(-30);
        
        var emergencies = await _context.EmergencyCalls
            .Where(e => e.CallTime >= lastMonth)
            .ToListAsync();

        var analytics = new Dictionary<string, object>
        {
            ["TotalEmergencies"] = emergencies.Count,
            ["AverageResponseTime"] = emergencies.Any() ? 
                emergencies.Average(e => Random.Shared.Next(8, 25)) : 0, // Simulate response time in minutes
            ["EmergenciesByHour"] = emergencies
                .GroupBy(e => e.CallTime.Hour)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            ["EmergenciesByType"] = emergencies
                .GroupBy(e => e.EmergencyType)
                .ToDictionary(g => g.Key, g => g.Count()),
            ["ResolutionRate"] = emergencies.Any() ?
                Math.Round((double)emergencies.Count(e => e.Status == "completed") / emergencies.Count * 100, 1) : 0
        };

        return analytics;
    }

    public async Task<Dictionary<string, object>> GetPatientEngagementAnalyticsAsync()
    {
        var lastMonth = DateTime.Today.AddDays(-30);
        
        var patients = await _context.Patients
            .Include(p => p.Appointments)
            .Include(p => p.Medications)
            .ToListAsync();

        var analytics = new Dictionary<string, object>
        {
            ["TotalActivePatients"] = patients.Count,
            ["NewPatientsLastMonth"] = patients.Count(p => p.CreatedAt >= lastMonth),
            ["PatientsWithAppointments"] = patients.Count(p => p.Appointments.Any()),
            ["PatientsOnMedication"] = patients.Count(p => p.Medications.Any(m => m.IsActive)),
            ["AverageAge"] = patients.Any() ? Math.Round(patients.Average(p => 
                DateTime.Today.Year - p.DateOfBirth.Year), 1) : 0,
            ["GenderDistribution"] = new Dictionary<string, int>
            {
                ["Unknown"] = patients.Count // Since Patient doesn't have Gender property
            },
            ["LanguagePreferences"] = patients
                .GroupBy(p => p.PreferredLanguage)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        return analytics;
    }
}