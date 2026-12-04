using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Web.Pages;

public class LoginModel : PageModel
{
    private readonly IAuthService _authService;

    public LoginModel(IAuthService authService)
    {
        _authService = authService;
    }

    [BindProperty]
    public LoginInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public void OnGet(string? message)
    {
        if (message == "password_changed")
        {
            SuccessMessage = "Password changed successfully. Please login with your new password.";
        }
        else if (message == "password_reset")
        {
            SuccessMessage = "Password reset successfully. Please login with your new password.";
        }
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var user = await _authService.AuthenticateAsync(Input.Email, Input.Password);

        if (user == null)
        {
            ErrorMessage = "Invalid email or password";
            return Page();
        }

        // Store user info in session
        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("UserEmail", user.Email);
        HttpContext.Session.SetString("UserRole", user.Role);
        HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

        // Enforce password change if required
        if (user.RequirePasswordChange)
        {
            return RedirectToPage("/Account/ChangePassword");
        }

        returnUrl ??= user.Role switch
        {
            "system_admin"  => "/admin/dashboard",
            "clinic_admin"  => "/admin/dashboard",
            "health_worker" => "/patients",
            "doctor"        => "/patients",
            "nurse"         => "/patients",
            "pharmacist"    => "/admin/stock",
            "patient"       => "/patient/dashboard",
            "caregiver"     => "/patient/dashboard",
            _               => "/patient/dashboard"
        };

        return LocalRedirect(returnUrl);
    }
}

public class LoginInput
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
}
