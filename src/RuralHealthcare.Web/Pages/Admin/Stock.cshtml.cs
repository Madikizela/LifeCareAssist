using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin;

public class StockModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public StockModel(ApplicationDbContext context) => _context = context;

    public List<Clinic> Clinics { get; set; } = new();
    public List<(string ClinicName, string Medication, int Quantity, int Threshold)> LowStockAlerts { get; set; } = new();

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanManageStock(role))
            return RedirectToPage("/AccessDenied");

        Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

        foreach (var clinic in Clinics)
        {
            foreach (var item in clinic.MedicationStock.Where(s => s.Quantity <= s.LowThreshold))
            {
                LowStockAlerts.Add((clinic.Name, item.Name, item.Quantity, item.LowThreshold));
            }
        }

        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStockAsync(Guid clinicId, string medicationName, int quantity)
    {
        var clinic = await _context.Clinics.FindAsync(clinicId);
        if (clinic == null) return NotFound();

        var item = clinic.MedicationStock.FirstOrDefault(s => s.Name == medicationName);
        if (item != null)
        {
            item.Quantity = quantity;
            item.InStock = quantity > 0;
            await _context.SaveChangesAsync();
        }

        TempData["Success"] = $"Stock updated for {medicationName} at {clinic.Name}.";
        return RedirectToPage();
    }
}
