using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Web.Pages.Account;

public class ResetPasswordModel : PageModel
{
    private readonly IAuthService _authService;

    public ResetPasswordModel(IAuthService authService)
    {
        _authService = authService;
    }

    [BindProperty]
    public ResetPasswordInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string email, string token)
    {
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        {
            return RedirectToPage("/Account/ForgotPassword");
        }

        var isValid = await _authService.ValidatePasswordResetTokenAsync(email, token);
        if (!isValid)
        {
            ErrorMessage = "Invalid or expired reset token.";
            return Page();
        }

        Input.Email = email;
        Input.Token = token;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (Input.Password != Input.ConfirmPassword)
        {
            ErrorMessage = "Password and confirmation do not match.";
            return Page();
        }

        var success = await _authService.ResetPasswordAsync(Input.Email, Input.Token, Input.Password);
        
        if (!success)
        {
            ErrorMessage = "Invalid or expired reset token.";
            return Page();
        }

        return RedirectToPage("/Login", new { message = "password_reset" });
    }
}

public class ResetPasswordInput
{
    public string Email { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string ConfirmPassword { get; set; } = string.Empty;
}