using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Web.Pages.Account;

public class ForgotPasswordModel : PageModel
{
    private readonly IAuthService _authService;
    private readonly IEmailService _emailService;

    public ForgotPasswordModel(IAuthService authService, IEmailService emailService)
    {
        _authService = authService;
        _emailService = emailService;
    }

    [BindProperty]
    public ForgotPasswordInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var token = await _authService.GeneratePasswordResetTokenAsync(Input.Email);
        
        if (!string.IsNullOrEmpty(token))
        {
            await _emailService.SendPasswordResetEmailAsync(Input.Email, token);
        }

        // Always show success message for security (don't reveal if email exists)
        SuccessMessage = "If an account with that email exists, a password reset link has been sent.";
        
        return Page();
    }
}

public class ForgotPasswordInput
{
    public string Email { get; set; } = string.Empty;
}