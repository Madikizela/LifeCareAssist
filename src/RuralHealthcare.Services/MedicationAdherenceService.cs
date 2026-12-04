using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class MedicationAdherenceService : BackgroundService
{
    private readonly ILogger<MedicationAdherenceService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public MedicationAdherenceService(ILogger<MedicationAdherenceService> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MedicationAdherenceService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await CheckMedicationAdherence(); }
            catch (Exception ex) { _logger.LogError(ex, "Error in MedicationAdherenceService"); }
            await Task.Delay(TimeSpan.FromMinutes(15), stoppingToken);
        }
    }

    private async Task CheckMedicationAdherence()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var now = DateTime.UtcNow;
        var today = now.Date;

        // Get all active medications with today's logs eagerly loaded
        var medications = await context.Medications
            .Include(m => m.Patient)
            .Include(m => m.Logs.Where(l => l.ScheduledTime.Date == today))
            .Where(m => m.IsActive && m.Patient != null)
            .ToListAsync();

        foreach (var med in medications)
        {
            // Check if any reminder time has passed in the last 60 minutes and no taken log exists
            var missedToday = med.ReminderTimes.Any(rt =>
            {
                var scheduledUtc = today.Add(rt.ToTimeSpan());
                return scheduledUtc <= now.AddMinutes(-15) &&
                       scheduledUtc >= now.AddMinutes(-60) &&
                       !med.Logs.Any(l => l.ScheduledTime.Date == today && l.WasTaken);
            });

            if (!missedToday) continue;

            // Count consecutive days with missed/absent doses (today + last 2 days)
            var recentLogs = await context.MedicationLogs
                .Where(l => l.MedicationId == med.Id && l.ScheduledTime.Date >= today.AddDays(-3))
                .OrderByDescending(l => l.ScheduledTime)
                .ToListAsync();

            int missedCount = 0;
            for (int i = 0; i < 3; i++)
            {
                var dayLogs = recentLogs.Where(l => l.ScheduledTime.Date == today.AddDays(-i)).ToList();
                if (dayLogs.Count == 0 || dayLogs.All(l => !l.WasTaken)) missedCount++;
                else break;
            }

            var patient = med.Patient;

            if (missedCount >= 3)
            {
                // Create a clinic-level alert if none is currently open
                var existingAlert = await context.MedicationAdherenceAlerts
                    .FirstOrDefaultAsync(a => a.MedicationId == med.Id && a.ResolvedAt == null);

                if (existingAlert == null)
                {
                    context.MedicationAdherenceAlerts.Add(new RuralHealthcare.Core.Entities.MedicationAdherenceAlert
                    {
                        Id = Guid.NewGuid(),
                        PatientId = patient.Id,
                        MedicationId = med.Id,
                        ConsecutiveMissedDoses = missedCount,
                        AlertLevel = "clinic",
                        CreatedAt = DateTime.UtcNow
                    });
                    await context.SaveChangesAsync();
                    _logger.LogWarning(
                        "Clinic alert raised: patient {Patient} missed {Med} for {Days} consecutive day(s)",
                        patient.FirstName, med.Name, missedCount);
                }

                // Also notify the patient directly
                if (!string.IsNullOrEmpty(patient.PhoneNumber))
                {
                    await notificationService.SendSmsAsync(
                        patient.PhoneNumber,
                        $"ALERT: You have missed your {med.Name} for {missedCount} days. Please contact your clinic.",
                        patient.PreferredLanguage);
                }
            }
            else if (missedCount >= 2 && !string.IsNullOrEmpty(patient.EmergencyContactPhone))
            {
                // Notify caregiver after 2 consecutive missed doses
                await notificationService.SendSmsAsync(
                    patient.EmergencyContactPhone,
                    $"Alert: {patient.FirstName} {patient.LastName} has missed their {med.Name} for {missedCount} days.",
                    patient.PreferredLanguage);
            }
        }
    }
}
