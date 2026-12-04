using Hangfire.Dashboard;

namespace RuralHealthcare.Web.Infrastructure;

public class HangfireAuthorizationFilter : IDashboardAuthorizationFilter
{
    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();

        // Allow access only to system_admin role in production
        // In development, allow all authenticated users
        if (httpContext.Request.Host.Host == "localhost" ||
            httpContext.Request.Host.Host.StartsWith("127.") ||
            httpContext.Request.Host.Host.StartsWith("192.168."))
        {
            return httpContext.User.Identity?.IsAuthenticated == true;
        }

        return httpContext.User.IsInRole("system_admin");
    }
}
