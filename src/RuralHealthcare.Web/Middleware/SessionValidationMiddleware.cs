namespace RuralHealthcare.Web.Middleware;

public class SessionValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SessionValidationMiddleware> _logger;

    public SessionValidationMiddleware(RequestDelegate next, ILogger<SessionValidationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLower() ?? "";
        
        // Skip validation for public pages
        var publicPaths = new[]
        {
            "/", "/login", "/logout", "/emergency/create", "/find-clinics", 
            "/account/forgotpassword", "/account/resetpassword", "/css/", "/js/", "/images/"
        };

        if (publicPaths.Any(p => path.StartsWith(p)))
        {
            await _next(context);
            return;
        }

        // Check if user is logged in
        var userId = context.Session.GetString("UserId");
        if (string.IsNullOrEmpty(userId))
        {
            context.Response.Redirect("/login");
            return;
        }

        // Check role-based access for admin pages
        if (path.StartsWith("/admin/"))
        {
            var userRole = context.Session.GetString("UserRole");
            if (userRole != "system_admin" && userRole != "clinic_admin")
            {
                context.Response.Redirect("/accessdenied");
                return;
            }
        }

        await _next(context);
    }
}

public static class SessionValidationMiddlewareExtensions
{
    public static IApplicationBuilder UseSessionValidation(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SessionValidationMiddleware>();
    }
}