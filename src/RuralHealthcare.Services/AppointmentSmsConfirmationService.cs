using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services;

public class AppointmentSmsConfirmationService : BackgroundService
{
    private readonly ILogger<AppointmentSmsConfirmationService> _logger;
    private readonly IServiceProvider _serviceProvider;

    public AppointmentSmsConfirmationService(
        ILogger<AppointmentSmsConfirmationService> logger,
        IServiceProvider serviceProvider)
    {
        _logger = logger;
        _serviceProvider = serviceProvider;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AppointmentSmsConfirmationService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            // Schedule the next run at 18:00 local time
            var now = DateTime.Now;
            var nextRun = DateTime.Today.AddHours(18);
            if (now >= nextRun) nextRun = nextRun.AddDays(1);
            var delay = nextRun - now;

            await Task.Delay(delay, stoppingToken);

            if (stoppingToken.IsCancellationRequested) break;

            try { await SendTomorrowReminders(); }
            catch (Exception ex) { _logger.LogError(ex, "Error in AppointmentSmsConfirmationService"); }
        }
    }

    private async Task SendTomorrowReminders()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();

        var tomorrow = DateTime.Today.AddDays(1);

        var appointments = await context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .Where(a => a.Status == "scheduled"
                     && a.ScheduledDateTime.Date == tomorrow
                     && !a.Reminder1DaySent)
            .ToListAsync();

        foreach (var appt in appointments)
        {
            if (string.IsNullOrEmpty(appt.Patient.PhoneNumber)) continue;

            var msg = $"LifeCare: Appointment tomorrow {appt.ScheduledDateTime:HH:mm} at " +
                      $"{appt.Clinic?.Name ?? "clinic"}. " +
                      $"Reply 1 to confirm, 2 to cancel. Ref:{appt.Id.ToString()[..8]}";

            await notificationService.SendSmsAsync(
                appt.Patient.PhoneNumber, msg, appt.Patient.PreferredLanguage);

            appt.Reminder1DaySent = true;
            _logger.LogInformation("SMS reminder sent for appointment {Id}", appt.Id);
        }

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Called by the SMS webhook controller when a patient replies.
    /// "1" confirms the nearest scheduled appointment for tomorrow; "2" cancels it.
    /// </summary>
    public static async Task HandleSmsReply(
        ApplicationDbContext context, string fromPhone, string message)
    {
        var normalized = message.Trim();
        var tomorrow = DateTime.Today.AddDays(1);

        var appt = await context.Appointments
            .Include(a => a.Patient)
            .Where(a => a.Status == "scheduled"
                     && a.ScheduledDateTime.Date == tomorrow
                     && a.Patient.PhoneNumber == fromPhone)
            .OrderByDescending(a => a.ScheduledDateTime)
            .FirstOrDefaultAsync();

        if (appt == null) return;

        if (normalized == "1")      appt.Status = "confirmed";
        else if (normalized == "2") appt.Status = "cancelled";

        await context.SaveChangesAsync();
    }
}
