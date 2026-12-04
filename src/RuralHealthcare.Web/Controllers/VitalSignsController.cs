using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class VitalSignsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public VitalSignsController(ApplicationDbContext context) => _context = context;

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetPatientVitals(Guid patientId, [FromQuery] int days = 30)
    {
        var since = DateTime.UtcNow.AddDays(-days);
        var vitals = await _context.VitalSigns
            .Where(v => v.PatientId == patientId && v.RecordedAt >= since)
            .OrderByDescending(v => v.RecordedAt)
            .Select(v => new {
                v.Id, v.RecordedAt, v.SystolicBp, v.DiastolicBp,
                v.PulseRate, v.Temperature, v.BloodGlucose, v.Weight,
                v.OxygenSaturation, v.Notes, v.IsAbnormal, v.AbnormalReason
            })
            .ToListAsync();
        return Ok(vitals);
    }

    [HttpPost]
    public async Task<IActionResult> RecordVitals([FromBody] RecordVitalsRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var vital = new VitalSign
        {
            Id = Guid.NewGuid(),
            PatientId = req.PatientId,
            RecordedAt = DateTime.UtcNow,
            SystolicBp = req.SystolicBp,
            DiastolicBp = req.DiastolicBp,
            PulseRate = req.PulseRate,
            Temperature = req.Temperature,
            BloodGlucose = req.BloodGlucose,
            Weight = req.Weight,
            OxygenSaturation = req.OxygenSaturation,
            Notes = req.Notes
        };

        _context.VitalSigns.Add(vital);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPatientVitals), new { patientId = vital.PatientId }, new { vital.Id });
    }

    [HttpGet("abnormal")]
    [Authorize(Roles = "system_admin,clinic_admin,health_worker")]
    public async Task<IActionResult> GetAbnormalReadings([FromQuery] int hours = 24)
    {
        var since = DateTime.UtcNow.AddHours(-hours);
        var readings = await _context.VitalSigns
            .Include(v => v.Patient)
            .Where(v => v.IsAbnormal && v.RecordedAt >= since)
            .OrderByDescending(v => v.RecordedAt)
            .Select(v => new {
                v.Id, v.RecordedAt, v.AbnormalReason,
                patientName = $"{v.Patient.FirstName} {v.Patient.LastName}",
                v.Patient.PhoneNumber, v.PatientId
            })
            .ToListAsync();
        return Ok(readings);
    }
}

public record RecordVitalsRequest(
    Guid PatientId,
    int? SystolicBp, int? DiastolicBp,
    double? PulseRate, double? Temperature,
    double? BloodGlucose, double? Weight,
    double? OxygenSaturation, string? Notes
);
