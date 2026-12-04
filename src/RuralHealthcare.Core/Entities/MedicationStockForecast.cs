namespace RuralHealthcare.Core.Entities;

public class MedicationStockForecast
{
    public Guid Id { get; set; }
    public Guid ClinicId { get; set; }
    public string MedicationName { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public double AverageDailyConsumption { get; set; }
    public int DaysUntilStockout { get; set; }
    public DateTime? PredictedStockoutDate { get; set; }
    public int RecommendedReorderQuantity { get; set; }
    public DateTime ForecastGeneratedAt { get; set; } = DateTime.UtcNow;
    public bool AlertSent { get; set; } = false;

    public Clinic Clinic { get; set; } = null!;
}
