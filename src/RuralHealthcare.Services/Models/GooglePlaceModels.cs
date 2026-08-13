namespace RuralHealthcare.Services.Models;

public class GooglePlaceResult
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double Distance { get; set; }
    public string? PhoneNumber { get; set; }
    public List<string> Types { get; set; } = new();
    public double? Rating { get; set; }
    public int? UserRatingsTotal { get; set; }
    public string? PriceLevel { get; set; }
    public bool IsOpenNow { get; set; }
    public string? Website { get; set; }
    public List<string> OpeningHours { get; set; } = new();
}

public class GooglePlaceDetails
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string FormattedAddress { get; set; } = string.Empty;
    public string? FormattedPhoneNumber { get; set; }
    public string? InternationalPhoneNumber { get; set; }
    public string? Website { get; set; }
    public double? Rating { get; set; }
    public int? UserRatingsTotal { get; set; }
    public List<string> Types { get; set; } = new();
    public List<string> OpeningHours { get; set; } = new();
    public bool IsOpenNow { get; set; }
    public GooglePlaceGeometry? Geometry { get; set; }
}

public class GooglePlaceGeometry
{
    public GooglePlaceLocation? Location { get; set; }
}

public class GooglePlaceLocation
{
    public double Lat { get; set; }
    public double Lng { get; set; }
}

// Google Places API Response Models
public class GooglePlacesResponse
{
    public List<GooglePlace> Results { get; set; } = new();
    public string Status { get; set; } = string.Empty;
    public string? NextPageToken { get; set; }
}

public class GooglePlace
{
    public string Place_Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Vicinity { get; set; } = string.Empty;
    public List<string> Types { get; set; } = new();
    public GooglePlaceGeometry? Geometry { get; set; }
    public double? Rating { get; set; }
    public int? User_Ratings_Total { get; set; }
    public int? Price_Level { get; set; }
    public GooglePlaceOpeningHours? Opening_Hours { get; set; }
}

public class GooglePlaceOpeningHours
{
    public bool Open_Now { get; set; }
    public List<string>? Weekday_Text { get; set; }
}

public class GooglePlaceDetailsResponse
{
    public GooglePlaceDetailsResult? Result { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class GooglePlaceDetailsResult
{
    public string Place_Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Formatted_Address { get; set; } = string.Empty;
    public string? Formatted_Phone_Number { get; set; }
    public string? International_Phone_Number { get; set; }
    public string? Website { get; set; }
    public double? Rating { get; set; }
    public int? User_Ratings_Total { get; set; }
    public List<string> Types { get; set; } = new();
    public GooglePlaceOpeningHours? Opening_Hours { get; set; }
    public GooglePlaceGeometry? Geometry { get; set; }
}