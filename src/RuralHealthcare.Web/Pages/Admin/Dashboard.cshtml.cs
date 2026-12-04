using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin;

public class AdminDashboardModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public AdminDashboardModel(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // ── KPI cards ────────────────────────────────────────────────────────────
    public int TotalPatients { get; set; }
    public int ActiveClinics { get; set; }
    public int HealthWorkers { get; set; }
    public int EmergencyCalls24h { get; set; }
    public int OutOfStockItems { get; set; }
    public int LowStockItems { get; set; }

    // ── Appointment confirmation breakdown ────────────────────────────────────
    public int AppointmentsToday { get; set; }
    public int AppointmentsConfirmed { get; set; }
    public int AppointmentsUnconfirmed { get; set; }
    public int AppointmentsCancelledToday { get; set; }

    // ── Medication adherence ──────────────────────────────────────────────────
    public int OverallAdherencePercent { get; set; }
    public int MissedDoseAlertPatients { get; set; }

    // ── Abnormal vitals (last 24h) ────────────────────────────────────────────
    public List<AbnormalVitalItem> AbnormalVitals { get; set; } = new();

    // ── Upcoming ANC visits (next 7 days) ─────────────────────────────────────
    public List<AncVisitItem> UpcomingAncVisits { get; set; } = new();

    // ── Missed CHW visits ─────────────────────────────────────────────────────
    public int MissedChwPatients { get; set; }

    // ── Live queue summary ────────────────────────────────────────────────────
    public List<QueueSummaryItem> QueueSummary { get; set; } = new();

    // ── Charts (7 days) ───────────────────────────────────────────────────────
    public List<string> ChartLabels7 { get; set; } = new();
    public List<int> Appointments7 { get; set; } = new();
    public List<int> Emergencies7 { get; set; } = new();
    public List<int> Adherence7 { get; set; } = new();

    // ── Recent activity ───────────────────────────────────────────────────────
    public List<ActivityItem> RecentActivities { get; set; } = new();

    // ── System health ─────────────────────────────────────────────────────────
    public bool DbHealthy { get; set; }
    public string SmsProviderName { get; set; } = "Not configured";
    public bool SmsConfigured { get; set; }
    public string EmailProviderName { get; set; } = "Not configured";
    public bool EmailConfigured { get; set; }

    // ── DTOs ──────────────────────────────────────────────────────────────────
    public class ActivityItem
    {
        public string Title { get; set; } = string.Empty;
        public string? Detail { get; set; }
        public string Icon { get; set; } = "📋";
        public string Color { get; set; } = "blue";
        public DateTime OccurredAt { get; set; }
        public string When { get; set; } = string.Empty;
    }

    public class AbnormalVitalItem
    {
        public string PatientName { get; set; } = string.Empty;
        public Guid PatientId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTime RecordedAt { get; set; }
        public string When { get; set; } = string.Empty;
    }

    public class AncVisitItem
    {
        public string PatientName { get; set; } = string.Empty;
        public Guid PatientId { get; set; }
        public int VisitNumber { get; set; }
        public DateTime ScheduledDate { get; set; }
        public int DaysUntil { get; set; }
        public bool IsHighRisk { get; set; }
    }

    public class QueueSummaryItem
    {
        public string ClinicName { get; set; } = string.Empty;
        public Guid ClinicId { get; set; }
        public int Waiting { get; set; }
        public int SeenToday { get; set; }
        public double AvgWaitMinutes { get; set; }
    }

    // ── Page handler ──────────────────────────────────────────────────────────
    public async Task<IActionResult> OnGetAsync()
    {
        var userId = HttpContext.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId)) return RedirectToPage("/Index");

        var userRole = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanAccessAdminDashboard(userRole))
            return RedirectToPage("/AccessDenied");

        var user = await _context.Users.FindAsync(Guid.Parse(userId));
        var clinicId = AuthorizationHelper.GetClinicScope(userRole, user?.ClinicId);

        await LoadKpiAsync(clinicId);
        await LoadAppointmentBreakdownAsync(clinicId);
        await LoadAdherenceAsync(clinicId);
        await LoadAbnormalVitalsAsync(clinicId);
        await LoadAncVisitsAsync(clinicId);
        await LoadMissedChwAsync(clinicId);
        await LoadQueueSummaryAsync(clinicId);
        await LoadChartsAsync(clinicId);
        await LoadRecentActivityAsync(clinicId);
        await LoadSystemHealthAsync();

        return Page();
    }

    // ── Loaders ───────────────────────────────────────────────────────────────

    private async Task LoadKpiAsync(Guid? clinicId)
    {
        if (clinicId.HasValue)
        {
            var cid = clinicId.Value;
            TotalPatients = await _context.Patients.CountAsync(p => p.ClinicId == cid);
            ActiveClinics = 1;
            HealthWorkers = await _context.Users.CountAsync(u => u.Role == "health_worker" && u.ClinicId == cid);
            EmergencyCalls24h = await _context.EmergencyCalls
                .Include(e => e.Patient)
                .CountAsync(e => e.CallTime >= DateTime.UtcNow.AddHours(-24)
                              && e.Patient != null && e.Patient.ClinicId == cid);

            var clinic = await _context.Clinics.FindAsync(cid);
            var stock = clinic?.MedicationStock ?? new();
            OutOfStockItems = stock.Count(i => !i.InStock);
            LowStockItems   = stock.Count(i => i.InStock && i.Quantity <= i.LowThreshold);
        }
        else
        {
            TotalPatients       = await _context.Patients.CountAsync();
            ActiveClinics       = await _context.Clinics.CountAsync(c => c.IsActive);
            HealthWorkers       = await _context.Users.CountAsync(u => u.Role == "health_worker");
            EmergencyCalls24h   = await _context.EmergencyCalls
                                    .CountAsync(e => e.CallTime >= DateTime.UtcNow.AddHours(-24));
            var clinics         = await _context.Clinics.ToListAsync();
            OutOfStockItems     = clinics.Sum(c => (c.MedicationStock ?? new()).Count(i => !i.InStock));
            LowStockItems       = clinics.Sum(c => (c.MedicationStock ?? new()).Count(i => i.InStock && i.Quantity <= i.LowThreshold));
        }
    }

    private async Task LoadAppointmentBreakdownAsync(Guid? clinicId)
    {
        var today    = DateTime.Today;
        var tomorrow = today.AddDays(1);

        var query = _context.Appointments
            .Where(a => a.ScheduledDateTime >= today && a.ScheduledDateTime < tomorrow);

        if (clinicId.HasValue)
        {
            var cid = clinicId.Value;
            query = query.Where(a => a.ClinicId == cid);
        }

        var appts = await query.Select(a => a.Status).ToListAsync();

        AppointmentsToday        = appts.Count;
        AppointmentsConfirmed    = appts.Count(s => s == "confirmed");
        AppointmentsUnconfirmed  = appts.Count(s => s == "scheduled");
        AppointmentsCancelledToday = appts.Count(s => s == "cancelled");
    }

    private async Task LoadAdherenceAsync(Guid? clinicId)
    {
        var since = DateTime.Today.AddDays(-29);
        var logsQuery = _context.MedicationLogs
            .Include(l => l.Medication).ThenInclude(m => m.Patient)
            .Where(l => l.ScheduledTime >= since && l.Medication.Patient != null);

        if (clinicId.HasValue)
        {
            var cid = clinicId.Value;
            logsQuery = logsQuery.Where(l => l.Medication.Patient.ClinicId == cid);
        }

        var logs = await logsQuery
            .Select(l => new { PatientId = l.Medication.Patient.Id, l.WasTaken })
            .ToListAsync();

        var total = logs.Count;
        var taken = logs.Count(x => x.WasTaken);
        OverallAdherencePercent = total > 0 ? (int)Math.Round((double)taken * 100 / total) : 0;

        var missedGroups = logs.Where(x => !x.WasTaken)
            .GroupBy(x => x.PatientId)
            .Where(g => g.Count() >= 3)
            .Count();
        MissedDoseAlertPatients = missedGroups;
    }

    private async Task LoadAbnormalVitalsAsync(Guid? clinicId)
    {
        var since = DateTime.UtcNow.AddHours(-24);
        var query = _context.VitalSigns
            .Include(v => v.Patient)
            .Where(v => v.IsAbnormal && v.RecordedAt >= since);

        if (clinicId.HasValue)
        {
            var cid = clinicId.Value;
            query = query.Where(v => v.Patient.ClinicId == cid);
        }

        AbnormalVitals = await query
            .OrderByDescending(v => v.RecordedAt)
            .Take(5)
            .Select(v => new AbnormalVitalItem
            {
                PatientName = v.Patient.FirstName + " " + v.Patient.LastName,
                PatientId   = v.PatientId,
                Reason      = v.AbnormalReason ?? "Abnormal reading",
                RecordedAt  = v.RecordedAt,
                When        = FormatTimeAgo(v.RecordedAt)
            })
            .ToListAsync();
    }

    private async Task LoadAncVisitsAsync(Guid? clinicId)
    {
        var today   = DateTime.Today;
        var in7days = today.AddDays(7);

        var pregnancyQuery = _context.PregnancyRecords
            .Include(p => p.Patient)
            .Include(p => p.AntenatalVisits)
            .Where(p => p.Status == "active");

        if (clinicId.HasValue)
        {
            var cid = clinicId.Value;
            pregnancyQuery = pregnancyQuery.Where(p => p.Patient.ClinicId == cid);
        }

        var pregnancies = await pregnancyQuery.ToListAsync();

        var items = new List<AncVisitItem>();
        foreach (var preg in pregnancies)
        {
            foreach (var visit in preg.AntenatalVisits
                .Where(v => !v.Attended && v.ScheduledDate >= today && v.ScheduledDate <= in7days)
                .OrderBy(v => v.ScheduledDate))
            {
                items.Add(new AncVisitItem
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

        UpcomingAncVisits = items.OrderBy(v => v.ScheduledDate).Take(8).ToList();
    }

    private async Task LoadMissedChwAsync(Guid? clinicId)
    {
        var cutoff     = DateTime.Today.AddDays(-7);
        var visitedIds = await _context.CommunityHealthWorkerVisits
            .Where(v => v.VisitDate >= cutoff)
            .Select(v => v.PatientId)
            .Distinct()
            .ToListAsync();

        var allPatients = await _context.Patients
            .Where(p => !visitedIds.Contains(p.Id)
                     && (clinicId == null || p.ClinicId == clinicId))
            .ToListAsync();

        MissedChwPatients = allPatients.Count(p => p.ChronicConditions.Count > 0);
    }

    private async Task LoadQueueSummaryAsync(Guid? clinicId)
    {
        var today   = DateTime.Today;
        var clinics = clinicId.HasValue
            ? await _context.Clinics.Where(c => c.Id == clinicId.Value && c.IsActive).ToListAsync()
            : await _context.Clinics.Where(c => c.IsActive).ToListAsync();

        var allEntries = await _context.ClinicQueue
            .Where(q => q.CheckedInAt.Date == today
                     && (clinicId == null || q.ClinicId == clinicId))
            .ToListAsync();

        QueueSummary = clinics.Select(c =>
        {
            var entries = allEntries.Where(e => e.ClinicId == c.Id).ToList();
            var waiting = entries.Count(e => e.Status == "waiting");
            var seen    = entries.Count(e => e.Status == "seen");
            var avgWait = entries.Where(e => e.SeenAt.HasValue)
                .Select(e => (e.SeenAt!.Value - e.CheckedInAt).TotalMinutes)
                .DefaultIfEmpty(0).Average();

            return new QueueSummaryItem
            {
                ClinicName      = c.Name,
                ClinicId        = c.Id,
                Waiting         = waiting,
                SeenToday       = seen,
                AvgWaitMinutes  = Math.Round(avgWait)
            };
        }).ToList();
    }

    private async Task LoadChartsAsync(Guid? clinicId)
    {
        var start        = DateTime.Today.AddDays(-6);
        var endExclusive = start.AddDays(7);
        var days         = Enumerable.Range(0, 7).Select(i => start.AddDays(i)).ToList();
        ChartLabels7     = days.Select(d => d.ToString("ddd dd")).ToList();

        // Appointments per day
        var apptQuery = _context.Appointments
            .Where(a => a.ScheduledDateTime >= start && a.ScheduledDateTime < endExclusive);
        if (clinicId.HasValue) { var cid = clinicId.Value; apptQuery = apptQuery.Where(a => a.ClinicId == cid); }
        var apptGroups = await apptQuery
            .GroupBy(a => a.ScheduledDateTime.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() }).ToListAsync();
        Appointments7 = days.Select(d => apptGroups.FirstOrDefault(x => x.Date == d.Date)?.Count ?? 0).ToList();

        // Emergencies per day
        var emergQuery = _context.EmergencyCalls
            .Include(e => e.Patient)
            .Where(e => e.CallTime >= start && e.CallTime < endExclusive);
        if (clinicId.HasValue) { var cid = clinicId.Value; emergQuery = emergQuery.Where(e => e.Patient != null && e.Patient.ClinicId == cid); }
        var emergGroups = await emergQuery
            .GroupBy(e => e.CallTime.Date)
            .Select(g => new { Date = g.Key, Count = g.Count() }).ToListAsync();
        Emergencies7 = days.Select(d => emergGroups.FirstOrDefault(x => x.Date == d.Date)?.Count ?? 0).ToList();

        // Adherence % per day
        var logsQuery = _context.MedicationLogs
            .Include(l => l.Medication).ThenInclude(m => m.Patient)
            .Where(l => l.ScheduledTime >= start && l.ScheduledTime < endExclusive
                     && l.Medication.Patient != null);
        if (clinicId.HasValue) { var cid = clinicId.Value; logsQuery = logsQuery.Where(l => l.Medication.Patient.ClinicId == cid); }
        var logs = await logsQuery
            .Select(l => new { Day = l.ScheduledTime.Date, l.WasTaken }).ToListAsync();
        Adherence7 = days.Select(d =>
        {
            var dl = logs.Where(x => x.Day == d.Date).ToList();
            return dl.Count > 0 ? (int)Math.Round((double)dl.Count(x => x.WasTaken) * 100 / dl.Count) : 0;
        }).ToList();
    }

    private async Task LoadRecentActivityAsync(Guid? clinicId)
    {
        var items = new List<ActivityItem>();

        // Recent patients
        var pQuery = _context.Patients.AsQueryable();
        if (clinicId.HasValue) { var cid = clinicId.Value; pQuery = pQuery.Where(p => p.ClinicId == cid); }
        (await pQuery.OrderByDescending(p => p.CreatedAt).Take(4)
            .Select(p => new { p.FirstName, p.LastName, p.CreatedAt }).ToListAsync())
            .ForEach(p => items.Add(new ActivityItem
            {
                Title = "Patient registered",
                Detail = p.FirstName + " " + p.LastName,
                Icon = "👤", Color = "blue",
                OccurredAt = p.CreatedAt,
                When = FormatTimeAgo(p.CreatedAt)
            }));

        // Recent emergencies
        var eQuery = _context.EmergencyCalls.Include(e => e.Patient).AsQueryable();
        if (clinicId.HasValue) { var cid = clinicId.Value; eQuery = eQuery.Where(e => e.Patient != null && e.Patient.ClinicId == cid); }
        (await eQuery.OrderByDescending(e => e.CallTime).Take(4)
            .Select(e => new { Name = e.Patient != null ? e.Patient.FirstName + " " + e.Patient.LastName : "Anonymous", e.EmergencyType, e.CallTime }).ToListAsync())
            .ForEach(e => items.Add(new ActivityItem
            {
                Title = "Emergency call",
                Detail = e.Name + " — " + e.EmergencyType,
                Icon = "🚨", Color = "red",
                OccurredAt = e.CallTime,
                When = FormatTimeAgo(e.CallTime)
            }));

        // Recent CHW visits
        var vQuery = _context.CommunityHealthWorkerVisits.Include(v => v.Patient).AsQueryable();
        if (clinicId.HasValue) { var cid = clinicId.Value; vQuery = vQuery.Where(v => v.Patient.ClinicId == cid); }
        (await vQuery.OrderByDescending(v => v.VisitDate).Take(3)
            .Select(v => new { Name = v.Patient.FirstName + " " + v.Patient.LastName, v.VisitType, v.VisitDate, v.RequiresClinicReferral }).ToListAsync())
            .ForEach(v => items.Add(new ActivityItem
            {
                Title = v.RequiresClinicReferral ? "CHW visit — referral needed" : "CHW visit recorded",
                Detail = v.Name + " — " + v.VisitType.Replace("_", " "),
                Icon = v.RequiresClinicReferral ? "⚠" : "🏠", Color = v.RequiresClinicReferral ? "orange" : "green",
                OccurredAt = v.VisitDate,
                When = FormatTimeAgo(v.VisitDate)
            }));

        // Abnormal vitals
        (await _context.VitalSigns.Include(v => v.Patient)
            .Where(v => v.IsAbnormal && (clinicId == null || v.Patient.ClinicId == clinicId))
            .OrderByDescending(v => v.RecordedAt).Take(3)
            .Select(v => new { Name = v.Patient.FirstName + " " + v.Patient.LastName, v.AbnormalReason, v.RecordedAt }).ToListAsync())
            .ForEach(v => items.Add(new ActivityItem
            {
                Title = "Abnormal vitals recorded",
                Detail = v.Name + (v.AbnormalReason != null ? " — " + v.AbnormalReason[..Math.Min(50, v.AbnormalReason.Length)] : ""),
                Icon = "📊", Color = "red",
                OccurredAt = v.RecordedAt,
                When = FormatTimeAgo(v.RecordedAt)
            }));

        RecentActivities = items.OrderByDescending(i => i.OccurredAt).Take(12).ToList();
    }

    private async Task LoadSystemHealthAsync()
    {
        // Real database check
        try
        {
            await _context.Database.ExecuteSqlRawAsync("SELECT 1");
            DbHealthy = true;
        }
        catch { DbHealthy = false; }

        // SMS provider from config
        var smsProvider = _configuration["SMS:Provider"] ?? _configuration["SmsProvider:Provider"];
        SmsConfigured = !string.IsNullOrWhiteSpace(smsProvider)
            && smsProvider != "none"
            && !string.IsNullOrWhiteSpace(_configuration["SMS:Clickatell:ApiKey"]
                ?? _configuration["SMS:Twilio:AccountSid"]
                ?? _configuration["SmsProvider:ApiKey"]);
        SmsProviderName = string.IsNullOrWhiteSpace(smsProvider) ? "Not configured" : smsProvider;

        // Email provider
        var emailProvider = _configuration["EmailProvider:Provider"];
        var emailPass     = _configuration["EmailProvider:SmtpPassword"];
        EmailConfigured = !string.IsNullOrWhiteSpace(emailProvider)
            && !string.IsNullOrWhiteSpace(emailPass)
            && emailPass != "REPLACE_WITH_YOUR_GMAIL_APP_PASSWORD";
        EmailProviderName = string.IsNullOrWhiteSpace(emailProvider) ? "Not configured" : emailProvider;
    }

    private static string FormatTimeAgo(DateTime dt)
    {
        var ts = DateTime.UtcNow - (dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime());
        if (ts.TotalSeconds < 60)   return "just now";
        if (ts.TotalMinutes < 60)   return $"{(int)ts.TotalMinutes}m ago";
        if (ts.TotalHours   < 24)   return $"{(int)ts.TotalHours}h ago";
        return                             $"{(int)ts.TotalDays}d ago";
    }
}
