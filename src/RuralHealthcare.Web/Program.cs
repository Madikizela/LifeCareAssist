using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Web.Middleware;
using RuralHealthcare.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// ─── Razor Pages + MVC ──────────────────────────────────────────────────────
builder.Services.AddRazorPages();
builder.Services.AddControllersWithViews();

// ─── CORS — environment-specific ────────────────────────────────────────────
// In Production set Cors:AllowedOrigins in environment variables, e.g.:
//   Cors__AllowedOrigins=https://app.lifecareassist.co.za,https://admin.lifecareassist.co.za
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    // Locked-down policy used by API endpoints
    options.AddPolicy("ApiPolicy", policy =>
    {
        if (builder.Environment.IsDevelopment() || allowedOrigins.Length == 0)
        {
            // Dev: allow any localhost / LAN origin
            policy.SetIsOriginAllowed(origin =>
                    new Uri(origin).Host is "localhost" or "127.0.0.1" ||
                    new Uri(origin).Host.StartsWith("192.168."))
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        }
    });

    // Wider policy for static/public endpoints (clinics list, stats)
    options.AddPolicy("PublicPolicy", policy =>
    {
        if (builder.Environment.IsDevelopment() || allowedOrigins.Length == 0)
        {
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        }
        else
        {
            policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader();
        }
    });
});

// ─── JWT Authentication ──────────────────────────────────────────────────────
var jwtSecret = builder.Configuration["Jwt:Secret"]
    ?? throw new InvalidOperationException(
        "Jwt:Secret is required. Set it via environment variable: Jwt__Secret=<64-char-random-string>");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer           = true,
        ValidateAudience         = true,
        ValidateLifetime         = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer              = builder.Configuration["Jwt:Issuer"] ?? "LifeCareAssist",
        ValidAudience            = builder.Configuration["Jwt:Audience"] ?? "LifeCareAssistMobile",
        IssuerSigningKey         = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew                = TimeSpan.FromSeconds(30)
    };
});

builder.Services.AddAuthorization();

// ─── Rate Limiting ───────────────────────────────────────────────────────────
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Strict login limiter: 5 requests per 15 minutes per IP
    options.AddFixedWindowLimiter("login", opt =>
    {
        opt.PermitLimit      = 5;
        opt.Window           = TimeSpan.FromMinutes(15);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit       = 0;
    });

    // Registration limiter: 10 per hour per IP
    options.AddFixedWindowLimiter("register", opt =>
    {
        opt.PermitLimit = 10;
        opt.Window      = TimeSpan.FromHours(1);
        opt.QueueLimit  = 0;
    });

    // Emergency calls: generous limit — 30 per minute per IP
    options.AddFixedWindowLimiter("emergency", opt =>
    {
        opt.PermitLimit = 30;
        opt.Window      = TimeSpan.FromMinutes(1);
        opt.QueueLimit  = 0;
    });

    // General API: 120 requests per minute per IP
    options.AddFixedWindowLimiter("api", opt =>
    {
        opt.PermitLimit = 120;
        opt.Window      = TimeSpan.FromMinutes(1);
        opt.QueueLimit  = 0;
    });
});

// ─── Session (web admin dashboard only) ─────────────────────────────────────
builder.Services.AddSession(options =>
{
    options.IdleTimeout              = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly          = true;
    options.Cookie.IsEssential       = true;
    options.Cookie.SecurePolicy      = CookieSecurePolicy.Always;
    options.Cookie.SameSite          = SameSiteMode.Strict;
});

// ─── Anti-forgery ────────────────────────────────────────────────────────────
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// ─── Database ────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString);
});

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
Npgsql.NpgsqlConnection.GlobalTypeMapper.EnableDynamicJson();

// ─── Application services ────────────────────────────────────────────────────
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddScoped<IGooglePlacesService, GooglePlacesService>();
builder.Services.AddScoped<JwtService>();

builder.Services.AddHttpClient();
builder.Services.AddHostedService<AppointmentReminderService>();

// ─── Build ───────────────────────────────────────────────────────────────────
var app = builder.Build();

// Seed database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await DbInitializer.Initialize(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while seeding the database.");
    }
}

// ─── Pipeline ────────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Security headers
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append(
        "Content-Security-Policy",
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:;");

    if (!app.Environment.IsDevelopment())
    {
        context.Response.Headers.Append(
            "Strict-Transport-Security", "max-age=31536000; includeSubDomains");
    }

    await next();
});

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Rate limiting must come before auth
app.UseRateLimiter();

// CORS before auth
app.UseCors("ApiPolicy");

app.UseSession();
app.UseSessionValidation();

// Auth middleware
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
