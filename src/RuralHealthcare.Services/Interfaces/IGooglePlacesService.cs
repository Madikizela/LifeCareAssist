using RuralHealthcare.Services.Models;

namespace RuralHealthcare.Services.Interfaces;

public interface IGooglePlacesService
{
    Task<List<GooglePlaceResult>> FindNearbyHealthcareFacilitiesAsync(double latitude, double longitude, int radiusMeters = 10000);
    Task<GooglePlaceDetails?> GetPlaceDetailsAsync(string placeId);
}