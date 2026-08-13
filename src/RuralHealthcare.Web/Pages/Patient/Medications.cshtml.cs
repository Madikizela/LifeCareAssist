using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Patient;

public class PatientMedicationsModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public PatientMedicationsModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public Core.Entities.Patient? PatientProfile { get; set; }
    public List<MedicationWithLog> Medications { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }

    public class MedicationWithLog
    {
        public Medication Medication { get; set; } = null!;
        public MedicationLog? TodayLog { get; set; }
        public int TakenLast7Days { get; set; }
        public int TotalLast7Days { get; set; }
        public int AdherencePercent => TotalLast7Days > 0
            ? (int)Math.Round((double)TakenLast7Days / TotalLast7Days * 100)
            : 0;
    }

    public async Task<IActionResult> OnGetAsync(bool logged = false)
    {
        if (!await LoadPatientAsync()) return RedirectToPage("/Patient/Login");
        if (logged) SuccessMessage = "✅ Dose logged successfully!";
        if (PatientProfile != null) await LoadMedicationsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostLogDoseAsync(Guid medicationId, bool taken)
    {
        if (!await LoadPatientAsync()) return RedirectToPage("/Patient/Login");

        // Verify medication belongs to this patient
        var med = await _context.Medications
            .FirstOrDefaultAsync(m => m.Id == medicationId && m.PatientId == PatientProfile!.Id);

        if (med == null)
        {
            ErrorMessage = "Medication not found.";
            await LoadMedicationsAsync();
            return Page();
        }

        var today = DateTime.UtcNow.Date;
        var existing = await _context.MedicationLogs
            .FirstOrDefaultAsync(l => l.MedicationId == medicationId
                && l.ScheduledTime.Date == today);

        if (existing != null)
        {
            existing.WasTaken = taken;
            existing.TakenTime = taken ? DateTime.UtcNow : null;
            existing.Notes = taken ? "Self-reported via patient portal" : "Reported as missed";
        }
        else
        {
            _context.MedicationLogs.Add(new MedicationLog
            {
                Id = Guid.NewGuid(),
                MedicationId = medicationId,
                ScheduledTime = DateTime.UtcNow,
                TakenTime = taken ? DateTime.UtcNow : null,
                WasTaken = taken,
                Notes = taken ? "Self-reported via patient portal" : "Reported as missed"
            });
        }

        await _context.SaveChangesAsync();
        return RedirectToPage(new { logged = true });
    }

    private async Task<bool> LoadPatientAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role) || role != "patient") return false;
        var patientIdStr = HttpContext.Session.GetString("PatientId");
        if (!string.IsNullOrEmpty(patientIdStr) && Guid.TryParse(patientIdStr, out var pid))
            PatientProfile = await _context.Patients.FindAsync(pid);
        return true;
    }

    private async Task LoadMedicationsAsync()
    {
        var today = DateTime.UtcNow.Date;
        var sevenDaysAgo = today.AddDays(-7);

        var meds = await _context.Medications
            .Where(m => m.PatientId == PatientProfile!.Id && m.IsActive)
            .Include(m => m.Logs)
            .OrderBy(m => m.Name)
            .ToListAsync();

        Medications = meds.Select(m => new MedicationWithLog
        {
            Medication = m,
            TodayLog = m.Logs.FirstOrDefault(l => l.ScheduledTime.Date == today),
            TakenLast7Days = m.Logs.Count(l => l.ScheduledTime.Date >= sevenDaysAgo && l.WasTaken),
            TotalLast7Days = m.Logs.Count(l => l.ScheduledTime.Date >= sevenDaysAgo)
        }).ToList();
    }
}
