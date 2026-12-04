using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Services.BackgroundJobs;

public class StockForecastJob
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly ILogger<StockForecastJob> _logger;
    private const int AlertThresholdDays = 14;

    public StockForecastJob(
        ApplicationDbContext context,
        INotificationService notificationService,
        ILogger<StockForecastJob> logger)
    {
        _context = context;
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task Execute()
    {
        _logger.LogInformation("Starting stock forecast job");

        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .ToListAsync();

        // Remove old forecasts
        var oldForecasts = await _context.StockForecasts
            .Where(f => f.ForecastGeneratedAt < DateTime.UtcNow.AddDays(-7))
            .ToListAsync();
        _context.StockForecasts.RemoveRange(oldForecasts);

        var alertCount = 0;
        foreach (var clinic in clinics)
        {
            foreach (var item in clinic.MedicationStock)
            {
                // Calculate average daily consumption from appointment logs (simple estimate)
                var avgDailyConsumption = await EstimateDailyConsumption(clinic.Id, item.Name);
                var daysUntilStockout = avgDailyConsumption > 0
                    ? (int)(item.Quantity / avgDailyConsumption)
                    : 999;

                var forecast = new MedicationStockForecast
                {
                    Id = Guid.NewGuid(),
                    ClinicId = clinic.Id,
                    MedicationName = item.Name,
                    CurrentStock = item.Quantity,
                    AverageDailyConsumption = avgDailyConsumption,
                    DaysUntilStockout = daysUntilStockout,
                    PredictedStockoutDate = daysUntilStockout < 999
                        ? DateTime.UtcNow.AddDays(daysUntilStockout)
                        : null,
                    RecommendedReorderQuantity = (int)(avgDailyConsumption * 30),
                    ForecastGeneratedAt = DateTime.UtcNow
                };

                _context.StockForecasts.Add(forecast);

                // Send alert if running low
                if (daysUntilStockout <= AlertThresholdDays && !item.InStock)
                {
                    var clinicAdmins = await _context.Users
                        .Where(u => u.ClinicId == clinic.Id && u.Role == "clinic_admin" && u.IsActive)
                        .ToListAsync();

                    foreach (var admin in clinicAdmins.Where(a => a.PhoneNumber != null))
                    {
                        await _notificationService.SendSmsAsync(
                            admin.PhoneNumber!,
                            $"⚠️ Stock Alert: {item.Name} at {clinic.Name} will run out in {daysUntilStockout} days. " +
                            $"Recommend ordering {forecast.RecommendedReorderQuantity} units.");
                        alertCount++;
                    }
                }
            }
        }

        await _context.SaveChangesAsync();
        _logger.LogInformation("Stock forecast complete. Sent {Count} alerts", alertCount);
    }

    private async Task<double> EstimateDailyConsumption(Guid clinicId, string medicationName)
    {
        // Look at how many active patients at this clinic are on this medication
        var activePatientCount = await _context.Medications
            .Include(m => m.Patient)
            .Where(m => m.IsActive &&
                       m.Patient.ClinicId == clinicId &&
                       m.Name.Contains(medicationName))
            .CountAsync();

        // Simple model: 1 unit per patient per day
        return activePatientCount * 1.0;
    }
}
