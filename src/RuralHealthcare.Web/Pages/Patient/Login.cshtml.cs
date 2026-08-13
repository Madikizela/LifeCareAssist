using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;

namespace RuralHealthcare.Web.Pages.Patient;

public class PatientLoginModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public PatientLoginModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public PatientLoginInput Input { get; set; } = new();

    public string? ErrorMessage { get; set; }
    public string? SuccessMessage { get; set; }

    public void OnGet(string? message)
    {
        if (message == "registered")
            SuccessMessage = "Account created successfully! Please sign in.";
        else if (message == "password_changed")
            SuccessMessage = "Password changed successfully.";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var authService = new AuthService(_context,
            HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());

        var user = await authService.AuthenticateAsync(Input.Email, Input.Password);

        if (user == null || user.Role != "patient")
        {
            ErrorMessage = "Invalid email or password. Please try again.";
            return Page();
        }

        // Find the patient record linked to this email/phone
        var patient = await _context.Patients
            .FirstOrDefaultAsync(p => p.PhoneNumber == user.PhoneNumber || p.FirstName == user.FirstName && p.LastName == user.LastName);

        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("UserEmail", user.Email);
        HttpContext.Session.SetString("UserRole", user.Role);
        HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");

        if (patient != null)
            HttpContext.Session.SetString("PatientId", patient.Id.ToString());

        return RedirectToPage("/Patient/Dashboard");
    }
}

public class PatientLoginInput
{
    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string Password { get; set; } = string.Empty;
}
