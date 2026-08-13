using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;

namespace RuralHealthcare.Web.Pages.Patient;

public class PatientProfileModel : PageModel
{
    private readonly ApplicationDbContext _context;

    public PatientProfileModel(ApplicationDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public ProfileInput Input { get; set; } = new();

    public List<SelectListItem> Clinics { get; set; } = new();
    public string? SuccessMessage { get; set; }
    public string? ErrorMessage { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await LoadAsync()) return RedirectToPage("/Patient/Login");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        var patientIdStr = HttpContext.Session.GetString("PatientId");

        if (string.IsNullOrEmpty(role) || role != "patient")
            return RedirectToPage("/Patient/Login");

        await LoadClinicsAsync();

        if (!ModelState.IsValid) return Page();

        if (string.IsNullOrEmpty(patientIdStr) || !Guid.TryParse(patientIdStr, out var patientId))
        {
            ErrorMessage = "Patient profile not found.";
            return Page();
        }

        var patient = await _context.Patients.FindAsync(patientId);
        if (patient == null)
        {
            ErrorMessage = "Patient profile not found.";
            return Page();
        }

        patient.PhoneNumber = Input.PhoneNumber.Trim();
        patient.AlternativePhoneNumber = Input.AlternativePhoneNumber?.Trim();
        patient.HomeAddress = Input.HomeAddress?.Trim();
        patient.PreferredLanguage = Input.PreferredLanguage;
        patient.EmergencyContactName = Input.EmergencyContactName?.Trim();
        patient.EmergencyContactPhone = Input.EmergencyContactPhone?.Trim();
        patient.ClinicId = Input.ClinicId;
        patient.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        SuccessMessage = "Profile updated successfully.";

        // Reload
        await LoadAsync();
        return Page();
    }

    private async Task<bool> LoadAsync()
    {
        var role = HttpContext.Session.GetString("UserRole");
        var patientIdStr = HttpContext.Session.GetString("PatientId");

        if (string.IsNullOrEmpty(role) || role != "patient") return false;

        await LoadClinicsAsync();

        if (!string.IsNullOrEmpty(patientIdStr) && Guid.TryParse(patientIdStr, out var pid))
        {
            var patient = await _context.Patients.Include(p => p.Clinic).FirstOrDefaultAsync(p => p.Id == pid);
            if (patient != null)
            {
                Input = new ProfileInput
                {
                    PhoneNumber = patient.PhoneNumber,
                    AlternativePhoneNumber = patient.AlternativePhoneNumber,
                    HomeAddress = patient.HomeAddress,
                    PreferredLanguage = patient.PreferredLanguage,
                    EmergencyContactName = patient.EmergencyContactName,
                    EmergencyContactPhone = patient.EmergencyContactPhone,
                    ClinicId = patient.ClinicId,
                    // Read-only display fields
                    FirstName = patient.FirstName,
                    LastName = patient.LastName,
                    IdNumber = patient.IdNumber,
                    DateOfBirth = patient.DateOfBirth,
                    BloodType = patient.BloodType,
                    ChronicConditions = string.Join(", ", patient.ChronicConditions),
                    Allergies = string.Join(", ", patient.Allergies),
                };
            }
        }
        return true;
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

public class ProfileInput
{
    // Read-only display
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string IdNumber { get; set; } = string.Empty;
    public DateTime DateOfBirth { get; set; }
    public string? BloodType { get; set; }
    public string ChronicConditions { get; set; } = string.Empty;
    public string Allergies { get; set; } = string.Empty;

    // Editable
    [System.ComponentModel.DataAnnotations.Required]
    public string PhoneNumber { get; set; } = string.Empty;
    public string? AlternativePhoneNumber { get; set; }
    public string? HomeAddress { get; set; }
    public string PreferredLanguage { get; set; } = "en";
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    public Guid? ClinicId { get; set; }
}
