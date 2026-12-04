using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using System.ComponentModel.DataAnnotations;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/chw")]
[Authorize]
[EnableRateLimiting("api")]
public class CommunityHealthWorkerController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public CommunityHealthWorkerController(ApplicationDbContext context) => _context = context;

    [HttpGet("{chwId}/visits/today")]
    public async Task<IActionResult> GetTodaysVisits(Guid chwId)
    {
        var today = DateTime.Today;
        var visits = await _context.CommunityHealthWorkerVisits
            .Include(v => v.Patient)
            .Where(v => v.HealthWorkerId == chwId && v.VisitDate.Date == today)
            .Select(v => new {
                v.Id, v.VisitDate, v.VisitType, v.MedicationTaken,
                v.RequiresClinicReferral, v.Observations, v.GpsLatitude, v.GpsLongitude,
                patientName = $"{v.Patient.FirstName} {v.Patient.LastName}",
                v.PatientId, v.Patient.PhoneNumber, v.Patient.HomeAddress
            })
            .ToListAsync();
        return Ok(visits);
    }

    [HttpGet("{chwId}/patients")]
    public async Task<IActionResult> GetAssignedPatients(Guid chwId)
    {
        // Returns patients who have been visited by this CHW in the last 90 days
        var since = DateTime.Today.AddDays(-90);
        var patientIds = await _context.CommunityHealthWorkerVisits
            .Where(v => v.HealthWorkerId == chwId && v.VisitDate >= since)
            .Select(v => v.PatientId)
            .Distinct()
            .ToListAsync();

        var patients = await _context.Patients
            .Where(p => patientIds.Contains(p.Id))
            .Select(p => new {
                p.Id, p.FirstName, p.LastName, p.PhoneNumber,
                p.HomeAddress, p.ChronicConditions,
                lastVisit = _context.CommunityHealthWorkerVisits
                    .Where(v => v.PatientId == p.Id && v.HealthWorkerId == chwId)
                    .OrderByDescending(v => v.VisitDate)
                    .Select(v => (DateTime?)v.VisitDate)
                    .FirstOrDefault()
            })
            .ToListAsync();
        return Ok(patients);
    }

    [HttpPost("visits")]
    public async Task<IActionResult> RecordVisit([FromBody] RecordVisitRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var visit = new CommunityHealthWorkerVisit
        {
            Id = Guid.NewGuid(),
            HealthWorkerId = req.HealthWorkerId,
            PatientId = req.PatientId,
            VisitDate = DateTime.UtcNow,
            VisitType = req.VisitType,
            Observations = req.Observations,
            MedicationTaken = req.MedicationTaken,
            RequiresClinicReferral = req.RequiresClinicReferral,
            ReferralReason = req.ReferralReason,
            GpsLatitude = req.GpsLatitude,
            GpsLongitude = req.GpsLongitude,
            CreatedAt = DateTime.UtcNow
        };

        _context.CommunityHealthWorkerVisits.Add(visit);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetTodaysVisits), new { chwId = visit.HealthWorkerId }, new { visit.Id });
    }

    [HttpGet("missed-patients")]
    [Authorize(Roles = "system_admin,clinic_admin,health_worker")]
    public async Task<IActionResult> GetMissedPatients([FromQuery] int daysSinceLastVisit = 7)
    {
        var cutoff = DateTime.Today.AddDays(-daysSinceLastVisit);

        // Patients with chronic conditions who haven't been visited
        var chronicPatients = await _context.Patients
            .Where(p => p.ChronicConditions.Count > 0)
            .ToListAsync();

        var result = new List<object>();
        foreach (var p in chronicPatients)
        {
            var lastVisit = await _context.CommunityHealthWorkerVisits
                .Where(v => v.PatientId == p.Id)
                .OrderByDescending(v => v.VisitDate)
                .Select(v => (DateTime?)v.VisitDate)
                .FirstOrDefaultAsync();

            if (lastVisit == null || lastVisit < cutoff)
            {
                result.Add(new {
                    p.Id, p.FirstName, p.LastName, p.PhoneNumber,
                    p.HomeAddress, p.ChronicConditions, lastVisitDate = lastVisit
                });
            }
        }
        return Ok(result);
    }
}

public record RecordVisitRequest(
    Guid HealthWorkerId,
    Guid PatientId,
    string VisitType,
    string? Observations,
    bool MedicationTaken,
    bool RequiresClinicReferral,
    string? ReferralReason,
    double? GpsLatitude,
    double? GpsLongitude
);
