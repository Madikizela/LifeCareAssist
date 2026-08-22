using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Web.Services;

namespace RuralHealthcare.Web.Controllers;

// ─── Auth ────────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IAuthService _authService;
    private readonly JwtService _jwtService;

    public AuthController(
        ApplicationDbContext context,
        IAuthService authService,
        JwtService jwtService)
    {
        _context     = context;
        _authService = authService;
        _jwtService  = jwtService;
    }

    /// <summary>
    /// POST /api/auth/login
    /// Rate-limited: 5 attempts per 15 minutes per IP.
    /// </summary>
    [HttpPost("login")]
    [EnableRateLimiting("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        // Surface lockout before expensive BCrypt work
        if (await _authService.IsLockedOutAsync(request.Email))
        {
            return StatusCode(429, new
            {
                message = "Account temporarily locked after too many failed attempts. Try again in 15 minutes."
            });
        }

        var user = await _authService.AuthenticateAsync(request.Email, request.Password);

        if (user == null)
        {
            return Unauthorized(new { message = "Invalid credentials" });
        }

        // system_admin accounts are web-only
        if (user.Role == "system_admin")
            return Unauthorized(new { message = "System admin access not allowed on mobile" });

        // Resolve linked patient record for patient role
        Guid? patientId = null;
        if (user.Role == "patient")
        {
            var patient = await _context.Patients.FirstOrDefaultAsync(p =>
                p.PhoneNumber == user.PhoneNumber ||
                (p.FirstName == user.FirstName && p.LastName == user.LastName));
            patientId = patient?.Id;
        }

        var accessToken  = _jwtService.GenerateAccessToken(user, patientId);
        var refreshToken = JwtService.GenerateRefreshToken();
        await _authService.StoreRefreshTokenAsync(user.Id, refreshToken);

        return Ok(new
        {
            accessToken,
            refreshToken,
            expiresIn = 900, // 15 minutes in seconds
            user = new
            {
                id                   = user.Id,
                email                = user.Email,
                firstName            = user.FirstName,
                lastName             = user.LastName,
                role                 = user.Role,
                clinicId             = user.ClinicId,
                patientId,
                requirePasswordChange = user.RequirePasswordChange
            }
        });
    }

    /// <summary>
    /// POST /api/auth/refresh
    /// Exchange a valid refresh token for a new access + refresh token pair (rotation).
    /// </summary>
    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh([FromBody] RefreshRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var userId = _jwtService.GetUserIdFromExpiredToken(request.AccessToken);
        if (userId is null)
            return Unauthorized(new { message = "Invalid access token" });

        var user = await _authService.ValidateRefreshTokenAsync(userId.Value, request.RefreshToken);
        if (user is null)
            return Unauthorized(new { message = "Refresh token invalid or expired" });

        Guid? patientId = null;
        if (user.Role == "patient")
        {
            var patient = await _context.Patients.FirstOrDefaultAsync(p =>
                p.PhoneNumber == user.PhoneNumber ||
                (p.FirstName == user.FirstName && p.LastName == user.LastName));
            patientId = patient?.Id;
        }

        var newAccessToken  = _jwtService.GenerateAccessToken(user, patientId);
        var newRefreshToken = JwtService.GenerateRefreshToken();
        await _authService.StoreRefreshTokenAsync(user.Id, newRefreshToken);

        return Ok(new
        {
            accessToken  = newAccessToken,
            refreshToken = newRefreshToken,
            expiresIn    = 900
        });
    }

    /// <summary>POST /api/auth/logout — revokes the refresh token.</summary>
    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        var userId = GetCurrentUserId();
        if (userId.HasValue)
            await _authService.LogoutAsync(userId.Value);

        return Ok(new { message = "Logged out" });
    }

    private Guid? GetCurrentUserId()
    {
        var sub = User.FindFirstValue(ClaimTypes.NameIdentifier)
               ?? User.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }
}

