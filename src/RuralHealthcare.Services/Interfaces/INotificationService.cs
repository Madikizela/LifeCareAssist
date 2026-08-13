using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Services.Interfaces;

public interface INotificationService
{
    Task SendSmsAsync(string phoneNumber, string message, string language = "en");
    Task SendVoiceCallAsync(string phoneNumber, string message, string language = "en");
    Task SendMedicationReminderAsync(Guid patientId, Guid medicationId);
    Task SendAppointmentReminderAsync(Guid patientId, Guid appointmentId);
    Task SendEmergencyAlertAsync(Guid emergencyCallId);
    Task SendWelcomeMessageAsync(Guid patientId);
    Task SendMissedDoseAlertAsync(Guid patientId, Guid medicationId);
    Task ScheduleMedicationRemindersAsync(Guid medicationId);
    Task ScheduleAppointmentReminderAsync(Guid appointmentId);
    Task<bool> ValidatePhoneNumberAsync(string phoneNumber);
}
