namespace RuralHealthcare.Core.Entities;

public class Referral
{
    public Guid Id { get; set; }
    public Guid PatientId { get; set; }
    public Guid? FromClinicId { get; set; }
    public Guid? ToClinicId { get; set; }
    public Guid? CreatedByUserId { get; set; }                  // User who created the referral
    public string ReferralCode { get; set; } = string.Empty;    // Unique alphanumeric for QR scanning
    public string Reason { get; set; } = string.Empty;
    public string? SpecialtyRequired { get; set; }
    public string Status { get; set; } = "pending";             // pending, completed, expired, cancelled
    public DateTime ReferralDate { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public DateTime? AcceptedAt { get; set; }                   // When destination clinic accepted
    public DateTime? ExpiresAt { get; set; }
    public string? Notes { get; set; }
    public string? CompletionNotes { get; set; }
    public bool IsUrgent { get; set; } = false;
    public string UrgencyLevel { get; set; } = "routine";       // routine, urgent, emergency
    public string? ClinicalSummary { get; set; }                // Clinical summary and diagnosis
    public string? CurrentMedications { get; set; }             // JSON or comma-separated list
    public string? Allergies { get; set; }                      // Known allergies
    public string? QrCode { get; set; }                         // Base64 encoded QR code image
    public string? Outcome { get; set; }                        // Treatment outcome after referral
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Patient Patient { get; set; } = null!;
    public Clinic? FromClinic { get; set; }
    public Clinic? ToClinic { get; set; }
    public User? CreatedBy { get; set; }
}
