using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Medications;

public class MedicationsIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public MedicationsIndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<Medication> Medications { get; set; } = new();
    public string? SearchTerm { get; set; }
    public string? Filter { get; set; }

    public async Task<IActionResult> OnGetAsync(string? search, string? filter)
    {
        // Check authentication
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanManageMedications(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        SearchTerm = search;
        Filter = filter;

        var query = _context.Medications
            .Include(m => m.Patient)
            .AsQueryable();

        // Clinic scoping
        var currentUser = await _context.Users.FindAsync(Guid.Parse(userId));
        var clinicScope = AuthorizationHelper.GetClinicScope(userRole, currentUser?.ClinicId);

        if (clinicScope.HasValue)
        {
            var cid = clinicScope.Value;
            query = query.Where(m => m.Patient.ClinicId == cid);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(m =>
                m.Name.Contains(search) ||
                m.Patient.FirstName.Contains(search) ||
                m.Patient.LastName.Contains(search));
        }

        if (filter == "active")
        {
            query = query.Where(m => m.IsActive);
        }
        else if (filter == "inactive")
        {
            query = query.Where(m => !m.IsActive);
        }

        Medications = await query
            .OrderBy(m => m.Patient.LastName)
            .ThenBy(m => m.Name)
            .ToListAsync();

        return Page();
    }
}