// ─── Patients ────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class PatientsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PatientsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetPatients([FromQuery] string? search = null)
    {
        var query = _context.Patients.AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var s = search.Trim();
            query = query.Where(p =>
                p.FirstName.Contains(s) ||
                p.LastName.Contains(s) ||
                p.PhoneNumber.Contains(s) ||
                p.IdNumber.Contains(s));
        }

        var patients = await query
            .OrderBy(p => p.LastName)
            .Select(p => new
            {
                id                = p.Id,
                firstName         = p.FirstName,
                lastName          = p.LastName,
                phoneNumber       = p.PhoneNumber,
                idNumber          = p.IdNumber,
                dateOfBirth       = p.DateOfBirth,
                preferredLanguage = p.PreferredLanguage,
                chronicConditions = p.ChronicConditions,
                homeAddress       = p.HomeAddress
            })
            .ToListAsync();

        return Ok(patients);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPatient(Guid id)
    {
        var patient = await _context.Patients
            .Include(p => p.Medications.Where(m => m.IsActive))
            .Include(p => p.Appointments.Where(a => a.Status == "scheduled"))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (patient == null)
            return NotFound();

        return Ok(new
        {
            id                    = patient.Id,
            firstName             = patient.FirstName,
            lastName              = patient.LastName,
            phoneNumber           = patient.PhoneNumber,
            idNumber              = patient.IdNumber,
            dateOfBirth           = patient.DateOfBirth,
            preferredLanguage     = patient.PreferredLanguage,
            chronicConditions     = patient.ChronicConditions,
            allergies             = patient.Allergies,
            homeAddress           = patient.HomeAddress,
            emergencyContactName  = patient.EmergencyContactName,
            emergencyContactPhone = patient.EmergencyContactPhone,
            medications = patient.Medications.Select(m => new
            {
                id            = m.Id,
                name          = m.Name,
                dosage        = m.Dosage,
                frequency     = m.Frequency,
                reminderTimes = m.ReminderTimes
            }),
            upcomingAppointments = patient.Appointments.Select(a => new
            {
                id                = a.Id,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType   = a.AppointmentType,
                notes             = a.Notes
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreatePatient([FromBody] CreatePatientRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var existing = await _context.Patients
            .FirstOrDefaultAsync(p =>
                p.IdNumber == request.IdNumber || p.PhoneNumber == request.PhoneNumber);

        if (existing != null)
            return BadRequest(new { message = "Patient with this ID number or phone already exists" });

        var patient = new Patient
        {
            Id                    = Guid.NewGuid(),
            FirstName             = request.FirstName.Trim(),
            LastName              = request.LastName.Trim(),
            PhoneNumber           = request.PhoneNumber.Trim(),
            IdNumber              = request.IdNumber.Trim(),
            DateOfBirth           = request.DateOfBirth,
            PreferredLanguage     = request.PreferredLanguage ?? "en",
            ChronicConditions     = request.ChronicConditions ?? new List<string>(),
            Allergies             = request.Allergies ?? new List<string>(),
            HomeAddress           = request.HomeAddress,
            EmergencyContactName  = request.EmergencyContactName,
            EmergencyContactPhone = request.EmergencyContactPhone,
            CreatedAt             = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, new { id = patient.Id });
    }
}

// ─── Appointments ─────────────────────────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
[Authorize]
[EnableRateLimiting("api")]
public class AppointmentsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AppointmentsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAppointments([FromQuery] string? filter = null)
    {
        var query = _context.Appointments
            .Include(a => a.Patient)
            .Include(a => a.Clinic)
            .AsQueryable();

        var today = DateTime.Today;
        query = filter switch
        {
            "today"     => query.Where(a => a.ScheduledDateTime.Date == today && a.Status == "scheduled"),
            "upcoming"  => query.Where(a => a.ScheduledDateTime.Date > today  && a.Status == "scheduled"),
            "completed" => query.Where(a => a.Status == "completed"),
            "missed"    => query.Where(a => a.Status == "missed"),
            _           => query.Where(a => a.Status != "cancelled")
        };

        var appointments = await query
            .OrderBy(a => a.ScheduledDateTime)
            .Select(a => new
            {
                id                = a.Id,
                patientId         = a.PatientId,
                patientName       = $"{a.Patient.FirstName} {a.Patient.LastName}",
                patientPhone      = a.Patient.PhoneNumber,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType   = a.AppointmentType,
                status            = a.Status,
                notes             = a.Notes,
                clinicName        = a.Clinic != null ? a.Clinic.Name : null
            })
            .ToListAsync();

        return Ok(appointments);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var patient = await _context.Patients.FindAsync(request.PatientId);
        if (patient == null)
            return BadRequest(new { message = "Patient not found" });

        var appointment = new Appointment
        {
            Id                = Guid.NewGuid(),
            PatientId         = request.PatientId,
            ClinicId          = request.ClinicId,
            ScheduledDateTime = request.ScheduledDateTime,
            AppointmentType   = request.AppointmentType,
            Notes             = request.Notes,
            Status            = "scheduled",
            CreatedAt         = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAppointments), new { id = appointment.Id });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateAppointmentStatus(Guid id, [FromBody] UpdateStatusRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var appointment = await _context.Appointments.FindAsync(id);
        if (appointment == null)
            return NotFound();

        appointment.Status = request.Status;
        if (request.Status == "completed")
            appointment.CompletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok();
    }
}

// ─── Emergency ───────────────────────────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("emergency")]
public class EmergencyController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EmergencyController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// POST /api/emergency — intentionally public (no [Authorize]) so anonymous
    /// guest callers can report emergencies without a token.
    /// Rate-limited to 30/min per IP to prevent abuse.
    /// </summary>
    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> CreateEmergency([FromBody] CreateEmergencyRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var emergency = new EmergencyCall
        {
            Id                  = Guid.NewGuid(),
            PatientId           = request.PatientId,
            CallerName          = request.IsAnonymous ? "Anonymous" : request.CallerName,
            CallerPhone         = request.IsAnonymous ? null : request.CallerPhone,
            EmergencyType       = request.EmergencyType,
            Priority            = request.Priority,
            Description         = request.Description,
            LocationDescription = request.Location,
            Latitude            = request.Latitude,
            Longitude           = request.Longitude,
            CallTime            = DateTime.UtcNow,
            Status              = "pending",
            IsAnonymous         = request.IsAnonymous
        };

        _context.EmergencyCalls.Add(emergency);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetEmergencies), new { id = emergency.Id });
    }

    [HttpGet]
    [Authorize]
    public async Task<IActionResult> GetEmergencies()
    {
        var emergencies = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .Where(e => e.Status != "completed" && e.Status != "cancelled")
            .OrderByDescending(e => e.CallTime)
            .Select(e => new
            {
                id                  = e.Id,
                patientName         = e.Patient != null ? $"{e.Patient.FirstName} {e.Patient.LastName}" : e.CallerName,
                phone               = e.Patient != null ? e.Patient.PhoneNumber : e.CallerPhone,
                emergencyType       = e.EmergencyType,
                description         = e.Description,
                locationDescription = e.LocationDescription,
                latitude            = e.Latitude,
                longitude           = e.Longitude,
                callTime            = e.CallTime,
                status              = e.Status,
                isAnonymous         = e.PatientId == null
            })
            .ToListAsync();

        return Ok(emergencies);
    }
}

