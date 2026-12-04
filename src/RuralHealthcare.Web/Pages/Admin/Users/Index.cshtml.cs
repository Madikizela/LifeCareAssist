using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;
using RuralHealthcare.Web.Infrastructure;

namespace RuralHealthcare.Web.Pages.Admin.Users;

public class UsersIndexModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public UsersIndexModel(ApplicationDbContext context)
    {
        _context = context;
    }

    public List<User> Users { get; set; } = new();
    
    [TempData]
    public string? SuccessMessage { get; set; }
    
    [TempData]
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        // Check authentication
        var userId = HttpContext.Session.GetString("UserId");
        var userRole = HttpContext.Session.GetString("UserRole");
        
        if (string.IsNullOrEmpty(userId) || !AuthorizationHelper.CanManageUsers(userRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var user = await _context.Users.FindAsync(Guid.Parse(userId));
        var clinicScope = AuthorizationHelper.GetClinicScope(userRole, user?.ClinicId);

        // Load users based on role
        if (clinicScope.HasValue)
        {
            // Clinic admin sees only users from their clinic
            Users = await _context.Users
                .Where(u => u.ClinicId == clinicScope.Value)
                .OrderBy(u => u.LastName)
                .ToListAsync();
        }
        else
        {
            // System admin sees all users
            Users = await _context.Users
                .OrderBy(u => u.LastName)
                .ToListAsync();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostResetPasswordAsync(Guid userId)
    {
        var currentUserId = HttpContext.Session.GetString("UserId");
        var currentUserRole = HttpContext.Session.GetString("UserRole");
        
        if (string.IsNullOrEmpty(currentUserId) || !AuthorizationHelper.CanManageUsers(currentUserRole))
        {
            return RedirectToPage("/AccessDenied");
        }

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
        {
            ErrorMessage = "User not found";
            return RedirectToPage();
        }

        // Generate new temporary password
        var newPassword = PasswordGenerator.GenerateSecurePassword(12);
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);

        // Update user
        user.PasswordHash = passwordHash;
        user.RequirePasswordChange = true;

        await _context.SaveChangesAsync();

        SuccessMessage = $"Password reset for {user.FirstName} {user.LastName}. New temporary password: {newPassword}";
        
        return RedirectToPage();
    }
}
