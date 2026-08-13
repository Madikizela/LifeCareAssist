using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Patient;

public class PatientDashboardModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public PatientDashboardModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Core.Entities.Patient? PatientProfile { get; set; }
    public Clinic? AssignedClinic { get; set; }
    public List<Appointment> UpcomingAppointments { get; set; } = new();
    public List<Appointment> PastAppointments { get; set; } = new();
    public List<Medication> Medications { get; set; } = new();
    public string UserName { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        var userId = HttpContext.Session.GetString("UserId");

        if (string.IsNullOrEmpty(userId) || role != "patient")
            return RedirectToPage("/Patient/Login");

        UserName = HttpContext.Session.GetString("UserName") ?? "Patient";

        var patientIdStr = HttpContext.Session.GetString("PatientId");

        if (!string.IsNullOrEmpty(patientIdStr) && Guid.TryParse(patientIdStr, out var patientId))
        {
            PatientProfile = await _context.Patients
                .Include(p => p.Clinic)
                .FirstOrDefaultAsync(p => p.Id == patientId);
        }

        if (PatientProfile == null)
        {
            // Try to find by user details
            var user = await _context.Users.FindAsync(Guid.Parse(userId));
            if (user != null)
            {
                PatientProfile = await _context.Patients
                    .Include(p => p.Clinic)
                    .FirstOrDefaultAsync(p => p.PhoneNumber == user.PhoneNumber);

                if (PatientProfile != null)
                    HttpContext.Session.SetString("PatientId", PatientProfile.Id.ToString());
            }
        }

        if (PatientProfile != null)
        {
            AssignedClinic = PatientProfile.Clinic;

            var now = DateTime.UtcNow;

            UpcomingAppointments = await _context.Appointments
                .Include(a => a.Clinic)
                .Where(a => a.PatientId == PatientProfile.Id
                         && a.ScheduledDateTime >= now
                         && a.Status == "scheduled")
                .OrderBy(a => a.ScheduledDateTime)
                .Take(5)
                .ToListAsync();

            PastAppointments = await _context.Appointments
                .Include(a => a.Clinic)
                .Where(a => a.PatientId == PatientProfile.Id
                         && (a.ScheduledDateTime < now || a.Status != "scheduled"))
                .OrderByDescending(a => a.ScheduledDateTime)
                .Take(5)
                .ToListAsync();

            Medications = await _context.Medications
                .Where(m => m.PatientId == PatientProfile.Id && m.IsActive)
                .OrderBy(m => m.Name)
                .ToListAsync();
        }

        return Page();
    }
}
