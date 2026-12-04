namespace RuralHealthcare.Core.Entities;

public class VitalSign
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid? RecordedByUserId { get; set; }   // null = self-recorded via app
    public DateTime RecordedAt { get; set; }

    public int? SystolicBp { get; set; }
    public int? DiastolicBp { get; set; }
    public double? PulseRate { get; set; }
    public double? Temperature { get; set; }
    public double? BloodGlucose { get; set; }
    public double? Weight { get; set; }
    public double? OxygenSaturation { get; set; }
    public string? Notes { get; set; }

    // Alert flag — set by background service when value is out of safe range
    public bool IsAbnormal { get; set; } = false;
    public string? AbnormalReason { get; set; }

    public Patient Patient { get; set; } = null!;
}
