using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Services.BackgroundJobs;

public class PatientRiskScoringJob
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PatientRiskScoringJob> _logger;

    public PatientRiskScoringJob(ApplicationDbContext context, ILogger<PatientRiskScoringJob> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task Execute()
    {
        _logger.LogInformation("Starting patient risk scoring job");

        var patients = await _context.Patients
            .Include(p => p.Medications)
            .Include(p => p.Appointments)
            .Include(p => p.VitalSigns)
            .ToListAsync();

        var updated = 0;
        foreach (var patient in patients)
        {
            var score = await CalculateRiskScore(patient);
            if (patient.RiskScore != score)
            {
                patient.RiskScore = score;
                patient.RiskScoreCalculatedAt = DateTime.UtcNow;
                updated++;
            }
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Updated {Count} patient risk scores", updated);
    }

    private async Task<int> CalculateRiskScore(Core.Entities.Patient patient)
    {
        var score = 0;

        // Chronic conditions (base risk)
        if (patient.ChronicConditions.Any(c =>
            c.Contains("HIV") || c.Contains("Diabetes") || c.Contains("Hypertension")))
            score += 20;

        // Medication adherence (last 30 days)
        var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);
        var medicationLogs = await _context.MedicationLogs
            .Where(l => patient.Medications.Select(m => m.Id).Contains(l.MedicationId) &&
                       l.ScheduledTime >= thirtyDaysAgo)
            .ToListAsync();

        if (medicationLogs.Any())
        {
            var missedCount = medicationLogs.Count(l => !l.WasTaken);
            var adherenceRate = 1.0 - (missedCount / (double)medicationLogs.Count);
            if (adherenceRate < 0.7) score += 25;
            else if (adherenceRate < 0.85) score += 15;
        }

        // Missed appointments
        var missedAppts = patient.Appointments.Count(a => a.Status == "missed" &&
            a.ScheduledDateTime >= thirtyDaysAgo);
        score += Math.Min(missedAppts * 10, 20);

        // Abnormal vitals (last reading)
        var lastVital = patient.VitalSigns
            .OrderByDescending(v => v.RecordedAt)
            .FirstOrDefault();
        if (lastVital?.IsAbnormal == true)
            score += 15;

        // Days since last CHW visit
        var lastVisit = await _context.CommunityHealthWorkerVisits
            .Where(v => v.PatientId == patient.Id)
            .OrderByDescending(v => v.VisitDate)
            .FirstOrDefaultAsync();

        if (lastVisit == null || (DateTime.UtcNow - lastVisit.VisitDate).Days > 90)
            score += 20;

        return Math.Min(score, 100);
    }
}
