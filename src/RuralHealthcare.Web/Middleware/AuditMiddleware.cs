using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Middleware;

public class AuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditMiddleware> _logger;

    public AuditMiddleware(RequestDelegate next, ILogger<AuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, ApplicationDbContext dbContext)
    {
        // Only audit authenticated requests to sensitive paths
        if (!context.User.Identity?.IsAuthenticated == true)
        {
            await _next(context);
            return;
        }

        var path = context.Request.Path.Value?.ToLower() ?? "";
        var method = context.Request.Method;

        // Determine if this is an auditable action
        var (shouldAudit, action, resourceType, resourceId) = DetermineAuditAction(path, method, context);

        if (shouldAudit)
        {
            var userId = GetUserId(context);
            var userEmail = context.User.FindFirstValue(ClaimTypes.Email) ??
                           context.User.FindFirstValue("email");
            var userName = context.User.FindFirstValue(ClaimTypes.Name) ??
                           context.User.Identity?.Name;
            var ip = context.Connection.RemoteIpAddress?.ToString();

            var log = new AuditLog
            {
                Id = Guid.NewGuid(),
                UserId = userId,
                UserEmail = userEmail,
                UserName = userName,
                Action = action,
                ResourceType = resourceType,
                ResourceId = resourceId,
                IpAddress = ip,
                Details = $"{method} {path}",
                Timestamp = DateTime.UtcNow
            };

            dbContext.AuditLogs.Add(log);
            await dbContext.SaveChangesAsync();
        }

        await _next(context);
    }

    private static (bool shouldAudit, string action, string resourceType, Guid? resourceId)
        DetermineAuditAction(string path, string method, HttpContext context)
    {
        // Patients
        if (path.Contains("/patients/") && method == "GET")
        {
            var id = ExtractGuid(path, "/patients/");
            return (true, "PatientViewed", "Patient", id);
        }
        if (path.Contains("/patients/") && (method == "PUT" || method == "POST"))
        {
            var id = ExtractGuid(path, "/patients/");
            return (true, "PatientUpdated", "Patient", id);
        }

        // User password resets
        if (path.Contains("/reset-user-password") && method == "POST")
            return (true, "PasswordResetByAdmin", "User", null);

        // Emergency calls
        if (path.Contains("/emergency") && method == "POST")
            return (true, "EmergencyCreated", "EmergencyCall", null);

        // Appointments
        if (path.Contains("/appointments/") && method == "PUT")
        {
            var id = ExtractGuid(path, "/appointments/");
            return (true, "AppointmentStatusChanged", "Appointment", id);
        }

        return (false, "", "", null);
    }

    private static Guid? ExtractGuid(string path, string prefix)
    {
        var parts = path.Split('/');
        var idx = Array.IndexOf(parts, prefix.TrimStart('/').TrimEnd('/'));
        if (idx >= 0 && idx + 1 < parts.Length && Guid.TryParse(parts[idx + 1], out var guid))
            return guid;
        return null;
    }

    private static Guid? GetUserId(HttpContext context)
    {
        var sub = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ??
                 context.User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}

public static class AuditMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuditMiddleware>();
    }
}
