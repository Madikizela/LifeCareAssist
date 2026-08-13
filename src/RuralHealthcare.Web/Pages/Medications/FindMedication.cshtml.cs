using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Core.Entities;

namespace RuralHealthcare.Web.Pages.Medications;

public class FindMedicationModel : PageModel
{
    private readonly ISearchService _searchService;

    public FindMedicationModel(ISearchService searchService)
    {
        _searchService = searchService;
    }

    [BindProperty]
    public new SearchRequest Request { get; set; } = new();

    public List<Clinic> Results { get; set; } = new();
    public string? Message { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (string.IsNullOrEmpty(Request.MedicationName))
        {
            Message = "Please enter a medication name to search.";
            return Page();
        }

        try
        {
            Results = await _searchService.FindClinicsWithMedicationAsync(
                Request.MedicationName, 
                Request.Latitude, 
                Request.Longitude);

            if (!Results.Any())
            {
                Message = $"No clinics found with '{Request.MedicationName}' in stock.";
            }
        }
        catch (Exception ex)
        {
            Message = $"Error searching for medication: {ex.Message}";
        }

        return Page();
    }
}

public class SearchRequest
{
    public string MedicationName { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
}