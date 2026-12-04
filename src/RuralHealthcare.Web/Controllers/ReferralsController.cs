using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Security.Claims;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class ReferralsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReferralsController(ApplicationDbContext context) => _context = context;

    [HttpGet("patient/{patientId}")]
    public async Task<IActionResult> GetPatientReferrals(Guid patientId)
    {
        var referrals = await _context.Referrals
            .Include(r => r.FromClinic)
            .Include(r => r.ToClinic)
            .Where(r => r.PatientId == patientId)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new {
                r.Id, r.Reason, r.UrgencyLevel, r.Status,
                r.ClinicalSummary, r.CreatedAt, r.QrCode,
                fromClinic = r.FromClinic != null ? r.FromClinic.Name : null,
                toClinic = r.ToClinic != null ? r.ToClinic.Name : null
            })
            .ToListAsync();
        return Ok(referrals);
    }

    [HttpPost]
    public async Task<IActionResult> CreateReferral([FromBody] CreateReferralRequest req)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);

        var userId = GetCurrentUserId();
        if (userId == null) return Unauthorized();

        // Get patient details for QR payload
        var patient = await _context.Patients.FindAsync(req.PatientId);
        if (patient == null) return BadRequest(new { message = "Patient not found" });

        var referralId = Guid.NewGuid();

        // Build a simple QR code payload (URL to view referral)
        var qrPayload = $"referral:{referralId}:patient:{req.PatientId}";
        var qrBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(qrPayload));

        var referral = new Referral
        {
            Id = referralId,
            PatientId = req.PatientId,
            FromClinicId = req.FromClinicId,
            ToClinicId = req.ToClinicId,
            CreatedByUserId = userId.Value,
            Reason = req.Reason,
            UrgencyLevel = req.UrgencyLevel,
            ClinicalSummary = req.ClinicalSummary,
            CurrentMedications = req.CurrentMedications,
            Allergies = req.Allergies,
            Status = "pending",
            QrCode = qrBase64,
            CreatedAt = DateTime.UtcNow
        };

        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();
        return CreatedAtAction(nameof(GetPatientReferrals), new { patientId = referral.PatientId }, new { referral.Id, referral.QrCode });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromBody] UpdateReferralStatusRequest req)
    {
        var referral = await _context.Referrals.FindAsync(id);
        if (referral == null) return NotFound();

        referral.Status = req.Status;
        if (req.Status == "accepted") referral.AcceptedAt = DateTime.UtcNow;
        if (req.Status == "completed") { referral.CompletedAt = DateTime.UtcNow; referral.Outcome = req.Outcome; }

        await _context.SaveChangesAsync();
        return Ok();
    }

    [HttpGet("scan/{qrCode}")]
    [AllowAnonymous]
    public async Task<IActionResult> ScanQr(string qrCode)
    {
        var referral = await _context.Referrals
            .Include(r => r.Patient)
            .Include(r => r.FromClinic)
            .Include(r => r.ToClinic)
            .FirstOrDefaultAsync(r => r.QrCode == qrCode);

        if (referral == null) return NotFound(new { message = "Referral not found" });

        return Ok(new {
            referral.Id, referral.Reason, referral.UrgencyLevel,
            referral.ClinicalSummary, referral.CurrentMedications, referral.Allergies,
            referral.Status, referral.CreatedAt,
            patient = new { referral.Patient.FirstName, referral.Patient.LastName,
                            referral.Patient.PhoneNumber, referral.Patient.ChronicConditions },
            fromClinic = referral.FromClinic?.Name,
            toClinic = referral.ToClinic?.Name
        });
    }

    private Guid? GetCurrentUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}

public record CreateReferralRequest(
    Guid PatientId,
    Guid? FromClinicId, Guid? ToClinicId,
    [Required] string Reason,
    string UrgencyLevel,
    [Required] string ClinicalSummary,
    string? CurrentMedications,
    string? Allergies
);

public record UpdateReferralStatusRequest(string Status, string? Outcome);
