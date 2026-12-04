using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Appointments;

public class AppointmentsIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public AppointmentsIndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<Appointment> Appointments { get; set; } = new();
    public string? Filter { get; set; }
    [BindProperty(SupportsGet = true)]
    public int Page { get; set; } = 1;
    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 10;
    public int TotalCount { get; set; }

    public async Task<IActionResult> OnGetAsync(string? filter)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanManageQueue(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        Filter = filter;

        var query = _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .AsQueryable();

        // Clinic scoping
        var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
        var clinicScope = AuthorizationHelper.GetClinicScope(userRole, currentUser?.ClinicId);

        if (clinicScope.HasValue)
        {
            var cid = clinicScope.Value;
            query = query.Where(a => a.ClinicId == cid);
        }

        if (filter == "upcoming")
        {
            query = query.Where(a => a.ScheduledDateTime >= DateTime.Now && a.Status == "scheduled");
        }
        else if (filter == "today")
        {
            var today = DateTime.Today;
            var tomorrow = today.AddDays(1);
            query = query.Where(a => a.ScheduledDateTime >= today && a.ScheduledDateTime < tomorrow);
        }
        else if (filter == "missed")
        {
            query = query.Where(a => a.Status == "missed");
        }
        else if (filter == "completed")
        {
            query = query.Where(a => a.Status == "completed");
        }

        TotalCount = await query.CountAsync();
        var skip = (Math.Max(1, Page) - 1) * Math.Max(1, PageSize);
        Appointments = await query
            .OrderBy(a => a.ScheduledDateTime)
            .Skip(skip)
            .Take(PageSize)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostMarkCompletedAsync(Guid id)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanManageQueue(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment != null)
        {
            var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
            if (!AuthorizationHelper.CanAccessClinic(userRole, currentUser?.ClinicId, appointment.ClinicId))
            {
                return RedirectToPage("/AccessDenied");
            }
            appointment.Status = "completed";
            appointment.CompletedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMarkMissedAsync(Guid id)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanManageQueue(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment != null)
        {
            var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
            if (!AuthorizationHelper.CanAccessClinic(userRole, currentUser?.ClinicId, appointment.ClinicId))
            {
                return RedirectToPage("/AccessDenied");
            }
            appointment.Status = "missed";
            await _context.SaveChangesAsync();
        }

        return RedirectToPage();
    }
}
