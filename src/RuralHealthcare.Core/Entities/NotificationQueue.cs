namespace RuralHealthcare.Core.Entities;

public class NotificationQueue
{
    public Guid Id { get; set; }
    public Guid? PatientId { get; set; }
    public string Type { get; set; } = "sms";           // sms, email, whatsapp
    public string Recipient { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Status { get; set; } = "pending";     // pending, sent, failed
    public int RetryCount { get; set; } = 0;
    public DateTime ScheduledFor { get; set; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public string? ErrorMessage { get; set; }

    public Patient? Patient { get; set; }
}
