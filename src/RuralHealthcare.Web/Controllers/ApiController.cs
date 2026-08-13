using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using System.Text.Json;

namespace RuralHealthcare.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public AuthController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);

        if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid credentials" });
        }

        // Don't allow system_admin on mobile
        if (user.Role == "system_admin")
        {
            return Unauthorized(new { message = "System admin access not allowed on mobile" });
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return Ok(new
        {
            user = new
            {
                id = user.Id,
                email = user.Email,
                firstName = user.FirstName,
                lastName = user.LastName,
                role = user.Role,
                clinicId = user.ClinicId,
                requirePasswordChange = user.RequirePasswordChange
            },
            token = GenerateToken(user) // Simple token for demo
        });
    }

    private string GenerateToken(User user)
    {
        // Simple token - in production use JWT
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes($"{user.Id}:{user.Email}:{DateTime.UtcNow.Ticks}"));
    }
}

[ApiController]
[Route("api/[controller]")]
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
            query = query.Where(p => 
                p.FirstName.Contains(search) || 
                p.LastName.Contains(search) || 
                p.PhoneNumber.Contains(search) ||
                p.IdNumber.Contains(search));
        }

        var patients = await query
            .OrderBy(p => p.LastName)
            .Select(p => new
            {
                id = p.Id,
                firstName = p.FirstName,
                lastName = p.LastName,
                phoneNumber = p.PhoneNumber,
                idNumber = p.IdNumber,
                dateOfBirth = p.DateOfBirth,
                preferredLanguage = p.PreferredLanguage,
                chronicConditions = p.ChronicConditions,
                homeAddress = p.HomeAddress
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
            id = patient.Id,
            firstName = patient.FirstName,
            lastName = patient.LastName,
            phoneNumber = patient.PhoneNumber,
            idNumber = patient.IdNumber,
            dateOfBirth = patient.DateOfBirth,
            preferredLanguage = patient.PreferredLanguage,
            chronicConditions = patient.ChronicConditions,
            allergies = patient.Allergies,
            homeAddress = patient.HomeAddress,
            emergencyContactName = patient.EmergencyContactName,
            emergencyContactPhone = patient.EmergencyContactPhone,
            medications = patient.Medications.Select(m => new
            {
                id = m.Id,
                name = m.Name,
                dosage = m.Dosage,
                frequency = m.Frequency,
                reminderTimes = m.ReminderTimes
            }),
            upcomingAppointments = patient.Appointments.Select(a => new
            {
                id = a.Id,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType = a.AppointmentType,
                notes = a.Notes
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> CreatePatient([FromBody] CreatePatientRequest request)
    {
        // Check if patient already exists
        var existing = await _context.Patients
            .FirstOrDefaultAsync(p => p.IdNumber == request.IdNumber || p.PhoneNumber == request.PhoneNumber);

        if (existing != null)
        {
            return BadRequest(new { message = "Patient with this ID number or phone already exists" });
        }

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            IdNumber = request.IdNumber,
            DateOfBirth = request.DateOfBirth,
            PreferredLanguage = request.PreferredLanguage ?? "en",
            ChronicConditions = request.ChronicConditions ?? new List<string>(),
            Allergies = request.Allergies ?? new List<string>(),
            HomeAddress = request.HomeAddress,
            EmergencyContactName = request.EmergencyContactName,
            EmergencyContactPhone = request.EmergencyContactPhone,
            CreatedAt = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPatient), new { id = patient.Id }, new { id = patient.Id });
    }
}

[ApiController]
[Route("api/[controller]")]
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
            "today" => query.Where(a => a.ScheduledDateTime.Date == today && a.Status == "scheduled"),
            "upcoming" => query.Where(a => a.ScheduledDateTime.Date > today && a.Status == "scheduled"),
            "completed" => query.Where(a => a.Status == "completed"),
            "missed" => query.Where(a => a.Status == "missed"),
            _ => query.Where(a => a.Status != "cancelled")
        };

        var appointments = await query
            .OrderBy(a => a.ScheduledDateTime)
            .Select(a => new
            {
                id = a.Id,
                patientId = a.PatientId,
                patientName = $"{a.Patient.FirstName} {a.Patient.LastName}",
                patientPhone = a.Patient.PhoneNumber,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType = a.AppointmentType,
                status = a.Status,
                notes = a.Notes,
                clinicName = a.Clinic != null ? a.Clinic.Name : null
            })
            .ToListAsync();

        return Ok(appointments);
    }

    [HttpPost]
    public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentRequest request)
    {
        var patient = await _context.Patients.FindAsync(request.PatientId);
        if (patient == null)
            return BadRequest(new { message = "Patient not found" });

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = request.PatientId,
            ClinicId = request.ClinicId,
            ScheduledDateTime = request.ScheduledDateTime,
            AppointmentType = request.AppointmentType,
            Notes = request.Notes,
            Status = "scheduled",
            CreatedAt = DateTime.UtcNow
        };

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetAppointments), new { id = appointment.Id });
    }

    [HttpPut("{id}/status")]
    public async Task<IActionResult> UpdateAppointmentStatus(Guid id, [FromBody] UpdateStatusRequest request)
    {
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

[ApiController]
[Route("api/[controller]")]
public class EmergencyController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public EmergencyController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost]
    public async Task<IActionResult> CreateEmergency([FromBody] CreateEmergencyRequest request)
    {
        var emergency = new EmergencyCall
        {
            Id = Guid.NewGuid(),
            PatientId = request.PatientId,
            CallerName = request.IsAnonymous ? "Anonymous" : request.CallerName,
            CallerPhone = request.IsAnonymous ? null : request.CallerPhone,
            EmergencyType = request.EmergencyType,
            Priority = request.Priority,
            Description = request.Description,
            LocationDescription = request.Location,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            CallTime = DateTime.UtcNow,
            Status = "pending",
            IsAnonymous = request.IsAnonymous
        };

        _context.EmergencyCalls.Add(emergency);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetEmergencies), new { id = emergency.Id });
    }

    [HttpGet]
    public async Task<IActionResult> GetEmergencies()
    {
        var emergencies = await _context.EmergencyCalls
            .Include(e => e.Patient)
            .Where(e => e.Status != "completed" && e.Status != "cancelled")
            .OrderByDescending(e => e.CallTime)
            .Select(e => new
            {
                id = e.Id,
                patientName = e.Patient != null ? $"{e.Patient.FirstName} {e.Patient.LastName}" : e.CallerName,
                phone = e.Patient != null ? e.Patient.PhoneNumber : e.CallerPhone,
                emergencyType = e.EmergencyType,
                description = e.Description,
                locationDescription = e.LocationDescription,
                latitude = e.Latitude,
                longitude = e.Longitude,
                callTime = e.CallTime,
                status = e.Status,
                isAnonymous = e.PatientId == null
            })
            .ToListAsync();

        return Ok(emergencies);
    }
}

