namespace RuralHealthcare.Core.Entities;

public class User
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Role { get; set; } = "patient"; // system_admin, clinic_admin, doctor, nurse, pharmacist, health_worker, caregiver, patient
    public string? PhoneNumber { get; set; }
    public Guid? ClinicId { get; set; }
    public bool IsActive { get; set; } = true;
    public bool RequirePasswordChange { get; set; } = true;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }

    // Account lockout
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutUntil { get; set; }

    // Refresh token (latest active token stored hashed)
    public string? RefreshTokenHash { get; set; }
    public DateTime? RefreshTokenExpiresAt { get; set; }
}
