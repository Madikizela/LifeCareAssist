namespace RuralHealthcare.Core.Entities;

public class Medication
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Dosage { get; set; } = string.Empty;
    public string Frequency { get; set; } = string.Empty; // daily, twice_daily, weekly, etc.
    public List<TimeOnly> ReminderTimes { get; set; } = new();
    public DateTime StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public string? Instructions { get; set; }
    public DateTime CreatedAt { get; set; }
    
    // Navigation
    public Patient Patient { get; set; } = null!;
    public ICollection<MedicationLog> Logs { get; set; } = new List<MedicationLog>();
}

public class MedicationLog
{
    public Guid Id { get; set; }
    public Guid MedicationId { get; set; }
    public DateTime ScheduledTime { get; set; }
    public DateTime? TakenTime { get; set; }
    public bool WasTaken { get; set; }
    public string? Notes { get; set; }
    public Guid? RecordedByUserId { get; set; }
    
    public Medication Medication { get; set; } = null!;
}

public class MedicationAdherenceAlert
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid MedicationId { get; set; }
    public int ConsecutiveMissedDoses { get; set; }
    public string AlertLevel { get; set; } = "patient"; // patient, caregiver, clinic
    public bool SmsSent { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }

    public Patient Patient { get; set; } = null!;
    public Medication Medication { get; set; } = null!;
}
