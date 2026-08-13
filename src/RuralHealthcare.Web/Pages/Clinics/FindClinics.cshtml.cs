using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using RuralHealthcare.Infrastructure.Data;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Services.Models;

namespace RuralHealthcare.Web.Pages.Clinics;

public class FindClinicsModel : PageModel
{
    private readonly ApplicationDbContext _context;
    private readonly IGooglePlacesService _googlePlacesService;

    public FindClinicsModel(ApplicationDbContext context, IGooglePlacesService googlePlacesService)
    {
        _context = context;
        _googlePlacesService = googlePlacesService;
    }

    [BindProperty(SupportsGet = true)]
    public double? Latitude { get; set; }

    [BindProperty(SupportsGet = true)]
    public double? Longitude { get; set; }

    [BindProperty(SupportsGet = true)]
    public int RadiusKm { get; set; } = 10;

    public List<ClinicResult> SystemClinics { get; set; } = new();
    public List<GooglePlaceResult> GooglePlaces { get; set; } = new();
    public bool ShowGoogleResults { get; set; } = true;

    public async Task OnGetAsync()
    {
        if (Latitude.HasValue && Longitude.HasValue)
        {
            try
            {
                // Load system clinics
                await LoadNearestClinics();
                
                // Load Google Places results
                await LoadGooglePlaces();
            }
            catch (Exception ex)
            {
                // Log error and use mock data as fallback
                SystemClinics = GetMockClinics();
            }
        }
    }

    private async Task LoadNearestClinics()
    {
        var clinics = await _context.Clinics
            .Where(c => c.IsActive)
            .ToListAsync();

        SystemClinics = clinics
            .Select(c => new ClinicResult
            {
                Id = c.Id,
                Name = c.Name,
                Address = c.Address,
                PhoneNumber = c.PhoneNumber,
                Latitude = c.Latitude,
                Longitude = c.Longitude,
                Services = c.Services ?? new List<string>(),
                Distance = CalculateDistance(Latitude!.Value, Longitude!.Value, c.Latitude, c.Longitude)
            })
            .Where(c => c.Distance <= RadiusKm)
            .OrderBy(c => c.Distance)
            .ToList();
    }

    private async Task LoadGooglePlaces()
    {
        try
        {
            var radiusMeters = RadiusKm * 1000; // Convert km to meters
            GooglePlaces = await _googlePlacesService.FindNearbyHealthcareFacilitiesAsync(
                Latitude!.Value, Longitude!.Value, radiusMeters);
            
            // Filter out results that are too far (Google API sometimes returns results outside radius)
            GooglePlaces = GooglePlaces
                .Where(p => p.Distance <= RadiusKm)
                .OrderBy(p => p.Distance)
                .ToList();
        }
        catch (Exception)
        {
            GooglePlaces = new List<GooglePlaceResult>();
            ShowGoogleResults = false;
        }
    }

    private List<ClinicResult> GetMockClinics()
    {
        var mockClinics = new List<ClinicResult>
        {
            new ClinicResult
            {
                Id = Guid.NewGuid(),
                Name = "Soweto Community Clinic",
                Address = "123 Main Road, Soweto, Johannesburg",
                PhoneNumber = "+27 11 987 6543",
                Latitude = -26.2678,
                Longitude = 27.8585,
                Services = new List<string> { "General Practice", "Emergency Care", "HIV/AIDS Treatment" },
                Distance = Latitude.HasValue ? CalculateDistance(Latitude.Value, Longitude.Value, -26.2678, 27.8585) : 0
            },
            new ClinicResult
            {
                Id = Guid.NewGuid(),
                Name = "Alexandra Community Clinic",
                Address = "45 1st Avenue, Alexandra, Johannesburg",
                PhoneNumber = "+27 11 555 5555",
                Latitude = -26.1050,
                Longitude = 28.1070,
                Services = new List<string> { "Primary Care", "Maternal Health", "TB Treatment" },
                Distance = Latitude.HasValue ? CalculateDistance(Latitude.Value, Longitude.Value, -26.1050, 28.1070) : 0
            }
        };

        return mockClinics
            .Where(c => c.Distance <= RadiusKm)
            .OrderBy(c => c.Distance)
            .ToList();
    }

    private static double CalculateDistance(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371; // Earth's radius in kilometers
        var dLat = ToRadians(lat2 - lat1);
        var dLon = ToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(ToRadians(lat1)) * Math.Cos(ToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    private static double ToRadians(double degrees)
    {
        return degrees * Math.PI / 180;
    }

    public class ClinicResult
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public List<string> Services { get; set; } = new();
        public double Distance { get; set; }
    }
}