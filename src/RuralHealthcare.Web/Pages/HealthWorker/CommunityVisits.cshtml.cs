using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using PatientEntity = RuralHealthcare.Core.Entities.Patient;

namespace RuralHealthcare.Web.Pages.HealthWorker;

public class CommunityVisitsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public CommunityVisitsModel(ApplicationDbContext context) => _context = context;

    public List<CommunityHealthWorkerVisit> TodayVisits { get; set; } = new();
    public List<PatientEntity> MissedPatients { get; set; } = new();
    public int TotalVisitsThisWeek { get; set; }
    public int ReferralsNeeded { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role)) return RedirectToPage("/Index");

        var today = DateTime.Today;
        var weekStart = today.AddDays(-(int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1);
        var cutoff = today.AddDays(-7);

        TodayVisits = await _context.CommunityHealthWorkerVisits
            .Include(v => v.Patient)
            .Where(v => v.VisitDate.Date == today)
            .OrderByDescending(v => v.VisitDate)
            .ToListAsync();

        TotalVisitsThisWeek = await _context.CommunityHealthWorkerVisits
            .CountAsync(v => v.VisitDate >= weekStart);

        ReferralsNeeded = await _context.CommunityHealthWorkerVisits
            .CountAsync(v => v.RequiresClinicReferral && v.VisitDate >= weekStart);

        // Patients with chronic conditions not visited in 7 days
        // Load all patients first then filter client-side to avoid jsonb cardinality issue
        var visitedIds = await _context.CommunityHealthWorkerVisits
            .Where(v => v.VisitDate >= cutoff)
            .Select(v => v.PatientId)
            .Distinct()
            .ToListAsync();

        MissedPatients = (await _context.Patients
            .Where(p => !visitedIds.Contains(p.Id))
            .OrderBy(p => p.LastName)
            .ToListAsync())
            .Where(p => p.ChronicConditions.Count > 0)
            .Take(20)
            .ToList();

        return Page();
    }
}
