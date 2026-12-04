namespace RuralHealthcare.Core.Entities;

public class PregnancyRecord
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public DateTime LastMenstrualPeriod { get; set; }
    public DateTime ExpectedDeliveryDate { get; set; }

    public bool IsHighRisk { get; set; } = false;
    public string? HighRiskReasons { get; set; }  // comma-separated
    public string Status { get; set; } = "active"; // active, delivered, lost

    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    public Patient Patient { get; set; } = null!;
    public ICollection<AntenatalVisit> AntenatalVisits { get; set; } = new List<AntenatalVisit>();
}

public class AntenatalVisit
{
    public Guid Id { get; set; }
    public Guid PregnancyId { get; set; }
    public int VisitNumber { get; set; }         // 1-8 per SA ANC protocol
    public DateTime ScheduledDate { get; set; }
    public DateTime? AttendedDate { get; set; }
    public bool Attended { get; set; } = false;
    public string? Notes { get; set; }

    public PregnancyRecord Pregnancy { get; set; } = null!;
}
