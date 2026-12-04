using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.HealthWorker;

public class HealthWorkerDashboardModel : PageModel
{
    private readonly ApplicationDbContext _context;
    public HealthWorkerDashboardModel(ApplicationDbContext context) => _context = context;

    // ── My patients today ─────────────────────────────────────────────────────
    public int ClinicPatients { get; set; }
    public List<Appointment> TodayAppointments { get; set; } = new();
    public int MissedAppointmentsWeek { get; set; }

    // ── Emergencies ───────────────────────────────────────────────────────────
    public List<EmergencyCall> ActiveEmergencies { get; set; } = new();

    // ── My CHW visits ─────────────────────────────────────────────────────────
    public List<CommunityHealthWorkerVisit> TodayVisits { get; set; } = new();
    public int MissedChwPatients { get; set; }

    // ── Medication alerts for my patients ────────────────────────────────────
    public int AdherencePercent { get; set; }
    public List<MissedMedPatient> MissedMedPatients { get; set; } = new();

    // ── Abnormal vitals recorded today ────────────────────────────────────────
    public List<AbnormalVitalItem> AbnormalVitals { get; set; } = new();

    // ── Upcoming ANC visits (next 7 days) ─────────────────────────────────────
    public List<AncItem> UpcomingAnc { get; set; } = new();

    // ── DTOs ──────────────────────────────────────────────────────────────────
    public class MissedMedPatient
    {
        public string Name { get; set; } = string.Empty;
        public Guid PatientId { get; set; }
        public string Phone { get; set; } = string.Empty;
        public int MissedDoses { get; set; }
    }

    public class AbnormalVitalItem
    {
        public string PatientName { get; set; } = string.Empty;
        public Guid PatientId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string When { get; set; } = string.Empty;
    }

    public class AncItem
    {
        public string PatientName { get; set; } = string.Empty;
        public Guid PatientId { get; set; }
        public int VisitNumber { get; set; }
        public DateTime ScheduledDate { get; set; }
        public int DaysUntil { get; set; }
        public bool IsHighRisk { get; set; }
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        if (string.IsNullOrEmpty(userId)) return RedirectToPage("/Index");
        if (userRole != "health_worker")  return RedirectToPage("/AccessDenied");

        var user = await _context.Users.FindAsync(Guid.Parse(userId));
        var cid  = user?.ClinicId;

        var today    = DateTime.Today;
        var tomorrow = today.AddDays(1);
        var weekStart = today.AddDays(-(int)today.DayOfWeek == 0 ? 6 : (int)today.DayOfWeek - 1);
        var cutoff   = today.AddDays(-7);

        // ── Patient counts ─────────────────────────────────────────────────────
        ClinicPatients = cid.HasValue
            ? await _context.Patients.CountAsync(p => p.ClinicId == cid.Value)
            : 0;

        // ── Today's appointments ───────────────────────────────────────────────
        var apptQuery = _context.Appointments.Include(a => a.Patient)
            .Where(a => a.ScheduledDateTime >= today && a.ScheduledDateTime < tomorrow && a.Status != "cancelled");
        if (cid.HasValue) { var c = cid.Value; apptQuery = apptQuery.Where(a => a.ClinicId == c); }
        TodayAppointments = await apptQuery.OrderBy(a => a.ScheduledDateTime).ToListAsync();

        // ── Missed appointments this week ──────────────────────────────────────
        var missedQuery = _context.Appointments.Where(a => a.Status == "missed" && a.ScheduledDateTime >= weekStart && a.ScheduledDateTime < tomorrow);
        if (cid.HasValue) { var c = cid.Value; missedQuery = missedQuery.Where(a => a.ClinicId == c); }
        MissedAppointmentsWeek = await missedQuery.CountAsync();

        // ── Active emergencies ─────────────────────────────────────────────────
        var emergQuery = _context.EmergencyCalls.Include(e => e.Patient)
            .Where(e => e.Status == "pending" || e.Status == "dispatched");
        if (cid.HasValue) { var c = cid.Value; emergQuery = emergQuery.Where(e => e.Patient == null || e.Patient.ClinicId == c); }
        ActiveEmergencies = await emergQuery.OrderByDescending(e => e.CallTime).Take(5).ToListAsync();

        // ── Today's CHW visits ─────────────────────────────────────────────────
        var visitQuery = _context.CommunityHealthWorkerVisits.Include(v => v.Patient)
            .Where(v => v.VisitDate.Date == today);
        if (cid.HasValue) { var c = cid.Value; visitQuery = visitQuery.Where(v => v.Patient.ClinicId == c); }
        TodayVisits = await visitQuery.OrderByDescending(v => v.VisitDate).ToListAsync();

