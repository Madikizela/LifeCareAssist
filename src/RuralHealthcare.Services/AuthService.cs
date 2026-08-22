using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;
using System.Security.Cryptography;

namespace RuralHealthcare.Services;

public class AuthService : IAuthService
{
    // After this many consecutive failed attempts the account is locked.
    private const int MaxFailedAttempts = 5;
    // How long an account stays locked after MaxFailedAttempts.
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthService(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    // ─── Authentication ──────────────────────────────────────────────────────

    public async Task<User?> AuthenticateAsync(string email, string password)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return null;

        // Check lockout
        if (user.LockoutUntil.HasValue && user.LockoutUntil > DateTime.UtcNow)
            return null;   // locked — caller should surface a 429 / account locked message

        if (!VerifyPassword(password, user.PasswordHash))
        {
            // Increment failed counter and possibly lock
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= MaxFailedAttempts)
                user.LockoutUntil = DateTime.UtcNow.Add(LockoutDuration);

            await _context.SaveChangesAsync();
            return null;
        }

        // Successful auth — reset lockout counters
        user.FailedLoginAttempts = 0;
        user.LockoutUntil = null;
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return user;
    }

    // ─── Account lockout helper (used by API controller for friendly message) ─

    public async Task<bool> IsLockedOutAsync(string email)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

        return user?.LockoutUntil.HasValue == true && user.LockoutUntil > DateTime.UtcNow;
    }

    // ─── Password change ─────────────────────────────────────────────────────

    public async Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return false;

        if (!VerifyPassword(currentPassword, user.PasswordHash))
            return false;

        user.PasswordHash = HashPassword(newPassword);
        user.RequirePasswordChange = false;
        await _context.SaveChangesAsync();

        return true;
    }

    // ─── Password reset (persisted to DB) ────────────────────────────────────

    public async Task<string> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return string.Empty;

        // Invalidate any existing tokens for this user
        var existing = await _context.PasswordResetTokens
            .Where(t => t.UserId == user.Id && t.UsedAt == null && t.ExpiresAt > DateTime.UtcNow)
            .ToListAsync();
        _context.PasswordResetTokens.RemoveRange(existing);

        var rawToken = GenerateSecureToken();

        _context.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id        = Guid.NewGuid(),
            UserId    = user.Id,
            Token     = rawToken,          // stored plain — short-lived & single-use
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            CreatedAt = DateTime.UtcNow,
        });

        await _context.SaveChangesAsync();
        return rawToken;
    }

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword)
    {
        if (!await ValidatePasswordResetTokenAsync(email, token))
            return false;

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return false;

        var tokenRecord = await _context.PasswordResetTokens
            .FirstOrDefaultAsync(t =>
                t.UserId == user.Id &&
                t.Token == token &&
                t.UsedAt == null &&
                t.ExpiresAt > DateTime.UtcNow);

        if (tokenRecord == null)
            return false;

        user.PasswordHash = HashPassword(newPassword);
        user.RequirePasswordChange = false;
        tokenRecord.UsedAt = DateTime.UtcNow;   // mark consumed

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ValidatePasswordResetTokenAsync(string email, string token)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return false;

        return await _context.PasswordResetTokens
            .AnyAsync(t =>
                t.UserId == user.Id &&
                t.Token == token &&
                t.UsedAt == null &&
                t.ExpiresAt > DateTime.UtcNow);
    }

    // ─── Refresh token ────────────────────────────────────────────────────────

    /// <summary>Stores a hashed copy of the refresh token on the user row.</summary>
    public async Task StoreRefreshTokenAsync(Guid userId, string rawRefreshToken)
    {
        var user = await _context.Users.FindAsync(userId)
            ?? throw new InvalidOperationException($"User {userId} not found.");

        using var sha = SHA256.Create();
        user.RefreshTokenHash = Convert.ToBase64String(
            sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawRefreshToken)));
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(
            int.TryParse(_configuration["Jwt:RefreshTokenExpiryDays"], out var d) ? d : 30);

        await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Validates a raw refresh token against the stored hash.
    /// Returns the user if valid; null otherwise.
    /// </summary>
    public async Task<User?> ValidateRefreshTokenAsync(Guid userId, string rawRefreshToken)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive);

        if (user?.RefreshTokenHash is null || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
            return null;

        using var sha = SHA256.Create();
        var hash = Convert.ToBase64String(
            sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(rawRefreshToken)));

        return hash == user.RefreshTokenHash ? user : null;
    }

    /// <summary>Invalidates (rotates out) the stored refresh token on logout.</summary>
    public async Task RevokeRefreshTokenAsync(Guid userId)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user is null) return;

        user.RefreshTokenHash = null;
        user.RefreshTokenExpiresAt = null;
        await _context.SaveChangesAsync();
    }

    // ─── Role check ──────────────────────────────────────────────────────────

    public async Task<bool> IsUserAuthorizedAsync(Guid userId, string requiredRole)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null || !user.IsActive)
            return false;

        return requiredRole.ToLower() switch
        {
            "system_admin"  => user.Role == "system_admin",
            "clinic_admin"  => user.Role is "system_admin" or "clinic_admin",
            "health_worker" => user.Role is "system_admin" or "clinic_admin" or "health_worker",
            "caregiver"     => user.Role is "system_admin" or "clinic_admin" or "health_worker" or "caregiver",
            _               => true
        };
    }

    public async Task LogoutAsync(Guid userId)
    {
        await RevokeRefreshTokenAsync(userId);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    public string HashPassword(string password) =>
        BCrypt.Net.BCrypt.HashPassword(password, 12);

    public bool VerifyPassword(string password, string hash)
    {
        try { return BCrypt.Net.BCrypt.Verify(password, hash); }
        catch { return false; }
    }

    private static string GenerateSecureToken()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}
