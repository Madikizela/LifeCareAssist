using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Emergency;

public class EmergencyIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public EmergencyIndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<EmergencyCall> EmergencyCalls { get; set; } = new();
    public string? CurrentUserRole { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanDispatchEmergencies(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        CurrentUserRole = userRole;

        var query = _context.EmergencyCalls
            .Include(e => e.Patient)
            .Where(e => e.Status != "completed" && e.Status != "cancelled")
            .AsQueryable();

        // Clinic scoping
        var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
        var clinicScope = AuthorizationHelper.GetClinicScope(userRole, currentUser?.ClinicId);

        if (clinicScope.HasValue)
        {
            var cid = clinicScope.Value;
            query = query.Where(e => e.PatientId != null && e.Patient!.ClinicId == cid);
        }

        EmergencyCalls = await query
            .OrderByDescending(e => e.CallTime)
            .ToListAsync();

        return Page();
    }

    public async Task<IActionResult> OnPostDispatchAsync(Guid id)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");

        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanDispatchEmergencies(userRole))
        {
            TempData["ErrorMessage"] = "You don't have permission to dispatch ambulances.";
            return RedirectToPage();
        }

        var emergency = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (emergency == null)
        {
            return NotFound();
        }

        var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
        if (emergency.Patient != null && !AuthorizationHelper.CanAccessClinic(userRole, currentUser?.ClinicId, emergency.Patient.ClinicId))
        {
            return RedirectToPage("/AccessDenied");
        }

        if (emergency.Status != "pending")
        {
            TempData["ErrorMessage"] = "This emergency call has already been dispatched.";
            return RedirectToPage();
        }

        emergency.Status = "dispatched";
        emergency.DispatchedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Ambulance dispatched successfully!";
        
        // TODO: Send SMS notification to caller
        // TODO: Notify ambulance driver
        
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostMarkArrivedAsync(Guid id)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanDispatchEmergencies(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var emergency = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (emergency == null)
        {
            return NotFound();
        }

        var arrivedUser = await _context.Users.FindAsync(Guid.Parse(userId));
        if (emergency.Patient != null && !AuthorizationHelper.CanAccessClinic(userRole, arrivedUser?.ClinicId, emergency.Patient.ClinicId))
        {
            return RedirectToPage("/AccessDenied");
        }

        emergency.Status = "arrived";
        emergency.ArrivedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Marked as arrived on scene.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCompleteAsync(Guid id)
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanDispatchEmergencies(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var emergency = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .FirstOrDefaultAsync(e => e.Id == id);
        if (emergency == null)
        {
            return NotFound();
        }

        var completingUser = await _context.Users.FindAsync(Guid.Parse(userId));
        if (emergency.Patient != null && !AuthorizationHelper.CanAccessClinic(userRole, completingUser?.ClinicId, emergency.Patient.ClinicId))
        {
            return RedirectToPage("/AccessDenied");
        }

        emergency.Status = "completed";
        emergency.CompletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Emergency call completed.";
        return RedirectToPage();
    }
}
