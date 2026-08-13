using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Patient.Appointments;

public class BookAppointmentModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public BookAppointmentModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public BookingInput Input { get; set; } = new();

    public List<Clinic> Clinics { get; set; } = new();
    public Core.Entities.Patient? PatientProfile { get; set; }
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }

    public static readonly List<SelectListItem> AppointmentTypes = new()
    {
        new SelectListItem("General Check-up", "checkup"),
        new SelectListItem("Chronic Condition Follow-up", "chronic"),
        new SelectListItem("Medication Refill", "medication_refill"),
        new SelectListItem("Vaccination", "vaccination"),
        new SelectListItem("Maternal Health", "maternal"),
        new SelectListItem("Child Health (Under 5)", "child_health"),
        new SelectListItem("Mental Health", "mental_health"),
        new SelectListItem("Other", "other"),
    };

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadPatientAsync())
            return RedirectToPage("/Patient/Login");

        await LoadClinicsAsync();

        // Pre-select the patient's assigned clinic
        if (PatientProfile?.ClinicId != null)
            Input.ClinicId = PatientProfile.ClinicId.Value;

        Input.ScheduledDate = DateOnly.FromDateTime(DateTime.Today.AddDays(1));
        Input.ScheduledTime = new TimeOnly(9, 0);

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!await LoadPatientAsync())
            return RedirectToPage("/Patient/Login");

        await LoadClinicsAsync();

        if (!ModelState.IsValid)
            return Page();

        if (PatientProfile == null)
        {
            ErrorMessage = "Patient profile not found. Please contact your clinic.";
            return Page();
        }

        // Combine date and time
        var scheduledDateTime = Input.ScheduledDate.ToDateTime(Input.ScheduledTime);

        if (scheduledDateTime < DateTime.Now.AddHours(1))
        {
            ErrorMessage = "Please select a date and time at least 1 hour from now.";
            return Page();
        }

        // Check for duplicate booking on the same day at the same clinic
        var duplicate = await _context.Appointments.AnyAsync(a =>
            a.PatientId == PatientProfile.Id &&
            a.ClinicId == Input.ClinicId &&
            a.Status == "scheduled" &&
            a.ScheduledDateTime.Date == scheduledDateTime.Date);

        if (duplicate)
        {
            ErrorMessage = "You already have an appointment at this clinic on that day.";
            return Page();
        }

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = PatientProfile.Id,
            ClinicId = Input.ClinicId,
            ScheduledDateTime = scheduledDateTime,
            AppointmentType = Input.AppointmentType,
            Status = "scheduled",
            Notes = Input.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return RedirectToPage("/Patient/Appointments/Index", new { booked = true });
    }

    private async Task<bool> LoadPatientAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        var patientIdStr = HttpContext.Session.GetString("PatientId");

        if (string.IsNullOrEmpty(role) || role != "patient")
            return false;

        if (!string.IsNullOrEmpty(patientIdStr) && Guid.TryParse(patientIdStr, out var pid))
            PatientProfile = await _context.Patients.FindAsync(pid);

        return true;
    }

    private async Task LoadClinicsAsync()
    {
        Clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync();
    }
}

public class BookingInput
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please select a clinic.")]
    public Guid? ClinicId { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please select an appointment type.")]
    public string AppointmentType { get; set; } = "checkup";

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please select a date.")]
    public DateOnly ScheduledDate { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Please select a time.")]
    public TimeOnly ScheduledTime { get; set; }

    public string? Notes { get; set; }
}
