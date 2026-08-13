using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Patient.Appointments;

public class PatientAppointmentsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public PatientAppointmentsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<Appointment> PastAppointments { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public Core.Entities.Patient? PatientProfile { get; set; }

    public async Task<IActionResult> OnGetAsync(bool booked = false)
    {
        if (!await LoadPatientAsync())
            return RedirectToPage("/Patient/Login");

        if (booked)
            SuccessMessage = "✅ Your appointment has been booked successfully!";

        if (PatientProfile != null)
            await LoadAppointmentsAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(Guid id)
    {
        if (!await LoadPatientAsync())
            return RedirectToPage("/Patient/Login");

        var appointment = await _context.Appointments
            .FirstOrDefaultAsync(a => a.Id == id && a.PatientId == PatientProfile!.Id);

        if (appointment != null && appointment.Status == "scheduled"
            && appointment.ScheduledDateTime > DateTime.Now.AddHours(2))
        {
            appointment.Status = "cancelled";
            await _context.SaveChangesAsync();
        }

        await LoadAppointmentsAsync();
        return Page();
    }

    private async Task<bool> LoadPatientAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role) || role != "patient") return false;

        var patientIdStr = HttpContext.Session.GetString("PatientId");
        if (!string.IsNullOrEmpty(patientIdStr) && Guid.TryParse(patientIdStr, out var pid))
            PatientProfile = await _context.Patients.Include(p => p.Clinic).FirstOrDefaultAsync(p => p.Id == pid);

        return true;
    }

    private async Task LoadAppointmentsAsync()
    {
        var now = DateTime.UtcNow;

        UpcomingAppointments = await _context.Appointments
            .Include(a => a.Clinic)
            .Where(a => a.PatientId == PatientProfile!.Id
                     && a.ScheduledDateTime >= now
                     && a.Status == "scheduled")
            .OrderBy(a => a.ScheduledDateTime)
            .ToListAsync();

        PastAppointments = await _context.Appointments
            .Include(a => a.Clinic)
            .Where(a => a.PatientId == PatientProfile!.Id
                     && (a.ScheduledDateTime < now || a.Status != "scheduled"))
            .OrderByDescending(a => a.ScheduledDateTime)
            .Take(20)
            .ToListAsync();
    }
}