[ApiController]
[Route("api/[controller]")]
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
                id = c.Id,
                name = c.Name,
                address = c.Address,
                latitude = c.Latitude,
                longitude = c.Longitude,
                phone = c.PhoneNumber,
                services = c.Services ?? new List<string>()
            })
            .ToListAsync();

        // Calculate distances and sort by proximity
        var clinicsWithDistance = clinics.Select(c => new
        {
            c.id,
            c.name,
            c.address,
            c.latitude,
            c.longitude,
            c.phone,
            c.services,
            distance = CalculateDistance(lat, lng, c.latitude, c.longitude)
        })
        .OrderBy(c => c.distance)
        .Take(10) // Return top 10 nearest clinics
        .ToList();

        return Ok(clinicsWithDistance);
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in kilometers
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }
}

[ApiController]
[Route("api/[controller]")]
public class StatsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public StatsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet("stats")]
    public async Task<IActionResult> GetPlatformStats()
    {
        var totalPatients = await _context.Patients.CountAsync();
        var activeClinics = await _context.Clinics.CountAsync(c => c.IsActive);

        return Ok(new
        {
            totalPatients,
            activeClinics
        });
    }

    [HttpPost("reset-user-password")]
    public async Task<IActionResult> ResetUserPassword([FromBody] ResetPasswordRequest request)
    {
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);
        if (user == null)
        {
            return NotFound(new { message = "User not found" });
        }

        // Generate new temporary password
        var newPassword = PasswordGenerator.GenerateSecurePassword(12);
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);

        // Update user
        user.PasswordHash = passwordHash;
        user.RequirePasswordChange = true;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            message = "Password reset successfully",
            user = new
            {
                name = $"{user.FirstName} {user.LastName}",
                email = user.Email,
                temporaryPassword = newPassword,
                role = user.Role
            }
        });
    }
}

