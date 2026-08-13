using Microsoft.Extensions.Configuration;
using RuralHealthcare.Services.Interfaces;
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Logging;

namespace RuralHealthcare.Services;

public class EmailService : IEmailService
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SendWelcomeEmailAsync(string email, string firstName, string temporaryPassword)
    {
        var subject = "Welcome to Rural Healthcare Platform";
        var baseUrl = _configuration["App:PublicBaseUrl"] ?? "http://localhost:5000";
        var loginUrl = $"{baseUrl}/login";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2>Welcome to Rural Healthcare Platform</h2>
                <p>Hello {firstName},</p>
                <p>Your account has been created successfully. Please use the following credentials to login:</p>
                
                <div style='background-color: #f5f5f5; padding: 15px; border-radius: 5px; margin: 20px 0;'>
                    <p><strong>Username (Email):</strong> {email}</p>
                    <p><strong>Temporary Password:</strong> {temporaryPassword}</p>
                </div>
                
                <p><strong>Important:</strong> You will be required to change your password on first login.</p>
                
                
                <p>Login URL: <a href='{loginUrl}'>{loginUrl}</a></p>
                
                <p>If you have any questions, please contact your system administrator.</p>
                
                <p>Best regards,<br/>Rural Healthcare Platform Team</p>
            </body>
            </html>
        ";

        await SendEmailAsync(email, subject, body);
    }

    public async Task SendPasswordResetEmailAsync(string email, string resetToken)
    {
        var subject = "Password Reset Request - Rural Healthcare Platform";
        var baseUrl = _configuration["App:PublicBaseUrl"] ?? "http://localhost:5000";
        var resetUrl = $"{baseUrl}/account/resetpassword?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(resetToken)}";
        
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto; padding: 20px;'>
                <div style='background-color: #f8f9fa; padding: 20px; border-radius: 8px; border-left: 4px solid #007bff;'>
                    <h2 style='color: #007bff; margin-top: 0;'>🔐 Password Reset Request</h2>
                    <p>Hello,</p>
                    <p>You have requested to reset your password for your Rural Healthcare Platform account.</p>
                    
                    <div style='background-color: white; padding: 15px; border-radius: 5px; margin: 20px 0; border: 1px solid #dee2e6;'>
                        <p style='margin: 0; font-weight: bold;'>Click the button below to reset your password:</p>
                        <div style='text-align: center; margin: 20px 0;'>
                            <a href='{resetUrl}' style='background-color: #007bff; color: white; padding: 12px 24px; text-decoration: none; border-radius: 5px; display: inline-block; font-weight: bold;'>Reset Password</a>
                        </div>
                        <p style='margin: 0; font-size: 12px; color: #6c757d;'>Or copy and paste this link: <br/><a href='{resetUrl}'>{resetUrl}</a></p>
                    </div>
                    
                    <div style='background-color: #fff3cd; padding: 10px; border-radius: 5px; border-left: 4px solid #ffc107; margin: 20px 0;'>
                        <p style='margin: 0; font-size: 14px;'><strong>⚠️ Important:</strong> This link will expire in 1 hour for security reasons.</p>
                    </div>
                    
                    <p>If you did not request this password reset, please ignore this email. Your password will remain unchanged.</p>
                    
                    <hr style='border: none; border-top: 1px solid #dee2e6; margin: 20px 0;'/>
                    <p style='font-size: 12px; color: #6c757d; margin: 0;'>
                        Best regards,<br/>
                        Rural Healthcare Platform Team<br/>
                        <em>Serving South African Communities</em>
                    </p>
                </div>
            </body>
            </html>
        ";

        await SendEmailAsync(email, subject, body);
    }

    public async Task SendEmergencyAlertEmailAsync(string email, string patientName, string emergencyType)
    {
        var subject = $"🚨 EMERGENCY ALERT - {patientName}";
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif;'>
                <h2 style='color: red;'>🚨 EMERGENCY ALERT</h2>
                <p><strong>Patient:</strong> {patientName}</p>
                <p><strong>Emergency Type:</strong> {emergencyType}</p>
                <p><strong>Time:</strong> {DateTime.UtcNow:yyyy-MM-dd HH:mm} UTC</p>
                <p>Emergency services have been notified.</p>
            </body>
            </html>
        ";

        await SendEmailAsync(email, subject, body);
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var provider = _configuration["EmailProvider:Provider"] ?? "SMTP";
        var fromEmail = _configuration["EmailProvider:FromEmail"] ?? "noreply@ruralhealthcare.org.za";
        var fromName = _configuration["EmailProvider:FromName"] ?? "Rural Healthcare Platform";

        if (provider.Equals("SMTP", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                await SendViaSmtpAsync(to, subject, body, fromEmail, fromName);
                _logger.LogInformation("Email sent successfully to {Email}", to);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", to);
                throw new InvalidOperationException($"Failed to send email to {to}: {ex.Message}", ex);
            }
        }

        // Fallback: log to console (should not happen in production)
        _logger.LogWarning("Email provider not configured properly. Email would be sent to: {Email}", to);
        throw new InvalidOperationException("Email provider not configured. Please configure SMTP settings.");
    }

    private async Task SendViaSmtpAsync(string to, string subject, string body, string fromEmail, string fromName)
    {
        var host = _configuration["EmailProvider:SmtpHost"] ?? "localhost";
        var portStr = _configuration["EmailProvider:SmtpPort"] ?? "25";
        var username = _configuration["EmailProvider:SmtpUsername"];
        var password = _configuration["EmailProvider:SmtpPassword"];
        var useSslStr = _configuration["EmailProvider:Ssl"] ?? "false";
        var secure = _configuration["EmailProvider:Secure"] ?? "SMTPS";
        var skipCertStr = _configuration["EmailProvider:SkipCertificateValidation"] ?? "false";

        int.TryParse(portStr, out var port);
        bool.TryParse(useSslStr, out var useSsl);
        bool.TryParse(skipCertStr, out var skipCert);

        using var message = new MimeMessage();
        message.From.Add(new MailboxAddress(fromName, fromEmail));
        message.To.Add(new MailboxAddress(to, to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = body
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        if (skipCert)
        {
            client.ServerCertificateValidationCallback = (s, c, h, e) => true;
        }
        
        client.Timeout = 15000;
        client.AuthenticationMechanisms.Remove("XOAUTH2");

        if (secure.Equals("SMTPS", StringComparison.OrdinalIgnoreCase))
        {
            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.SslOnConnect);
        }
        else if (secure.Equals("STARTTLS", StringComparison.OrdinalIgnoreCase))
        {
            await client.ConnectAsync(host, port, MailKit.Security.SecureSocketOptions.StartTls);
        }
        else
        {
            await client.ConnectAsync(host, port, useSsl);
        }

        if (!string.IsNullOrEmpty(username))
        {
            await client.AuthenticateAsync(username, password);
        }

        await client.SendAsync(message);
        await client.DisconnectAsync(true);
    }
}
