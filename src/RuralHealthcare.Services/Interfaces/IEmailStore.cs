namespace RuralHealthcare.Services.Interfaces;

public class EmailMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string To { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    public string From { get; set; } = string.Empty;
}

public interface IEmailStore
{
    Task StoreEmailAsync(EmailMessage email);
    Task<List<EmailMessage>> GetEmailsAsync(string? toEmail = null);
    Task<EmailMessage?> GetEmailAsync(string id);
    Task ClearEmailsAsync();
}