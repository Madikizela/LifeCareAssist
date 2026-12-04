using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class PregnancyReminderService : BackgroundService
{
    private readonly ILogger<PregnancyReminderService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public PregnancyReminderService(
        ILogger<PregnancyReminderService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PregnancyReminderService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ProcessPregnancyReminders(); }
            catch (Exception ex) { _logger.LogError(ex, "Error in PregnancyReminderService"); }
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }

    private async Task ProcessPregnancyReminders()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var today = DateTime.Today;

        var pregnancies = await context.PregnancyRecords
            .Include(p => p.Patient)
            .Include(p => p.AntenatalVisits)
            .Where(p => p.Status == "active")
            .ToListAsync();

        foreach (var pregnancy in pregnancies)
        {
            var patient = pregnancy.Patient;
            if (string.IsNullOrEmpty(patient.PhoneNumber)) continue;

            int weeksPregnant = (int)((today - pregnancy.LastMenstrualPeriod).TotalDays / 7);

            // SA ANC protocol: visits at gestational weeks 12, 16, 20, 26, 30, 34, 36, 38
            int[] visitWeeks = { 12, 16, 20, 26, 30, 34, 36, 38 };

            for (int i = 0; i < visitWeeks.Length; i++)
            {
                var visitWeek = visitWeeks[i];
                var existingVisit = pregnancy.AntenatalVisits.FirstOrDefault(v => v.VisitNumber == i + 1);

                // Send a reminder one week before the scheduled visit if it hasn't been attended
                if (weeksPregnant == visitWeek - 1 && (existingVisit == null || !existingVisit.Attended))
                {
                    var msg = $"LifeCare: ANC visit #{i + 1} due next week " +
                              $"(week {visitWeek} of pregnancy). Please book at your clinic.";
                    await notificationService.SendSmsAsync(
                        patient.PhoneNumber, msg, patient.PreferredLanguage);
                }
            }

            // Flag as high-risk when 2 or more visits were missed
            int missedVisits = pregnancy.AntenatalVisits
                .Count(v => !v.Attended && v.ScheduledDate < today);

            if (missedVisits >= 2 && !pregnancy.IsHighRisk)
            {
                pregnancy.IsHighRisk = true;
                pregnancy.HighRiskReasons =
                    (pregnancy.HighRiskReasons ?? "") + "Missed 2+ ANC visits;";

                await notificationService.SendSmsAsync(
                    patient.PhoneNumber,
                    "URGENT: You have missed 2 or more antenatal care visits. " +
                    "Please visit your clinic as soon as possible.",
                    patient.PreferredLanguage);
            }

            // Postnatal check-up reminder at 6 weeks (42 days) after expected delivery date
            if (today == pregnancy.ExpectedDeliveryDate.AddDays(42))
            {
                await notificationService.SendSmsAsync(
                    patient.PhoneNumber,
                    "LifeCare: Time for your 6-week postnatal check-up. " +
                    "Please visit your clinic to ensure you and your baby are healthy.",
                    patient.PreferredLanguage);
            }
        }

        await context.SaveChangesAsync();
    }
}