// ─── Clinics ─────────────────────────────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
[AllowAnonymous]
[EnableRateLimiting("api")]
public class ClinicsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ClinicsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("nearest")]
    public async Task<IActionResult> GetNearestClinics([FromQuery] double lat, [FromQuery] double lng)
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .Select(c => new
            {
                id       = c.Id,
                name     = c.Name,
                address  = c.Address,
                latitude = c.Latitude,
                longitude = c.Longitude,
                phone    = c.PhoneNumber,
                services = c.Services ?? new List<string>()
            })
            .ToListAsync();

        var clinicsWithDistance = clinics
            .Select(c => new
            {
                c.id, c.name, c.address, c.latitude, c.longitude, c.phone, c.services,
                distance = CalculateDistance(lat, lng, c.latitude, c.longitude)
            })
            .OrderBy(c => c.distance)
            .Take(10)
            .ToList();

        return Ok(clinicsWithDistance);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .Select(c => new
            {
                id             = c.Id,
                name           = c.Name,
                address        = c.Address,
                phoneNumber    = c.PhoneNumber,
                operatingHours = c.OperatingHours,
                hasAmbulance   = c.HasAmbulance,
                latitude       = c.Latitude,
                longitude      = c.Longitude,
                services       = c.Services
            })
            .ToListAsync();
        return Ok(clinics);
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        var dLat = ToRad(lat2 - lat1);
        var dLon = ToRad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRad(lat1)) * Math.Cos(ToRad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }

    private static double ToRad(double deg) => deg * Math.PI / 180;
}

