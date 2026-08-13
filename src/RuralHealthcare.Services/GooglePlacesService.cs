using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RuralHealthcare.Services.Interfaces;
using RuralHealthcare.Services.Models;

namespace RuralHealthcare.Services;

public class GooglePlacesService : IGooglePlacesService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GooglePlacesService> _logger;
    private readonly string? _apiKey;

    public GooglePlacesService(HttpClient httpClient, IConfiguration configuration, ILogger<GooglePlacesService> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
        _apiKey = _configuration["GoogleMaps:ApiKey"];
    }

    public async Task<List<GooglePlaceResult>> FindNearbyHealthcareFacilitiesAsync(double latitude, double longitude, int radiusMeters = 10000)
    {
        if (string.IsNullOrEmpty(_apiKey))
        {
            _logger.LogWarning("Google Maps API key not configured. Returning empty results.");
            return new List<GooglePlaceResult>();
        }

        try
        {
            var results = new List<GooglePlaceResult>();
            
            // Search for different types of healthcare facilities
            var healthcareTypes = new[] { "hospital", "doctor", "pharmacy", "physiotherapist", "dentist" };
            
            foreach (var type in healthcareTypes)
            {
                var typeResults = await SearchByTypeAsync(latitude, longitude, radiusMeters, type);
                results.AddRange(typeResults);
            }

            // Remove duplicates based on place_id and sort by distance
            var uniqueResults = results
                .GroupBy(r => r.PlaceId)
                .Select(g => g.First())
                .OrderBy(r => r.Distance)
                .Take(20) // Limit to top 20 results
                .ToList();

            return uniqueResults;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for nearby healthcare facilities");
            return new List<GooglePlaceResult>();
        }
    }

    private async Task<List<GooglePlaceResult>> SearchByTypeAsync(double latitude, double longitude, int radiusMeters, string type)
    {
        var url = $"https://maps.googleapis.com/maps/api/place/nearbysearch/json?" +
                  $"location={latitude},{longitude}&" +
                  $"radius={radiusMeters}&" +
                  $"type={type}&" +
                  $"key={_apiKey}";

        try
        {
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync();
            var placesResponse = JsonSerializer.Deserialize<GooglePlacesResponse>(jsonContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            if (placesResponse?.Results == null)
                return new List<GooglePlaceResult>();

            var results = new List<GooglePlaceResult>();
            
            foreach (var place in placesResponse.Results)
            {
                if (place.Geometry?.Location == null) continue;

                var distance = CalculateDistance(latitude, longitude, place.Geometry.Location.Lat, place.Geometry.Location.Lng);
                
                results.Add(new GooglePlaceResult
                {
                    PlaceId = place.Place_Id,
                    Name = place.Name,
                    Address = place.Vicinity,
                    Latitude = place.Geometry.Location.Lat,
                    Longitude = place.Geometry.Location.Lng,
                    Distance = distance,
                    Types = place.Types,
                    Rating = place.Rating,
                    UserRatingsTotal = place.User_Ratings_Total,
                    PriceLevel = place.Price_Level?.ToString(),
                    IsOpenNow = place.Opening_Hours?.Open_Now ?? false
                });
            }

            return results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching for {Type} facilities", type);
            return new List<GooglePlaceResult>();
        }
    }

    public async Task<GooglePlaceDetails?> GetPlaceDetailsAsync(string placeId)
    {
        if (string.IsNullOrEmpty(_apiKey) || string.IsNullOrEmpty(placeId))
            return null;

        try
        {
            var url = $"https://maps.googleapis.com/maps/api/place/details/json?" +
                      $"place_id={placeId}&" +
                      $"fields=place_id,name,formatted_address,formatted_phone_number,international_phone_number,website,rating,user_ratings_total,types,opening_hours,geometry&" +
                      $"key={_apiKey}";

            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();

            var jsonContent = await response.Content.ReadAsStringAsync();
            var detailsResponse = JsonSerializer.Deserialize<GooglePlaceDetailsResponse>(jsonContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            if (detailsResponse?.Result == null)
                return null;

            var result = detailsResponse.Result;
            
            return new GooglePlaceDetails
            {
                PlaceId = result.Place_Id,
                Name = result.Name,
                FormattedAddress = result.Formatted_Address,
                FormattedPhoneNumber = result.Formatted_Phone_Number,
                InternationalPhoneNumber = result.International_Phone_Number,
                Website = result.Website,
                Rating = result.Rating,
                UserRatingsTotal = result.User_Ratings_Total,
                Types = result.Types,
                OpeningHours = result.Opening_Hours?.Weekday_Text ?? new List<string>(),
                IsOpenNow = result.Opening_Hours?.Open_Now ?? false,
                Geometry = result.Geometry
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting place details for {PlaceId}", placeId);
            return null;
        }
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
}