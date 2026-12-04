namespace RuralHealthcare.Core.Entities;

public class AuditLog
{
    public Guid Id { get; set; }
    public Guid? UserId { get; set; }
    public string? UserEmail { get; set; }
    public string? UserName { get; set; }              // Denormalized — avoids JOIN on every audit query
    public string Action { get; set; } = string.Empty;        // e.g. "PatientViewed", "RecordEdited", "PasswordReset"
    public string ResourceType { get; set; } = string.Empty;  // e.g. "Patient", "User", "Appointment"
    public Guid? ResourceId { get; set; }
    public string? IpAddress { get; set; }
    public string? Details { get; set; }                      // JSON payload
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public User? User { get; set; }
}
