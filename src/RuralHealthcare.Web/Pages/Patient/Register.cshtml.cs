using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Core.Entities;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services;

namespace RuralHealthcare.Web.Pages.Patient;

public class RegisterModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public RegisterModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public PatientRegisterInput Input { get; set; } = new();

    public List<SelectListItem> Clinics { get; set; } = new();
    public string? ErrorMessage { get; set; }

    public async Task OnGetAsync()
    {
        await LoadClinicsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await LoadClinicsAsync();

        if (!ModelState.IsValid)
            return Page();

        // Check for duplicate ID number
        var idExists = await _context.Patients.AnyAsync(p => p.IdNumber == Input.IdNumber);
        if (idExists)
        {
            ErrorMessage = "A patient with this ID number is already registered.";
            return Page();
        }

        // Check for duplicate email among users
        var emailExists = await _context.Users.AnyAsync(u => u.Email == Input.Email);
        if (emailExists)
        {
            ErrorMessage = "An account with this email already exists.";
            return Page();
        }

        // Create the patient record
        var patient = new Core.Entities.Patient
        {
            Id = Guid.NewGuid(),
            IdNumber = Input.IdNumber.Trim(),
            FirstName = Input.FirstName.Trim(),
            LastName = Input.LastName.Trim(),
            DateOfBirth = Input.DateOfBirth,
            PhoneNumber = Input.PhoneNumber.Trim(),
            PreferredLanguage = Input.PreferredLanguage,
            HomeAddress = Input.HomeAddress,
            ClinicId = Input.ClinicId,
            EmergencyContactName = Input.EmergencyContactName,
            EmergencyContactPhone = Input.EmergencyContactPhone,
            CreatedAt = DateTime.UtcNow
        };

        // Create the user account linked to the patient
        var authService = new AuthService(_context, HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());
        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = Input.Email.Trim().ToLower(),
            PasswordHash = authService.HashPassword(Input.Password),
            FirstName = Input.FirstName.Trim(),
            LastName = Input.LastName.Trim(),
            PhoneNumber = Input.PhoneNumber.Trim(),
            Role = "patient",
            IsActive = true,
            RequirePasswordChange = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.Patients.Add(patient);
        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Auto-login after registration
        HttpContext.Session.SetString("UserId", user.Id.ToString());
        HttpContext.Session.SetString("UserEmail", user.Email);
        HttpContext.Session.SetString("UserRole", user.Role);
        HttpContext.Session.SetString("UserName", $"{user.FirstName} {user.LastName}");
        HttpContext.Session.SetString("PatientId", patient.Id.ToString());

        return RedirectToPage("/Patient/Dashboard");
    }

    private async Task LoadClinicsAsync()
    {
        Clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .Select(c => new SelectListItem { Value = c.Id.ToString(), Text = c.Name })
            .ToListAsync();
    }
}

public class PatientRegisterInput
{
    [System.ComponentModel.DataAnnotations.Required]
    public string IdNumber { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string FirstName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public string LastName { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    public DateTime DateOfBirth { get; set; } = DateTime.Today.AddYears(-25);

    [System.ComponentModel.DataAnnotations.Required]
    public string PhoneNumber { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.EmailAddress]
    public string Email { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.MinLength(8)]
    public string Password { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required]
    [System.ComponentModel.DataAnnotations.Compare("Password", ErrorMessage = "Passwords do not match.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    public string PreferredLanguage { get; set; } = "en";
    public string? HomeAddress { get; set; }
    public Guid? ClinicId { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
}
