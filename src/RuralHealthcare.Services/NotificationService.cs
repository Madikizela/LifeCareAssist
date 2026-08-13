using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Infrastructure.Data;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace RuralHealthcare.Services;

public class NotificationService : INotificationService
{
    private readonly IConfiguration _configuration;
    private readonly ApplicationDbContext _context;
    private readonly HttpClient _httpClient;

    public NotificationService(IConfiguration configuration, ApplicationDbContext context, HttpClient httpClient)
    {
        _configuration = configuration;
        _context = context;
        _httpClient = httpClient;
    }

    public async Task SendSmsAsync(string phoneNumber, string message, string language = "en")
    {
        if (!await ValidatePhoneNumberAsync(phoneNumber))
        {
            throw new ArgumentException("Invalid phone number format");
        }

        var translatedMessage = await TranslateMessageAsync(message, language);
        
        // Check if we have SMS provider configuration
        var smsProvider = _configuration["SMS:Provider"];
        
        switch (smsProvider?.ToLower())
        {
            case "clickatell":
                await SendClickatellSmsAsync(phoneNumber, translatedMessage);
                break;
            case "twilio":
                await SendTwilioSmsAsync(phoneNumber, translatedMessage);
                break;
            default:
                // Log to console for development
                Console.WriteLine($"SMS to {phoneNumber} ({language}): {translatedMessage}");
                break;
        }
    }

    public async Task SendVoiceCallAsync(string phoneNumber, string message, string language = "en")
    {
        if (!await ValidatePhoneNumberAsync(phoneNumber))
        {
            throw new ArgumentException("Invalid phone number format");
        }

        var translatedMessage = await TranslateMessageAsync(message, language);
        
        // TODO: Implement Twilio voice call
        Console.WriteLine($"Voice call to {phoneNumber} ({language}): {translatedMessage}");
        await Task.CompletedTask;
    }

    public async Task SendMedicationReminderAsync(Guid patientId, Guid medicationId)
    {
        var medication = await _context.Medications
            .Include(m => m.Patient)
            .FirstOrDefaultAsync(m => m.Id == medicationId);

        if (medication?.Patient == null) return;

        var patient = medication.Patient;
        var message = $"Reminder: Time to take your {medication.Name}. Dosage: {medication.Dosage}";

        if (!string.IsNullOrEmpty(patient.PhoneNumber))
        {
            await SendSmsAsync(patient.PhoneNumber, message, patient.PreferredLanguage);
        }
    }

    public async Task SendAppointmentReminderAsync(Guid patientId, Guid appointmentId)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .FirstOrDefaultAsync(a => a.Id == appointmentId);

        if (appointment?.Patient == null) return;

        var patient = appointment.Patient;
        var message = $"Appointment reminder: You have an appointment at {appointment.Clinic?.Name} on {appointment.ScheduledDateTime:MMM dd, yyyy} at {appointment.ScheduledDateTime:HH:mm}";

