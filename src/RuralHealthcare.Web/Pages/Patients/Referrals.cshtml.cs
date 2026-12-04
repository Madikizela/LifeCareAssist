using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using System.ComponentModel.DataAnnotations;
using PatientEntity = RuralHealthcare.Core.Entities.Patient;

namespace RuralHealthcare.Web.Pages.Patients;

public class ReferralsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public ReferralsModel(ApplicationDbContext context) => _context = context;

    public PatientEntity? Patient { get; set; }
    public List<Referral> Referrals { get; set; } = new();
    public List<Clinic> Clinics { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public Guid PatientId { get; set; }

    [BindProperty, Required] public string Reason { get; set; } = string.Empty;
    [BindProperty, Required] public string ClinicalSummary { get; set; } = string.Empty;
    [BindProperty] public string UrgencyLevel { get; set; } = "routine";
    [BindProperty] public Guid? ToClinicId { get; set; }
    [BindProperty] public string? CurrentMedications { get; set; }
    [BindProperty] public string? Allergies { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role)) return RedirectToPage("/Index");

        Patient = await _context.Patients.FindAsync(PatientId);
        if (Patient == null) return NotFound();

        Referrals = await _context.Referrals
            .Include(r => r.FromClinic)
            .Include(r => r.ToClinic)
            .Where(r => r.PatientId == PatientId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId)) return RedirectToPage("/Index");

        Patient = await _context.Patients.FindAsync(PatientId);
        if (Patient == null) return NotFound();

        if (!ModelState.IsValid)
        {
            Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();
            return Page();
        }

        var user = await _context.Users.FindAsync(Guid.Parse(userId));
        var referralId = Guid.NewGuid();
        var qrPayload = Convert.ToBase64String(
            System.Text.Encoding.UTF8.GetBytes($"referral:{referralId}:patient:{PatientId}"));

        var referral = new Referral
        {
            Id = referralId,
            PatientId = PatientId,
            FromClinicId = user?.ClinicId,
            ToClinicId = ToClinicId,
            CreatedByUserId = Guid.Parse(userId),
            Reason = Reason,
            UrgencyLevel = UrgencyLevel,
            ClinicalSummary = ClinicalSummary,
            CurrentMedications = CurrentMedications,
            Allergies = Allergies,
            Status = "pending",
            QrCode = qrPayload,
            CreatedAt = DateTime.UtcNow
        };

        _context.Referrals.Add(referral);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Referral created. QR reference generated.";
        return RedirectToPage(new { PatientId });
    }
}
