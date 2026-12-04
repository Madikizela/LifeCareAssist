using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services.BackgroundJobs;

public class AppointmentReminderJob
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<AppointmentReminderJob> _logger;

    public AppointmentReminderJob(
        ApplicationDbContext context,
        INotificationService notificationService,
        ILogger<AppointmentReminderJob> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Execute()
    {
        _logger.LogInformation("Starting appointment reminder job");

        var tomorrow = DateTime.Today.AddDays(1);
        var dayAfterTomorrow = tomorrow.AddDays(1);

        var appointments = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .Where(a =>
                a.Status == "scheduled" &&
                a.ScheduledDateTime.Date == tomorrow)
            .ToListAsync();

        var sent = 0;
        foreach (var appt in appointments)
        {
            try
            {
                var message = $"Reminder: You have an appointment tomorrow at {appt.ScheduledDateTime:t} " +
                             $"at {appt.Clinic?.Name ?? "the clinic"}. " +
                             $"Type: {appt.AppointmentType}. Reply CANCEL to cancel.";

                await _notificationService.SendSmsAsync(
                    appt.Patient.PhoneNumber,
                    message);

                sent++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send reminder for appointment {Id}", appt.Id);
            }
        }

        _logger.LogInformation("Sent {Count} appointment reminders", sent);
    }
}
