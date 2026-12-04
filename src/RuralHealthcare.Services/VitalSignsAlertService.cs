using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class VitalSignsAlertService : BackgroundService
{
    private readonly ILogger<VitalSignsAlertService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public VitalSignsAlertService(ILogger<VitalSignsAlertService> logger, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("VitalSignsAlertService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await CheckVitalSigns(); }
            catch (Exception ex) { _logger.LogError(ex, "Error in VitalSignsAlertService"); }
            await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
        }
    }

    private async Task CheckVitalSigns()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var since = DateTime.UtcNow.AddMinutes(-30);

        // Only fetch readings recorded in the last 30 minutes that haven't been flagged yet
        var recentReadings = await context.VitalSigns
            .Include(v => v.Patient)
            .Where(v => v.RecordedAt >= since && !v.IsAbnormal)
            .ToListAsync();

        foreach (var reading in recentReadings)
        {
            var alerts = new List<string>();

            if (reading.SystolicBp >= 180 || reading.DiastolicBp >= 110)
                alerts.Add($"CRITICAL: Blood pressure {reading.SystolicBp}/{reading.DiastolicBp} mmHg is dangerously high");

            if (reading.BloodGlucose >= 15)
                alerts.Add($"HIGH: Blood glucose {reading.BloodGlucose} mmol/L");

            if (reading.Temperature >= 39)
                alerts.Add($"FEVER: Temperature {reading.Temperature}°C");

            if (reading.OxygenSaturation is > 0 and <= 92)
                alerts.Add($"CRITICAL: Oxygen saturation {reading.OxygenSaturation}% is dangerously low");

            if (alerts.Count == 0) continue;

            reading.IsAbnormal = true;
            reading.AbnormalReason = string.Join("; ", alerts);

            var patient = reading.Patient;
            var alertMsg = $"Health Alert for {patient.FirstName}: " +
                           string.Join(". ", alerts) +
                           ". Please seek medical attention immediately.";

            if (!string.IsNullOrEmpty(patient.PhoneNumber))
                await notificationService.SendSmsAsync(patient.PhoneNumber, alertMsg, patient.PreferredLanguage);

            if (!string.IsNullOrEmpty(patient.EmergencyContactPhone))
                await notificationService.SendSmsAsync(patient.EmergencyContactPhone, alertMsg, patient.PreferredLanguage);

            _logger.LogWarning(
                "Vital sign alert for patient {PatientId}: {Reason}",
                patient.Id, reading.AbnormalReason);
        }

        await context.SaveChangesAsync();
    }
}
