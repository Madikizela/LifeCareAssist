using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/stock")]
[Authorize(Roles = "system_admin,clinic_admin")]
[EnableRateLimiting("api")]
public class StockController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public StockController(ApplicationDbContext context) => _context = context;

    [HttpGet("{clinicId}")]
    public async Task<IActionResult> GetStock(Guid clinicId)
    {
        var clinic = await _context.Clinics.FindAsync(clinicId);
        if (clinic == null) return NotFound();
        return Ok(clinic.MedicationStock);
    }

    [HttpPut("{clinicId}")]
    public async Task<IActionResult> UpdateStock(Guid clinicId, [FromBody] List<ClinicMedicationItem> stock)
    {
        var clinic = await _context.Clinics.FindAsync(clinicId);
        if (clinic == null) return NotFound();

        clinic.MedicationStock = stock;
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("low-stock")]
    public async Task<IActionResult> GetLowStock()
    {
        var clinics = await _context.Clinics.Where(c => c.IsActive).ToListAsync();
        var alerts = clinics
            .SelectMany(c => c.MedicationStock
                .Where(s => s.Quantity <= s.LowThreshold)
                .Select(s => new {
                    clinicId = c.Id, clinicName = c.Name,
                    medication = s.Name, s.Quantity, s.LowThreshold, s.Category
                }))
            .ToList();
        return Ok(alerts);
    }
}
