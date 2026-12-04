using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin.StockForecast;

public class StockForecastIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public StockForecastIndexModel(ApplicationDbContext context) => _context = context;

    public List<MedicationStockForecast> Forecasts { get; set; } = new();
    public List<Clinic> Clinics { get; set; } = new();
    public int CriticalCount { get; set; }
    public int WarningCount { get; set; }

    [BindProperty(SupportsGet = true)] public Guid? ClinicId     { get; set; }
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanViewStockForecast(role))
            return RedirectToPage("/Auth/Login");

        Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

        // Most recent forecast per clinic+medication
        var query = _context.StockForecasts
            .Include(f => f.Clinic)
            .AsQueryable();

        if (ClinicId.HasValue)
            query = query.Where(f => f.ClinicId == ClinicId);

        var allForecasts = await query
            .OrderByDescending(f => f.ForecastGeneratedAt)
            .ToListAsync();

        // Keep only the latest forecast per clinic+medication pair
        Forecasts = allForecasts
            .GroupBy(f => new { f.ClinicId, f.MedicationName })
            .Select(g => g.First())
            .ToList();

        if (StatusFilter == "critical")
            Forecasts = Forecasts.Where(f => f.DaysUntilStockout <= 7).ToList();
        else if (StatusFilter == "warning")
            Forecasts = Forecasts.Where(f => f.DaysUntilStockout is > 7 and <= 14).ToList();

        Forecasts = Forecasts.OrderBy(f => f.DaysUntilStockout).ToList();

        CriticalCount = allForecasts
            .GroupBy(f => new { f.ClinicId, f.MedicationName })
            .Count(g => g.First().DaysUntilStockout <= 7);

        WarningCount = allForecasts
            .GroupBy(f => new { f.ClinicId, f.MedicationName })
            .Count(g => { var d = g.First().DaysUntilStockout; return d > 7 && d <= 14; });

        return Page();
    }
}
