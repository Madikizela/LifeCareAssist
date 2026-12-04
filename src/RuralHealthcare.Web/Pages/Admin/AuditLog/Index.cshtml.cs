using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin.AuditLog;

public class AuditLogIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private const int PageSize = 50;

    public AuditLogIndexModel(ApplicationDbContext context) => _context = context;

    public List<RuralHealthcare.Core.Entities.AuditLog> Entries { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int CurrentPage { get; set; } = 1;

    [BindProperty(SupportsGet = true)] public string? Search       { get; set; }
    [BindProperty(SupportsGet = true)] public string? ActionFilter { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? FromDate    { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? ToDate      { get; set; }
    [BindProperty(SupportsGet = true)] public int Page              { get; set; } = 1;

    public bool HasFilter => !string.IsNullOrEmpty(Search) || !string.IsNullOrEmpty(ActionFilter) || FromDate.HasValue || ToDate.HasValue;

    public async Task<IActionResult> OnGetAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        if (!AuthorizationHelper.CanViewAuditLogs(role))
            return RedirectToPage("/Auth/Login");

        var query = _context.AuditLogs
            .Include(a => a.User)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(Search))
            query = query.Where(a => (a.UserName != null && a.UserName.Contains(Search)) ||
                                     (a.Action != null && a.Action.Contains(Search)) ||
                                     (a.Details != null && a.Details.Contains(Search)));

        if (!string.IsNullOrEmpty(ActionFilter))
            query = query.Where(a => a.Action == ActionFilter);

        if (FromDate.HasValue)
            query = query.Where(a => a.Timestamp >= FromDate.Value.ToUniversalTime());

        if (ToDate.HasValue)
            query = query.Where(a => a.Timestamp <= ToDate.Value.AddDays(1).ToUniversalTime());

        TotalCount = await query.CountAsync();
        TotalPages = (int)Math.Ceiling(TotalCount / (double)PageSize);
        CurrentPage = Math.Max(1, Page);

        Entries = await query
            .OrderByDescending(a => a.Timestamp)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        return Page();
    }
}
