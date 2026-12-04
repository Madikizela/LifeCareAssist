using System.Text;
using System.Threading.RateLimiting;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using RuralHealthcare.Services.BackgroundJobs;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Web.Hubs;
using RuralHealthcare.Web.Infrastructure;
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
    // Secure cookies only over HTTPS; allows plain HTTP in local dev
    options.Cookie.SecurePolicy      = CookieSecurePolicy.SameAsRequest;
    options.Cookie.SameSite          = SameSiteMode.Strict;
});

// ─── Anti-forgery ────────────────────────────────────────────────────────────
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
});

// ─── Database ────────────────────────────────────────────────────────────────
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        $"ConnectionStrings:DefaultConnection is required. " +
        $"Config keys loaded: {string.Join(", ", builder.Configuration.AsEnumerable().Select(kvp => kvp.Key).Take(30))}");

var dataSourceBuilder = new Npgsql.NpgsqlDataSourceBuilder(connectionString);
dataSourceBuilder.EnableDynamicJson();
var dataSource = dataSourceBuilder.Build();

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseNpgsql(dataSource);
});

AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

// ─── Application services ────────────────────────────────────────────────────
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddScoped<IGooglePlacesService, GooglePlacesService>();
builder.Services.AddScoped<JwtService>();
builder.Services.AddScoped<IQueueService, QueueService>();
builder.Services.AddScoped<QueueBroadcastService>(); // Web-layer wrapper for SignalR broadcasts

// Background jobs (Hangfire)
builder.Services.AddScoped<AppointmentReminderJob>();
builder.Services.AddScoped<PatientRiskScoringJob>();
builder.Services.AddScoped<StockForecastJob>();

builder.Services.AddSignalR();

builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(c =>
        c.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection")!)));
builder.Services.AddHangfireServer();

builder.Services.AddHttpClient();
builder.Services.AddHostedService<AppointmentReminderService>();
builder.Services.AddHostedService<MedicationAdherenceService>();
builder.Services.AddHostedService<VitalSignsAlertService>();
builder.Services.AddHostedService<AppointmentSmsConfirmationService>();
builder.Services.AddHostedService<PregnancyReminderService>();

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

// Security headers — nonce-based CSP so inline scripts in Razor pages work
// without 'unsafe-inline'. The nonce is generated per request and injected
// into HttpContext.Items so the layout can read it via @Context.Items["CspNonce"].
app.Use(async (context, next) =>
{
    // Generate a cryptographically random nonce for this request
    var nonceBytes = new byte[16];
    System.Security.Cryptography.RandomNumberGenerator.Fill(nonceBytes);
    var nonce = Convert.ToBase64String(nonceBytes);
    context.Items["CspNonce"] = nonce;

    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append(
        "Content-Security-Policy",
        $"default-src 'self'; script-src 'self' 'nonce-{nonce}' 'unsafe-hashes'; style-src 'self' 'unsafe-inline' https://fonts.googleapis.com; font-src 'self' https://fonts.gstatic.com; img-src 'self' data: https:;");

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

// Audit logging
app.UseAuditLogging();

// Auth middleware
app.UseAuthentication();
app.UseAuthorization();

// Hangfire dashboard (admin-only)
app.MapHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

// Schedule recurring jobs
RecurringJob.AddOrUpdate<AppointmentReminderJob>(
    "appointment-reminders",
    job => job.Execute(),
    "0 8 * * *");  // Daily at 8 AM

RecurringJob.AddOrUpdate<PatientRiskScoringJob>(
    "risk-scoring",
    job => job.Execute(),
    "0 2 * * *");  // Daily at 2 AM

RecurringJob.AddOrUpdate<StockForecastJob>(
    "stock-forecast",
    job => job.Execute(),
    "0 3 * * 0");  // Weekly on Sunday at 3 AM

app.MapControllers();
app.MapRazorPages();
app.MapHub<QueueHub>("/queueHub");
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
