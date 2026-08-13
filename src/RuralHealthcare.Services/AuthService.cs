using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace RuralHealthcare.Services;

public class AuthService : IAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly Dictionary<string, (string Token, DateTime Expiry)> _resetTokens = new();

    public AuthService(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    public async Task<User?> AuthenticateAsync(string email, string password)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null || !VerifyPassword(password, user.PasswordHash))
        {
            return null;
        }

        // Update last login
        user.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return user;
    }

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

    public async Task<string> GeneratePasswordResetTokenAsync(string email)
    {
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return string.Empty;

        var token = GenerateSecureToken();
        var expiry = DateTime.UtcNow.AddHours(1); // Token expires in 1 hour

        _resetTokens[email.ToLower()] = (token, expiry);

        return token;
    }

    public async Task<bool> ResetPasswordAsync(string email, string token, string newPassword)
    {
        if (!await ValidatePasswordResetTokenAsync(email, token))
            return false;

        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.IsActive);

        if (user == null)
            return false;

        user.PasswordHash = HashPassword(newPassword);
        user.RequirePasswordChange = false;
        await _context.SaveChangesAsync();

        // Remove used token
        _resetTokens.Remove(email.ToLower());

        return true;
    }

    public Task<bool> ValidatePasswordResetTokenAsync(string email, string token)
    {
        if (!_resetTokens.TryGetValue(email.ToLower(), out var tokenData))
            return Task.FromResult(false);

        if (DateTime.UtcNow > tokenData.Expiry)
        {
            _resetTokens.Remove(email.ToLower());
            return Task.FromResult(false);
        }

        return Task.FromResult(tokenData.Token == token);
    }

    public string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, 12);
    }

    public bool VerifyPassword(string password, string hash)
    {
        try
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        catch
        {
            return false;
        }
    }

    public async Task LogoutAsync(Guid userId)
    {
        // Could log logout activity here if needed
        await Task.CompletedTask;
    }

    public async Task<bool> IsUserAuthorizedAsync(Guid userId, string requiredRole)
    {
        var user = await _context.Users.FindAsync(userId);
        if (user == null || !user.IsActive)
            return false;

        return requiredRole.ToLower() switch
        {
            "system_admin" => user.Role == "system_admin",
            "clinic_admin" => user.Role is "system_admin" or "clinic_admin",
            "health_worker" => user.Role is "system_admin" or "clinic_admin" or "health_worker",
            "caregiver" => user.Role is "system_admin" or "clinic_admin" or "health_worker" or "caregiver",
            _ => true // patient level access
        };
    }

    private string GenerateSecureToken()
    {
        using var rng = RandomNumberGenerator.Create();
        var bytes = new byte[32];
        rng.GetBytes(bytes);
        return Convert.ToBase64String(bytes).Replace("+", "-").Replace("/", "_").Replace("=", "");
    }
}