        // ── Missed CHW patients ────────────────────────────────────────────────
        var visitedIds = await _context.CommunityHealthWorkerVisits
            .Where(v => v.VisitDate >= cutoff && (cid == null || v.Patient.ClinicId == cid))
            .Select(v => v.PatientId).Distinct().ToListAsync();
        var allPats = await _context.Patients
            .Where(p => !visitedIds.Contains(p.Id) && (cid == null || p.ClinicId == cid))
            .ToListAsync();
        MissedChwPatients = allPats.Count(p => p.ChronicConditions.Count > 0);

        // ── Medication adherence (last 30 days, my clinic) ─────────────────────
        var since = today.AddDays(-29);
        var logsQuery = _context.MedicationLogs.Include(l => l.Medication).ThenInclude(m => m.Patient)
            .Where(l => l.ScheduledTime >= since && l.Medication.Patient != null);
        if (cid.HasValue) { var c = cid.Value; logsQuery = logsQuery.Where(l => l.Medication.Patient.ClinicId == c); }
        var logs = await logsQuery.Select(l => new { PatId = l.Medication.Patient.Id, l.WasTaken }).ToListAsync();
        AdherencePercent = logs.Count > 0 ? (int)Math.Round((double)logs.Count(x => x.WasTaken) * 100 / logs.Count) : 0;

        // ── Patients with 3+ missed doses ──────────────────────────────────────
        var missedGroups = logs.Where(x => !x.WasTaken).GroupBy(x => x.PatId)
            .Where(g => g.Count() >= 3).Select(g => g.Key).ToList();
        if (missedGroups.Any())
        {
            var missingPats = await _context.Patients
                .Where(p => missedGroups.Contains(p.Id)).Take(5).ToListAsync();
            MissedMedPatients = missingPats.Select(p => new MissedMedPatient
            {
                Name       = $"{p.FirstName} {p.LastName}",
                PatientId  = p.Id,
                Phone      = p.PhoneNumber,
                MissedDoses = logs.Count(x => x.PatId == p.Id && !x.WasTaken)
            }).OrderByDescending(x => x.MissedDoses).ToList();
        }

        // ── Abnormal vitals (last 24h, my clinic) ─────────────────────────────
        var v24 = DateTime.UtcNow.AddHours(-24);
        var vitalsQuery = _context.VitalSigns.Include(v => v.Patient)
            .Where(v => v.IsAbnormal && v.RecordedAt >= v24);
        if (cid.HasValue) { var c = cid.Value; vitalsQuery = vitalsQuery.Where(v => v.Patient.ClinicId == c); }
        AbnormalVitals = await vitalsQuery.OrderByDescending(v => v.RecordedAt).Take(5)
            .Select(v => new AbnormalVitalItem
            {
                PatientName = v.Patient.FirstName + " " + v.Patient.LastName,
                PatientId   = v.PatientId,
                Reason      = v.AbnormalReason ?? "Abnormal reading",
                When        = FormatTimeAgo(v.RecordedAt)
            }).ToListAsync();

        // ── Upcoming ANC (next 7 days, my clinic) ─────────────────────────────
        var in7 = today.AddDays(7);
        var pregQuery = _context.PregnancyRecords.Include(p => p.Patient).Include(p => p.AntenatalVisits)
            .Where(p => p.Status == "active");
        if (cid.HasValue) { var c = cid.Value; pregQuery = pregQuery.Where(p => p.Patient.ClinicId == c); }
        var pregs = await pregQuery.ToListAsync();
        var ancItems = new List<AncItem>();
        foreach (var preg in pregs)
        {
            foreach (var visit in preg.AntenatalVisits
                .Where(v => !v.Attended && v.ScheduledDate >= today && v.ScheduledDate <= in7)
                .OrderBy(v => v.ScheduledDate))
            {
                ancItems.Add(new AncItem
                {
                    PatientName   = preg.Patient.FirstName + " " + preg.Patient.LastName,
                    PatientId     = preg.PatientId,
                    VisitNumber   = visit.VisitNumber,
                    ScheduledDate = visit.ScheduledDate,
                    DaysUntil     = (visit.ScheduledDate - today).Days,
                    IsHighRisk    = preg.IsHighRisk
                });
            }
        }
        UpcomingAnc = ancItems.OrderBy(v => v.ScheduledDate).Take(6).ToList();

        return Page();
    }

    private static string FormatTimeAgo(DateTime dt)
    {
        var ts = DateTime.UtcNow - (dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime());
        if (ts.TotalSeconds < 60) return "just now";
        if (ts.TotalMinutes < 60) return $"{(int)ts.TotalMinutes}m ago";
        if (ts.TotalHours   < 24) return $"{(int)ts.TotalHours}h ago";
        return                          $"{(int)ts.TotalDays}d ago";
    }
}