// ─── Patient Self-Service API Controller ────────────────────────────────────
[ApiController]
[Route("api/patient")]
public class PatientSelfServiceController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PatientSelfServiceController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] PatientRegisterRequest request)
    {
        // Check duplicate email
        if (await _context.Users.AnyAsync(u => u.Email == request.Email.ToLower()))
            return BadRequest(new { message = "An account with this email already exists." });

        // Check duplicate ID
        if (await _context.Patients.AnyAsync(p => p.IdNumber == request.IdNumber))
            return BadRequest(new { message = "A patient with this ID number is already registered." });

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            IdNumber = request.IdNumber.Trim(),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            DateOfBirth = request.DateOfBirth,
            PhoneNumber = request.PhoneNumber.Trim(),
            PreferredLanguage = request.PreferredLanguage ?? "en",
            HomeAddress = request.HomeAddress,
            EmergencyContactName = request.EmergencyContactName,
            EmergencyContactPhone = request.EmergencyContactPhone,
            CreatedAt = DateTime.UtcNow
        };

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email.Trim().ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            PhoneNumber = request.PhoneNumber.Trim(),
            Role = "patient",
            IsActive = true,
            RequirePasswordChange = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        var token = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
            $"{user.Id}:{user.Email}:{DateTime.UtcNow.Ticks}"));

        return Ok(new
        {
            token,
            user = new
            {
                id = user.Id,
                email = user.Email,
                firstName = user.FirstName,
                lastName = user.LastName,
                role = user.Role,
                patientId = patient.Id,
                requirePasswordChange = false
            }
        });
    }

    [HttpGet("{patientId}/appointments")]
    public async Task<IActionResult> GetAppointments(Guid patientId)
    {
        var appointments = await _context.Appointments
            .Include(a => a.Clinic)
            .Where(a => a.PatientId == patientId)
            .OrderByDescending(a => a.ScheduledDateTime)
            .Select(a => new
            {
                id = a.Id,
                patientId = a.PatientId,
                clinicId = a.ClinicId,
                clinicName = a.Clinic != null ? a.Clinic.Name : null,
                scheduledDateTime = a.ScheduledDateTime,
                appointmentType = a.AppointmentType,
                status = a.Status,
                notes = a.Notes
            })
            .ToListAsync();

        return Ok(appointments);
    }

    [HttpGet("{patientId}/medications")]
    public async Task<IActionResult> GetMedications(Guid patientId)
    {
        var medications = await _context.Medications
            .Where(m => m.PatientId == patientId && m.IsActive)
            .Select(m => new
            {
                id = m.Id,
                name = m.Name,
                dosage = m.Dosage,
                frequency = m.Frequency,
                instructions = m.Instructions,
                startDate = m.StartDate,
                isActive = m.IsActive
            })
            .ToListAsync();

        return Ok(medications);
    }

    [HttpGet("{patientId}/medication-logs/today")]
    public async Task<IActionResult> GetTodayLogs(Guid patientId)
    {
        var today = DateTime.UtcNow.Date;
        var logs = await _context.MedicationLogs
            .Include(l => l.Medication)
            .Where(l => l.Medication.PatientId == patientId && l.ScheduledTime.Date == today)
            .Select(l => new
            {
                id = l.Id,
                medicationId = l.MedicationId,
                wasTaken = l.WasTaken,
                takenTime = l.TakenTime,
                notes = l.Notes
            })
            .ToListAsync();

        return Ok(logs);
    }

    [HttpPost("medications/{medicationId}/log")]
    public async Task<IActionResult> LogDose(Guid medicationId, [FromBody] LogDoseRequest request)
    {
        var today = DateTime.UtcNow.Date;
        var existing = await _context.MedicationLogs
            .FirstOrDefaultAsync(l => l.MedicationId == medicationId && l.ScheduledTime.Date == today);

        if (existing != null)
        {
            existing.WasTaken = request.Taken;
            existing.TakenTime = request.Taken ? DateTime.UtcNow : null;
            existing.Notes = request.Taken ? "Self-reported via mobile app" : "Reported as missed via mobile";
        }
        else
        {
            _context.MedicationLogs.Add(new MedicationLog
            {
                Id = Guid.NewGuid(),
                MedicationId = medicationId,
                ScheduledTime = DateTime.UtcNow,
                TakenTime = request.Taken ? DateTime.UtcNow : null,
                WasTaken = request.Taken,
                Notes = request.Taken ? "Self-reported via mobile app" : "Reported as missed via mobile"
            });
        }

        await _context.SaveChangesAsync();
        return Ok(new { success = true });
    }

    [HttpPut("{patientId}/profile")]
    public async Task<IActionResult> UpdateProfile(Guid patientId, [FromBody] UpdatePatientProfileRequest request)
    {
        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null) return NotFound();

        patient.PhoneNumber = request.PhoneNumber ?? patient.PhoneNumber;
        patient.AlternativePhoneNumber = request.AlternativePhoneNumber;
        patient.HomeAddress = request.HomeAddress;
        patient.PreferredLanguage = request.PreferredLanguage ?? patient.PreferredLanguage;
        patient.EmergencyContactName = request.EmergencyContactName;
        patient.EmergencyContactPhone = request.EmergencyContactPhone;
        patient.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        return Ok(new { success = true });
    }
}

