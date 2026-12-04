using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;
using PatientEntity = RuralHealthcare.Core.Entities.Patient;
using VitalSignEntity = RuralHealthcare.Core.Entities.VitalSign;

namespace RuralHealthcare.Web.Pages.Patients;

public class VitalSignsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public VitalSignsModel(ApplicationDbContext context) => _context = context;

    public PatientEntity? Patient { get; set; }
    public List<VitalSignEntity> Readings { get; set; } = new();
    public VitalSignEntity? LatestReading { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid PatientId { get; set; }

    [BindProperty] public int? SystolicBp { get; set; }
    [BindProperty] public int? DiastolicBp { get; set; }
    [BindProperty] public double? PulseRate { get; set; }
    [BindProperty] public double? Temperature { get; set; }
    [BindProperty] public double? BloodGlucose { get; set; }
    [BindProperty] public double? Weight { get; set; }
    [BindProperty] public double? OxygenSaturation { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role)) return RedirectToPage("/Index");

        Patient = await _context.Patients.FindAsync(PatientId);
        if (Patient == null) return NotFound();

        Readings = await _context.VitalSigns
            .Where(v => v.PatientId == PatientId)
            .OrderByDescending(v => v.RecordedAt)
            .Take(20)
            .ToListAsync();

        LatestReading = Readings.FirstOrDefault();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role)) return RedirectToPage("/Index");

        Patient = await _context.Patients.FindAsync(PatientId);
        if (Patient == null) return NotFound();

        var vital = new VitalSignEntity
        {
            Id = Guid.NewGuid(),
            PatientId = PatientId,
            RecordedByUserId = Guid.TryParse(userId, out var uid) ? uid : null,
            RecordedAt = DateTime.UtcNow,
            SystolicBp = SystolicBp,
            DiastolicBp = DiastolicBp,
            PulseRate = PulseRate,
            Temperature = Temperature,
            BloodGlucose = BloodGlucose,
            Weight = Weight,
            OxygenSaturation = OxygenSaturation,
            Notes = Notes
        };

        var reasons = new List<string>();
        if (SystolicBp >= 180 || DiastolicBp >= 110) reasons.Add($"Critical BP: {SystolicBp}/{DiastolicBp} mmHg");
        if (BloodGlucose >= 15) reasons.Add($"High glucose: {BloodGlucose} mmol/L");
        if (Temperature >= 39) reasons.Add($"Fever: {Temperature}°C");
        if (OxygenSaturation <= 92 && OxygenSaturation > 0) reasons.Add($"Low O2: {OxygenSaturation}%");
        if (reasons.Count > 0) { vital.IsAbnormal = true; vital.AbnormalReason = string.Join("; ", reasons); }

        _context.VitalSigns.Add(vital);
        await _context.SaveChangesAsync();

        TempData["Success"] = "Vital signs recorded successfully.";
        return RedirectToPage(new { PatientId });
    }
}
