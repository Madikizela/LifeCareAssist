using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Services.Interfaces;

public interface IAuthService
{
    Task<User?> AuthenticateAsync(string email, string password);
    Task<bool> IsLockedOutAsync(string email);
    Task<bool> ChangePasswordAsync(Guid userId, string currentPassword, string newPassword);
    Task<string> GeneratePasswordResetTokenAsync(string email);
    Task<bool> ResetPasswordAsync(string email, string token, string newPassword);
    Task<bool> ValidatePasswordResetTokenAsync(string email, string token);
    Task StoreRefreshTokenAsync(Guid userId, string rawRefreshToken);
    Task<User?> ValidateRefreshTokenAsync(Guid userId, string rawRefreshToken);
    Task RevokeRefreshTokenAsync(Guid userId);
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    Task LogoutAsync(Guid userId);
    Task<bool> IsUserAuthorizedAsync(Guid userId, string requiredRole);
}