// ─── Clinics list endpoint ───────────────────────────────────────────────────
[ApiController]
[Route("api/clinics")]
public class ClinicsListController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public ClinicsListController(ApplicationDbContext context) => _context = context;

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .Select(c => new
            {
                id = c.Id,
                name = c.Name,
                address = c.Address,
                phoneNumber = c.PhoneNumber,
                operatingHours = c.OperatingHours,
                hasAmbulance = c.HasAmbulance,
                latitude = c.Latitude,
                longitude = c.Longitude,
                services = c.Services
            })
            .ToListAsync();
        return Ok(clinics);
    }
}

// ─── New Request DTOs ────────────────────────────────────────────────────────
public class PatientRegisterRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? PreferredLanguage { get; set; }
    public string? HomeAddress { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
}

public class LogDoseRequest
{
    public bool Taken { get; set; }
}

public class UpdatePatientProfileRequest
{
    public string? PhoneNumber { get; set; }
    public string? AlternativePhoneNumber { get; set; }
    public string? HomeAddress { get; set; }
    public string? PreferredLanguage { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CreatePatientRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string? PreferredLanguage { get; set; }
    public List<string>? ChronicConditions { get; set; }
    public List<string>? Allergies { get; set; }
    public string? HomeAddress { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
}

public class CreateAppointmentRequest
{
    public Guid PatientId { get; set; }
    public Guid? ClinicId { get; set; }
    public DateTime ScheduledDateTime { get; set; }
    public string AppointmentType { get; set; } = string.Empty;
    public string? Notes { get; set; }
}

public class UpdateStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public class CreateEmergencyRequest
{
    public Guid? PatientId { get; set; }
    public string? CallerName { get; set; }
    public string? CallerPhone { get; set; }
    public string EmergencyType { get; set; } = "medical";
    public string Priority { get; set; } = "high";
    public string? Description { get; set; }
    public string? Location { get; set; } // Changed from LocationDescription for consistency
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool IsAnonymous { get; set; } = false;
    public bool IsGuestCall { get; set; } = false;
}

public class ResetPasswordRequest
{
    public string Email { get; set; } = string.Empty;
}