        if (!string.IsNullOrEmpty(patient.PhoneNumber))
        {
            await SendSmsAsync(patient.PhoneNumber, message, patient.PreferredLanguage);
        }
    }

    public async Task SendEmergencyAlertAsync(Guid emergencyCallId)
    {
        var emergency = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == emergencyCallId);

        if (emergency == null) return;

        var message = $"EMERGENCY: {emergency.EmergencyType} at location {emergency.Latitude}, {emergency.Longitude}";
        
        // Send to ambulance service (configured phone number)
        var ambulanceNumber = _configuration["Emergency:AmbulanceNumber"];
        if (!string.IsNullOrEmpty(ambulanceNumber))
        {
            await SendSmsAsync(ambulanceNumber, message);
        }

        // Send to emergency contact if patient is known
        if (emergency.Patient != null && !string.IsNullOrEmpty(emergency.Patient.EmergencyContactPhone))
        {
            var contactMessage = $"Emergency alert: {emergency.Patient.FirstName} {emergency.Patient.LastName} has called for emergency assistance.";
            await SendSmsAsync(emergency.Patient.EmergencyContactPhone, contactMessage, emergency.Patient.PreferredLanguage);
        }
    }

    public async Task SendWelcomeMessageAsync(Guid patientId)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null || string.IsNullOrEmpty(patient.PhoneNumber)) return;

        var message = $"Welcome to Rural Healthcare Platform, {patient.FirstName}! You can now receive medication reminders and access emergency services.";
        await SendSmsAsync(patient.PhoneNumber, message, patient.PreferredLanguage);
    }

    public async Task SendMissedDoseAlertAsync(Guid patientId, Guid medicationId)
    {
        var medication = await _context.Medications
            .Include(m => m.Patient)
            .FirstOrDefaultAsync(m => m.Id == medicationId);

        if (medication?.Patient == null) return;

        var patient = medication.Patient;
        var message = $"MISSED DOSE ALERT: You missed your {medication.Name} dose. Please take it as soon as possible.";

        if (!string.IsNullOrEmpty(patient.PhoneNumber))
        {
            await SendSmsAsync(patient.PhoneNumber, message, patient.PreferredLanguage);
        }

        // Alert caregiver if available
        if (!string.IsNullOrEmpty(patient.EmergencyContactPhone))
        {
            var caregiverMessage = $"Alert: {patient.FirstName} {patient.LastName} missed their {medication.Name} dose.";
            await SendSmsAsync(patient.EmergencyContactPhone, caregiverMessage, patient.PreferredLanguage);
        }
    }

    public async Task ScheduleMedicationRemindersAsync(Guid medicationId)
    {
        // This would integrate with a job scheduler like Hangfire or Quartz.NET
        // For now, just log the scheduling
        Console.WriteLine($"Scheduled medication reminders for medication {medicationId}");
        await Task.CompletedTask;
    }

    public async Task ScheduleAppointmentReminderAsync(Guid appointmentId)
    {
        // This would schedule a reminder 24 hours before the appointment
        Console.WriteLine($"Scheduled appointment reminder for appointment {appointmentId}");
        await Task.CompletedTask;
    }

    public async Task<bool> ValidatePhoneNumberAsync(string phoneNumber)
    {
        if (string.IsNullOrEmpty(phoneNumber)) return false;

        // South African phone number validation
        var saPhoneRegex = new Regex(@"^(\+27|0)[6-8][0-9]{8}$");
        return saPhoneRegex.IsMatch(phoneNumber.Replace(" ", "").Replace("-", ""));
    }

    private async Task<string> TranslateMessageAsync(string message, string language)
    {
        // Basic translation mapping - in production, use Google Translate API or similar
        var translations = new Dictionary<string, Dictionary<string, string>>
        {
            ["Reminder: Time to take your"] = new()
            {
                ["zu"] = "Isikhumbuzo: Isikhathi sokuthatha",
                ["xh"] = "Isikhumbuzo: Ixesha lokuthatha",
                ["st"] = "Hopolo: Nako ya ho noa",
                ["tn"] = "Segopotso: Nako ya go tsaya"
            },
            ["Appointment reminder"] = new()
            {
                ["zu"] = "Isikhumbuzo sokuhlangana",
                ["xh"] = "Isikhumbuzo sedinga",
                ["st"] = "Hopolo ya tekatekano",
                ["tn"] = "Segopotso sa kopano"
            },
            ["EMERGENCY"] = new()
            {
                ["zu"] = "ISIMO ESIPHUTHUMAYO",
                ["xh"] = "IMEKO ENGXAMISEKILEYO", 
                ["st"] = "TSHOHANYETSO",
                ["tn"] = "MAEMO A TSHOGANYETSO"
            }
        };

        if (language == "en") return message;

        var translatedMessage = message;
        foreach (var translation in translations)
        {
            if (message.Contains(translation.Key) && translation.Value.ContainsKey(language))
            {
                translatedMessage = translatedMessage.Replace(translation.Key, translation.Value[language]);
            }
        }

        return translatedMessage;
    }

    private async Task SendClickatellSmsAsync(string phoneNumber, string message)
    {
        var apiKey = _configuration["SMS:Clickatell:ApiKey"];
        if (string.IsNullOrEmpty(apiKey)) return;

        var payload = new
        {
            messages = new[]
            {
                new
                {
                    to = new[] { phoneNumber },
                    content = message
                }
            }
        };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        _httpClient.DefaultRequestHeaders.Clear();
        _httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {apiKey}");

        try
        {
            var response = await _httpClient.PostAsync("https://platform.clickatell.com/messages", content);
            // Log response for debugging
            Console.WriteLine($"Clickatell SMS response: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error sending Clickatell SMS: {ex.Message}");
        }
    }

    private async Task SendTwilioSmsAsync(string phoneNumber, string message)
    {
        var accountSid = _configuration["SMS:Twilio:AccountSid"];
        var authToken = _configuration["SMS:Twilio:AuthToken"];
        var fromNumber = _configuration["SMS:Twilio:FromNumber"];

        if (string.IsNullOrEmpty(accountSid) || string.IsNullOrEmpty(authToken)) return;

        // Twilio SMS implementation would go here
        Console.WriteLine($"Twilio SMS to {phoneNumber}: {message}");
        await Task.CompletedTask;
    }
}