// ─── Stats (public read, admin write) ────────────────────────────────────────

[ApiController]
[Route("api/[controller]")]
[EnableRateLimiting("api")]
public class StatsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public StatsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("stats")]
    [AllowAnonymous]
    public async Task<IActionResult> GetPlatformStats()
    {
        var totalPatients = await _context.Patients.CountAsync();
        var activeClinics = await _context.Clinics.CountAsync(c => c.IsActive);

        return Ok(new { totalPatients, activeClinics });
    }

    /// <summary>Admin-only: reset a user's password and return a temporary one.</summary>
    [HttpPost("reset-user-password")]
    [Authorize(Roles = "system_admin,clinic_admin")]
    public async Task<IActionResult> ResetUserPassword([FromBody] ResetPasswordRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user == null)
            return NotFound(new { message = "User not found" });

        var newPassword  = PasswordGenerator.GenerateSecurePassword(12);
        user.PasswordHash            = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.RequirePasswordChange   = true;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Password reset successfully",
            user = new
            {
                name              = $"{user.FirstName} {user.LastName}",
                email             = user.Email,
                temporaryPassword = newPassword,
                role              = user.Role
            }
        });
    }
}

// ─── Patient Self-Service ─────────────────────────────────────────────────────

[ApiController]
[Route("api/patient")]
[EnableRateLimiting("api")]
public class PatientSelfServiceController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly JwtService _jwtService;
    private readonly IAuthService _authService;

    public PatientSelfServiceController(
        ApplicationDbContext context,
        JwtService jwtService,
        IAuthService authService)
    {
        _context     = context;
        _jwtService  = jwtService;
        _authService = authService;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("register")]
    public async Task<IActionResult> Register([FromBody] PatientRegisterRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        if (await _context.Users.AnyAsync(u => u.Email == request.Email.ToLower()))
            return BadRequest(new { message = "An account with this email already exists." });

        if (await _context.Patients.AnyAsync(p => p.IdNumber == request.IdNumber))
            return BadRequest(new { message = "A patient with this ID number is already registered." });

        var patient = new Patient
        {
            Id                    = Guid.NewGuid(),
            IdNumber              = request.IdNumber.Trim(),
            FirstName             = request.FirstName.Trim(),
            LastName              = request.LastName.Trim(),
            DateOfBirth           = request.DateOfBirth,
            PhoneNumber           = request.PhoneNumber.Trim(),
            PreferredLanguage     = request.PreferredLanguage ?? "en",
            HomeAddress           = request.HomeAddress,
            EmergencyContactName  = request.EmergencyContactName,
            EmergencyContactPhone = request.EmergencyContactPhone,
            CreatedAt             = DateTime.UtcNow
        };

        var user = new User
        {
            Id                    = Guid.NewGuid(),
            Email                 = request.Email.Trim().ToLower(),
            PasswordHash          = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName             = request.FirstName.Trim(),
            LastName              = request.LastName.Trim(),
            PhoneNumber           = request.PhoneNumber.Trim(),
            Role                  = "patient",
            IsActive              = true,
            RequirePasswordChange = false,
            CreatedAt             = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var accessToken  = _jwtService.GenerateAccessToken(user, patient.Id);
        var refreshToken = JwtService.GenerateRefreshToken();
        await _authService.StoreRefreshTokenAsync(user.Id, refreshToken);

        return Ok(new
        {
            accessToken,
            refreshToken,
            expiresIn = 900,
            user = new
            {
                id                    = user.Id,
                email                 = user.Email,
                firstName             = user.FirstName,
                lastName              = user.LastName,
                role                  = user.Role,
                patientId             = patient.Id,
                requirePasswordChange = false
            }
        });
    }

    [HttpGet("{patientId}/appointments")]
    [Authorize]
    public async Task<IActionResult> GetAppointments(Guid patientId)
    {
        var appointments = await _context.Appointments
            .Include(a => a.Clinic)
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.ScheduledDateTime)
            .Select(a => new
            {
                id                = a.Id,
                patientId         = a.PatientId,
                clinicId          = a.ClinicId,
                clinicName        = a.Clinic != null ? a.Clinic.Name : null,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType   = a.AppointmentType,
                status            = a.Status,
                notes             = a.Notes
            })
            .ToListAsync();

        return Ok(appointments);
    }

    [HttpGet("{patientId}/medications")]
    [Authorize]
    public async Task<IActionResult> GetMedications(Guid patientId)
    {
        var medications = await _context.Medications
            .Where(m => m.PatientId == patientId && m.IsActive)
            .Select(m => new
            {
                id           = m.Id,
                name         = m.Name,
                dosage       = m.Dosage,
                frequency    = m.Frequency,
                instructions = m.Instructions,
                startDate    = m.StartDate,
                isActive     = m.IsActive
            })
            .ToListAsync();

        return Ok(medications);
    }

    [HttpGet("{patientId}/medication-logs/today")]
    [Authorize]
    public async Task<IActionResult> GetTodayLogs(Guid patientId)
    {
        var today = DateTime.UtcNow.Date;
        var logs = await _context.MedicationLogs
            .Include(l => l.Medication)
            .Where(l => l.Medication.PatientId == patientId && l.ScheduledTime.Date == today)
            .Select(l => new
            {
                id           = l.Id,
                medicationId = l.MedicationId,
                wasTaken     = l.WasTaken,
                takenTime    = l.TakenTime,
                notes        = l.Notes
            })
            .ToListAsync();

        return Ok(logs);
    }

    [HttpPost("medications/{medicationId}/log")]
    [Authorize]
    public async Task<IActionResult> LogDose(Guid medicationId, [FromBody] LogDoseRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var today = DateTime.UtcNow.Date;
        var existing = await _context.MedicationLogs
            .FirstOrDefaultAsync(l => l.MedicationId == medicationId && l.ScheduledTime.Date == today);

        if (existing != null)
        {
            existing.WasTaken = request.Taken;
            existing.TakenTime = request.Taken ? DateTime.UtcNow : null;
            existing.Notes = request.Taken
                ? "Self-reported via mobile app"
                : "Reported as missed via mobile";
        }
        else
        {
            _context.MedicationLogs.Add(new MedicationLog
            {
                Id           = Guid.NewGuid(),
                MedicationId = medicationId,
                ScheduledTime = DateTime.UtcNow,
                TakenTime    = request.Taken ? DateTime.UtcNow : null,
                WasTaken     = request.Taken,
                Notes        = request.Taken
                    ? "Self-reported via mobile app"
                    : "Reported as missed via mobile"
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPut("{patientId}/profile")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(Guid patientId, [FromBody] UpdatePatientProfileRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(ModelState);

        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null)
            return NotFound();

        patient.PhoneNumber              = request.PhoneNumber ?? patient.PhoneNumber;
        patient.AlternativePhoneNumber   = request.AlternativePhoneNumber;
        patient.HomeAddress              = request.HomeAddress;
        patient.PreferredLanguage        = request.PreferredLanguage ?? patient.PreferredLanguage;
        patient.EmergencyContactName     = request.EmergencyContactName;
        patient.EmergencyContactPhone    = request.EmergencyContactPhone;
        patient.UpdatedAt                = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { success = true });
    }
}

// ─── Request DTOs with validation ────────────────────────────────────────────

public class LoginRequest
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email address")]
    [MaxLength(254)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required")]
    [MinLength(8, ErrorMessage = "Password must be at least 8 characters")]
    [MaxLength(128)]
    public string Password { get; set; } = string.Empty;
}

public class RefreshRequest
{
    [Required] public string AccessToken  { get; set; } = string.Empty;
    [Required] public string RefreshToken { get; set; } = string.Empty;
}

public class PatientRegisterRequest
{
    [Required][MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required][MaxLength(100)] public string LastName  { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{13}$", ErrorMessage = "South African ID number must be 13 digits")]
    public string IdNumber { get; set; } = string.Empty;

    [Required] public DateTime DateOfBirth { get; set; }

    [Required]
    [RegularExpression(@"^\+?[\d\s\-]{7,20}$", ErrorMessage = "Invalid phone number")]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required][EmailAddress][MaxLength(254)] public string Email    { get; set; } = string.Empty;

    [Required]
    [MinLength(8, ErrorMessage  = "Password must be at least 8 characters")]
    [MaxLength(128)]
    [RegularExpression(
        @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d).+$",
        ErrorMessage = "Password must contain at least one uppercase letter, one lowercase letter, and one number")]
    public string Password { get; set; } = string.Empty;

    [MaxLength(10)]  public string? PreferredLanguage    { get; set; }
    [MaxLength(500)] public string? HomeAddress          { get; set; }
    [MaxLength(150)] public string? EmergencyContactName { get; set; }

    [RegularExpression(@"^\+?[\d\s\-]{7,20}$", ErrorMessage = "Invalid emergency contact phone")]
    [MaxLength(20)]
    public string? EmergencyContactPhone { get; set; }
}

