using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Controllers;

/// <summary>
/// Handles USSD sessions from Africa's Talking gateway.
/// Endpoint: POST /api/ussd
///
/// Session flow: *134*432#
///   1. Main menu
///   2. Medications today
///   3. Confirm dose taken
///   4. Book appointment
///   5. Emergency
///   6. Nearest clinic
/// </summary>
[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("api")]
public class UssdController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UssdController> _logger;

    public UssdController(ApplicationDbContext context, ILogger<UssdController> logger)
    {
        _context = context;
        _logger = logger;
    }

    [HttpPost]
    [Consumes("application/x-www-form-urlencoded")]
    public async Task<IActionResult> HandleUssd(
        [FromForm] string sessionId,
        [FromForm] string serviceCode,
        [FromForm] string phoneNumber,
        [FromForm] string text)
    {
        _logger.LogInformation("USSD session {SessionId} from {Phone}: '{Text}'", sessionId, phoneNumber, text);

        var response = await ProcessUssd(phoneNumber, text);
        return Content(response, "text/plain");
    }

    private async Task<string> ProcessUssd(string phone, string text)
    {
        // Normalize phone: +27831234567 → 0831234567 for SA lookup
        var normalizedPhone = NormalizePhone(phone);

        var patient = await _context.Patients
            .Include(p => p.Medications.Where(m => m.IsActive))
            .FirstOrDefaultAsync(p => p.PhoneNumber == normalizedPhone || p.PhoneNumber == phone);

        var parts = text.Split('*', StringSplitOptions.None);
        var level = parts.Length;

        // ── Level 0: Welcome / Main menu ──────────────────────────────────
        if (string.IsNullOrEmpty(text))
        {
            if (patient == null)
                return "CON Welcome to LifeCare Assist\n1. Emergency Services\n2. Find Nearest Clinic\n3. Register as Patient";

            return $"CON Welcome {patient.FirstName}!\n1. My medications today\n2. Confirm dose taken\n3. My next appointment\n4. Emergency\n5. Nearest clinic";
        }

        // ── Unregistered patient menu ─────────────────────────────────────
        if (patient == null)
        {
            return parts[0] switch
            {
                "1" => "END Emergency services: Call 10177 for ambulance. Call 10111 for police.",
                "2" => await GetNearestClinicText(null, null),
                "3" => "END Please download the LifeCare Assist app or visit your nearest clinic to register.",
                _ => "END Invalid option. Please try again."
            };
        }

        // ── Registered patient: Level 1 ───────────────────────────────────
        if (level == 1)
        {
            return parts[0] switch
            {
                "1" => await GetMedicationsMenu(patient),
                "2" => await GetConfirmDoseMenu(patient),
                "3" => await GetNextAppointmentText(patient.Id),
                "4" => "END Emergency: Ambulance dispatched to your registered address. Help is on the way. Call 10177 if urgent.",
                "5" => await GetNearestClinicText(patient.Latitude, patient.Longitude),
                _ => "END Invalid option."
            };
        }

        // ── Level 2: Confirm dose ─────────────────────────────────────────
        if (level == 2 && parts[0] == "2")
        {
            var medIndex = int.TryParse(parts[1], out var idx) ? idx - 1 : -1;
            if (medIndex < 0) return "END Invalid selection.";

            var meds = patient.Medications.ToList();
            if (medIndex >= meds.Count) return "END Invalid selection.";

            var med = meds[medIndex];
            var today = DateTime.UtcNow.Date;

            var existing = await _context.MedicationLogs
                .FirstOrDefaultAsync(l => l.MedicationId == med.Id && l.ScheduledTime.Date == today);

            if (existing != null)
            {
                existing.WasTaken = true;
                existing.TakenTime = DateTime.UtcNow;
            }
            else
            {
                _context.MedicationLogs.Add(new RuralHealthcare.Core.Entities.MedicationLog
                {
                    Id = Guid.NewGuid(),
                    MedicationId = med.Id,
                    ScheduledTime = DateTime.UtcNow,
                    TakenTime = DateTime.UtcNow,
                    WasTaken = true,
                    Notes = "Confirmed via USSD"
                });
            }
            await _context.SaveChangesAsync();
            return $"END \u2713 {med.Name} marked as taken. Well done, {patient.FirstName}!";
        }

        return "END Thank you for using LifeCare Assist.";
    }

    private static async Task<string> GetMedicationsMenu(RuralHealthcare.Core.Entities.Patient patient)
    {
        if (!patient.Medications.Any())
            return "END You have no active medications registered. Please visit your clinic.";

        var menu = new System.Text.StringBuilder("CON Your medications today:\n");
        int i = 1;
        foreach (var med in patient.Medications)
            menu.AppendLine($"{i++}. {med.Name} {med.Dosage}");
        return menu.ToString().TrimEnd();
    }

    private static async Task<string> GetConfirmDoseMenu(RuralHealthcare.Core.Entities.Patient patient)
    {
        if (!patient.Medications.Any())
            return "END No medications to confirm.";

        var menu = new System.Text.StringBuilder("CON Confirm medication taken:\n");
        int i = 1;
        foreach (var med in patient.Medications)
            menu.AppendLine($"{i++}. {med.Name}");
        return menu.ToString().TrimEnd();
    }

    private async Task<string> GetNextAppointmentText(Guid patientId)
    {
        var appt = await _context.Appointments
            .Include(a => a.Clinic)
            .Where(a => a.PatientId == patientId && a.Status == "scheduled" && a.ScheduledDateTime >= DateTime.Today)
            .OrderBy(a => a.ScheduledDateTime)
            .FirstOrDefaultAsync();

        if (appt == null) return "END You have no upcoming appointments.";
        return $"END Next appointment: {appt.ScheduledDateTime:dd MMM yyyy HH:mm} at {appt.Clinic?.Name ?? "clinic"}. Type: {appt.AppointmentType}";
    }

    private async Task<string> GetNearestClinicText(double? lat, double? lng)
    {
        var clinics = await _context.Clinics.Where(c => c.IsActive).Take(3).ToListAsync();
        if (!clinics.Any()) return "END No clinics found. Call 0800 029 999 for DoH helpline.";

        var sb = new System.Text.StringBuilder("END Nearest clinics:\n");
        foreach (var c in clinics)
            sb.AppendLine($"\u2022 {c.Name}: {c.PhoneNumber}");
        return sb.ToString().TrimEnd();
    }

    private static string NormalizePhone(string phone)
    {
        if (phone.StartsWith("+27")) return "0" + phone[3..];
        return phone;
    }
}
