using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RuralHealthcare.Services.Interfaces;

namespace RuralHealthcare.Web.Pages.Admin;

public class ReportsModel : PageModel
{
    private readonly IReportService _reportService;

    public ReportsModel(IReportService reportService)
    {
        _reportService = reportService;
    }

    [BindProperty]
    public new ReportRequest Request { get; set; } = new();

    public string? Message { get; set; }

    public void OnGet()
    {
        Request.StartDate = DateTime.Today.AddMonths(-1);
        Request.EndDate = DateTime.Today;
    }

    public async Task<IActionResult> OnPostGenerateAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var userRole = HttpContext.Session.GetString("UserRole");
            var userIdString = HttpContext.Session.GetString("UserId");
            
            Guid? clinicId = null;
            if (userRole == "clinic_admin" && Guid.TryParse(userIdString, out var userId))
            {
                // For clinic admins, filter by their clinic
                // This would need to be implemented based on user-clinic relationship
            }

            byte[] fileData;
            string fileName;
            string contentType;

            switch (Request.ReportType.ToLower())
            {
                case "patients":
                    var patientData = await _reportService.GeneratePatientReportAsync(Request.StartDate, Request.EndDate, clinicId);
                    fileData = await _reportService.ExportToCsvAsync(patientData, "Patient Report");
                    fileName = $"patients_{DateTime.Now:yyyyMMdd}.csv";
                    break;

                case "emergencies":
                    var emergencyData = await _reportService.GenerateEmergencyReportAsync(Request.StartDate, Request.EndDate, clinicId);
                    fileData = await _reportService.ExportToCsvAsync(emergencyData, "Emergency Report");
                    fileName = $"emergencies_{DateTime.Now:yyyyMMdd}.csv";
                    break;

                case "appointments":
                    var appointmentData = await _reportService.GenerateAppointmentReportAsync(Request.StartDate, Request.EndDate, clinicId);
                    fileData = await _reportService.ExportToCsvAsync(appointmentData, "Appointment Report");
                    fileName = $"appointments_{DateTime.Now:yyyyMMdd}.csv";
                    break;

                case "medication_adherence":
                    var adherenceData = await _reportService.GenerateMedicationAdherenceReportAsync(Request.StartDate, Request.EndDate, clinicId);
                    fileData = await _reportService.ExportToCsvAsync(adherenceData, "Medication Adherence Report");
                    fileName = $"medication_adherence_{DateTime.Now:yyyyMMdd}.csv";
                    break;

                default:
                    Message = "Invalid report type selected.";
                    return Page();
            }

            contentType = "text/csv";
            return File(fileData, contentType, fileName);
        }
        catch (Exception ex)
        {
            Message = $"Error generating report: {ex.Message}";
            return Page();
        }
    }
}

public class ReportRequest
{
    public string ReportType { get; set; } = "patients";
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public string Format { get; set; } = "csv";
}