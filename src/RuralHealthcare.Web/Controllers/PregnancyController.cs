using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using System.ComponentModel.DataAnnotations;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class PregnancyController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public PregnancyController(ApplicationDbContext context) => _context = context;

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetPregnancy(Guid patientId)
    {
        var pregnancy = await _context.PregnancyRecords
            .Include(p => p.AntenatalVisits)
            .FirstOrDefaultAsync(p => p.PatientId == patientId && p.Status == "active");
        if (pregnancy == null) return NotFound();

        var weeksPregnant = (int)((DateTime.Today - pregnancy.LastMenstrualPeriod).TotalDays / 7);

        return Ok(new {
            pregnancy.Id, pregnancy.LastMenstrualPeriod, pregnancy.ExpectedDeliveryDate,
            pregnancy.IsHighRisk, pregnancy.HighRiskReasons, pregnancy.Status,
            weeksPregnant,
            visits = pregnancy.AntenatalVisits.OrderBy(v => v.VisitNumber)
                .Select(v => new { v.Id, v.VisitNumber, v.ScheduledDate, v.Attended, v.AttendedDate, v.Notes })
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreatePregnancy([FromBody] CreatePregnancyRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var edd = req.LastMenstrualPeriod.AddDays(280); // Naegele's rule

        var pregnancy = new PregnancyRecord
        {
            Id = Guid.NewGuid(),
            PatientId = req.PatientId,
            LastMenstrualPeriod = req.LastMenstrualPeriod,
            ExpectedDeliveryDate = edd,
            Status = "active",
            CreatedAt = DateTime.UtcNow
        };

        // Create the 8 scheduled ANC visits per SA protocol
        int[] visitWeeks = { 12, 16, 20, 26, 30, 34, 36, 38 };
        for (int i = 0; i < visitWeeks.Length; i++)
        {
            pregnancy.AntenatalVisits.Add(new AntenatalVisit
            {
                Id = Guid.NewGuid(),
                PregnancyId = pregnancy.Id,
                VisitNumber = i + 1,
                ScheduledDate = req.LastMenstrualPeriod.AddDays(visitWeeks[i] * 7)
            });
        }

        _context.PregnancyRecords.Add(pregnancy);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPregnancy), new { patientId = pregnancy.PatientId }, new { pregnancy.Id, edd });
    }

    [HttpPut("{pregnancyId}/visit/{visitId}")]
    public async Task<IActionResult> RecordVisitAttendance(Guid pregnancyId, Guid visitId, [FromBody] RecordVisitAttendanceRequest req)
    {
        var visit = await _context.AntenatalVisits
            .FirstOrDefaultAsync(v => v.Id == visitId && v.PregnancyId == pregnancyId);
        if (visit == null) return NotFound();

        visit.Attended = req.Attended;
        visit.AttendedDate = req.Attended ? DateTime.UtcNow : null;
        visit.Notes = req.Notes;
        await _context.SaveChangesAsync();
        return Ok();
    }
}

public record CreatePregnancyRequest(Guid PatientId, DateTime LastMenstrualPeriod);
public record RecordVisitAttendanceRequest(bool Attended, string? Notes);
