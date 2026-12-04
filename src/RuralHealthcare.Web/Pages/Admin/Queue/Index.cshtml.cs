using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using RuralHealthcare.Web.Hubs;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin.Queue;

public class QueueIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly QueueBroadcastService _queueService;

    public QueueIndexModel(ApplicationDbContext context, QueueBroadcastService queueService)
    {
        _context = context;
        _queueService = queueService;
    }

    public List<Clinic> Clinics { get; set; } = new();
    public List<ClinicQueueEntry> QueueEntries { get; set; } = new();
    public Guid? SelectedClinicId { get; set; }
    public Clinic? SelectedClinic { get; set; }

    [BindProperty(SupportsGet = true)] public Guid? ClinicId { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanManageQueue(role))
            return RedirectToPage("/Auth/Login");

        Clinics = await _context.Clinics.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

        if (ClinicId.HasValue)
        {
            SelectedClinicId = ClinicId;
            SelectedClinic = Clinics.FirstOrDefault(c => c.Id == ClinicId);
            QueueEntries = await _context.ClinicQueue
                .Include(q => q.Patient)
                .Include(q => q.Appointment)
                .Where(q => q.ClinicId == ClinicId && (q.Status == "waiting" || q.Status == "called"))
                .OrderBy(q => q.CheckedInAt)
                .ToListAsync();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCallNextAsync(Guid clinicId)
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanManageQueue(role))
            return Forbid();

        await _queueService.CallNextPatientAsync(clinicId);
        return RedirectToPage(new { clinicId });
    }

    public async Task<IActionResult> OnPostCompleteAsync(Guid entryId, Guid clinicId)
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanManageQueue(role))
            return Forbid();

        var entry = await _context.ClinicQueue.FindAsync(entryId);
        if (entry != null)
        {
            entry.Status = "seen";
            entry.SeenAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        return RedirectToPage(new { clinicId });
    }
}