public class CreatePatientRequest
{
    [Required][MaxLength(100)] public string FirstName { get; set; } = string.Empty;
    [Required][MaxLength(100)] public string LastName  { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\+?[\d\s\-]{7,20}$", ErrorMessage = "Invalid phone number")]
    [MaxLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    [RegularExpression(@"^\d{13}$", ErrorMessage = "South African ID number must be 13 digits")]
    public string IdNumber { get; set; } = string.Empty;

    [Required] public DateTime DateOfBirth { get; set; }

    [MaxLength(10)]  public string?       PreferredLanguage    { get; set; }
    public List<string>? ChronicConditions { get; set; }
    public List<string>? Allergies         { get; set; }
    [MaxLength(500)] public string?       HomeAddress          { get; set; }
    [MaxLength(150)] public string?       EmergencyContactName { get; set; }
    [MaxLength(20)]  public string?       EmergencyContactPhone { get; set; }
}

public class CreateAppointmentRequest
{
    [Required] public Guid PatientId { get; set; }
    public Guid? ClinicId { get; set; }

    [Required] public DateTime ScheduledDateTime { get; set; }

    [Required][MaxLength(100)] public string AppointmentType { get; set; } = string.Empty;
    [MaxLength(1000)]          public string? Notes          { get; set; }
}

public class UpdateStatusRequest
{
    [Required]
    [RegularExpression(@"^(scheduled|completed|missed|cancelled)$",
        ErrorMessage = "Status must be one of: scheduled, completed, missed, cancelled")]
    public string Status { get; set; } = string.Empty;
}

public class CreateEmergencyRequest
{
    public Guid?   PatientId   { get; set; }
    [MaxLength(150)] public string? CallerName  { get; set; }

    [RegularExpression(@"^\+?[\d\s\-]{7,20}$", ErrorMessage = "Invalid phone number")]
    [MaxLength(20)]
    public string? CallerPhone  { get; set; }

    [Required]
    [RegularExpression(@"^(medical|trauma|fire|other)$",
        ErrorMessage = "EmergencyType must be: medical, trauma, fire, or other")]
    public string EmergencyType { get; set; } = "medical";

    [Required]
    [RegularExpression(@"^(low|medium|high|critical)$",
        ErrorMessage = "Priority must be: low, medium, high, or critical")]
    public string Priority      { get; set; } = "high";

    [MaxLength(2000)] public string? Description { get; set; }
    [MaxLength(500)]  public string? Location     { get; set; }

    [Range(-90, 90,   ErrorMessage = "Latitude must be between -90 and 90")]
    public double? Latitude  { get; set; }

    [Range(-180, 180, ErrorMessage = "Longitude must be between -180 and 180")]
    public double? Longitude { get; set; }

    public bool IsAnonymous { get; set; } = false;
    public bool IsGuestCall { get; set; } = false;
}

public class ResetPasswordRequest
{
    [Required][EmailAddress][MaxLength(254)]
    public string Email { get; set; } = string.Empty;
}

public class LogDoseRequest
{
    [Required] public bool Taken { get; set; }
}

public class UpdatePatientProfileRequest
{
    [RegularExpression(@"^\+?[\d\s\-]{7,20}$", ErrorMessage = "Invalid phone number")]
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    [MaxLength(20)]  public string? AlternativePhoneNumber { get; set; }
    [MaxLength(500)] public string? HomeAddress            { get; set; }
    [MaxLength(10)]  public string? PreferredLanguage      { get; set; }
    [MaxLength(150)] public string? EmergencyContactName   { get; set; }
    [MaxLength(20)]  public string? EmergencyContactPhone  { get; set; }
}
