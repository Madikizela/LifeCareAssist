using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Clinics;

public class QueueModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public QueueModel(ApplicationDbContext context) => _context = context;

    public Clinic? Clinic { get; set; }
    public List<ClinicQueueEntry> Queue { get; set; } = new();
    public int Waiting { get; set; }
    public int SeenToday { get; set; }
    public double AvgWaitMinutes { get; set; }

    [BindProperty(SupportsGet = true)]
    public Guid ClinicId { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(role)) return RedirectToPage("/Index");

        Clinic = await _context.Clinics.FindAsync(ClinicId);
        if (Clinic == null) return NotFound();

        var today = DateTime.Today;
        var allEntries = await _context.ClinicQueue
            .Include(q => q.Patient)
            .Include(q => q.Appointment)
            .Where(q => q.ClinicId == ClinicId && q.CheckedInAt.Date == today)
            .OrderBy(q => q.QueueNumber)
            .ToListAsync();

        Queue = allEntries.Where(e => e.Status == "waiting" || e.Status == "called").ToList();
        Waiting = allEntries.Count(e => e.Status == "waiting");
        SeenToday = allEntries.Count(e => e.Status == "seen");
        AvgWaitMinutes = allEntries.Where(e => e.SeenAt.HasValue)
            .Select(e => (e.SeenAt!.Value - e.CheckedInAt).TotalMinutes)
            .DefaultIfEmpty(0).Average();

        return Page();
    }

    public async Task<IActionResult> OnPostCallAsync(Guid entryId)
    {
        var entry = await _context.ClinicQueue.FindAsync(entryId);
        if (entry != null)
        {
            entry.Status = "called";
            entry.CalledAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        return RedirectToPage(new { ClinicId });
    }

    public async Task<IActionResult> OnPostSeenAsync(Guid entryId)
    {
        var entry = await _context.ClinicQueue.FindAsync(entryId);
        if (entry != null)
        {
            entry.Status = "seen";
            entry.SeenAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        return RedirectToPage(new { ClinicId });
    }
}
