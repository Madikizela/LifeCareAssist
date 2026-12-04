using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/queue")]
[EnableRateLimiting("api")]
public class ClinicQueueController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public ClinicQueueController(ApplicationDbContext context) => _context = context;

    [HttpGet("{clinicId}")]
    [Authorize]
    public async Task<IActionResult> GetQueue(Guid clinicId)
    {
        var today = DateTime.Today;
        var queue = await _context.ClinicQueue
            .Include(q => q.Patient)
            .Include(q => q.Appointment)
            .Where(q => q.ClinicId == clinicId && q.CheckedInAt.Date == today && q.Status == "waiting")
            .OrderBy(q => q.QueueNumber)
            .Select(q => new {
                q.Id, q.QueueNumber, q.Status, q.CheckedInAt,
                patientName = $"{q.Patient.FirstName} {q.Patient.LastName}",
                q.PatientId, q.Patient.PhoneNumber,
                appointmentType = q.Appointment != null ? q.Appointment.AppointmentType : "walk-in"
            })
            .ToListAsync();
        return Ok(queue);
    }

    [HttpPost("check-in")]
    [AllowAnonymous] // Patients can check in via USSD (no token)
    public async Task<IActionResult> CheckIn([FromBody] QueueCheckInRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var today = DateTime.Today;

        // Get next queue number for today
        var maxNumber = await _context.ClinicQueue
            .Where(q => q.ClinicId == req.ClinicId && q.CheckedInAt.Date == today)
            .Select(q => (int?)q.QueueNumber)
            .MaxAsync() ?? 0;

        var entry = new ClinicQueueEntry
        {
            Id = Guid.NewGuid(),
            ClinicId = req.ClinicId,
            PatientId = req.PatientId,
            AppointmentId = req.AppointmentId,
            QueueNumber = maxNumber + 1,
            Status = "waiting",
            CheckedInAt = DateTime.UtcNow
        };

        _context.ClinicQueue.Add(entry);
        await _context.SaveChangesAsync();

        // Calculate estimated wait (avg 10 min per person ahead)
        var estimatedWaitMin = maxNumber * 10;
        return Ok(new { entry.QueueNumber, estimatedWaitMinutes = estimatedWaitMin, entry.Id });
    }

    [HttpPut("{id}/call")]
    [Authorize]
    public async Task<IActionResult> CallNext(Guid id)
    {
        var entry = await _context.ClinicQueue.Include(q => q.Patient).FirstOrDefaultAsync(q => q.Id == id);
        if (entry == null) return NotFound();
        entry.Status = "called";
        entry.CalledAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Ok(new { message = $"Called queue number {entry.QueueNumber}" });
    }

    [HttpPut("{id}/seen")]
    [Authorize]
    public async Task<IActionResult> MarkSeen(Guid id)
    {
        var entry = await _context.ClinicQueue.FindAsync(id);
        if (entry == null) return NotFound();
        entry.Status = "seen";
        entry.SeenAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("{clinicId}/stats")]
    [Authorize]
    public async Task<IActionResult> GetQueueStats(Guid clinicId)
    {
        var today = DateTime.Today;
        var entries = await _context.ClinicQueue
            .Where(q => q.ClinicId == clinicId && q.CheckedInAt.Date == today)
            .ToListAsync();

        var waiting = entries.Count(e => e.Status == "waiting");
        var seen = entries.Count(e => e.Status == "seen");
        var avgWaitMin = entries.Where(e => e.SeenAt.HasValue)
            .Select(e => (e.SeenAt!.Value - e.CheckedInAt).TotalMinutes)
            .DefaultIfEmpty(0)
            .Average();

        return Ok(new { waiting, seen, total = entries.Count, avgWaitMinutes = Math.Round(avgWaitMin) });
    }
}

public record QueueCheckInRequest(Guid ClinicId, Guid PatientId, Guid? AppointmentId);
