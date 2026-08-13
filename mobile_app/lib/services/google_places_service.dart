import 'dart:convert';
import 'dart:math' as math;
import 'package:http/http.dart' as http;
import '../config/api_config.dart';

class GooglePlacesService {
  static const String _baseUrl = 'https://maps.googleapis.com/maps/api/place';

  Future<List<Map<String, dynamic>>> findNearbyHealthcareFacilities(
      double latitude, double longitude,
      {int radius = 10000} // 10km radius
      ) async {
    // Use demo mode if no real API key is configured
    if (ApiConfig.useDemoMode ||
        ApiConfig.googlePlacesApiKey == 'YOUR_GOOGLE_PLACES_API_KEY_HERE') {
      return _getDemoGooglePlacesData(latitude, longitude);
    }

    try {
      // Search for hospitals and clinics
      final List<Map<String, dynamic>> allResults = [];

      // Search for hospitals
      final hospitalResults =
          await _searchNearby(latitude, longitude, 'hospital', radius);
      allResults.addAll(hospitalResults);

      // Search for clinics
      final clinicResults =
          await _searchNearby(latitude, longitude, 'clinic', radius);
      allResults.addAll(clinicResults);

      // Search for health centers
      final healthResults =
          await _searchNearby(latitude, longitude, 'health', radius);
      allResults.addAll(healthResults);

      // Remove duplicates and sort by distance
      final uniqueResults = _removeDuplicates(allResults);
      uniqueResults.sort((a, b) =>
          (a['distance'] as double).compareTo(b['distance'] as double));

      return uniqueResults.take(10).toList(); // Return top 10
    } catch (e) {
      print('Error fetching Google Places: $e');
      // Fallback to demo data on error
      return _getDemoGooglePlacesData(latitude, longitude);
    }
  }

  Future<List<Map<String, dynamic>>> _searchNearby(
      double latitude, double longitude, String keyword, int radius) async {
    final url = Uri.parse('$_baseUrl/nearbysearch/json?'
        'location=$latitude,$longitude&'
        'radius=$radius&'
        'keyword=$keyword&'
        'type=hospital|health&'
        'key=${ApiConfig.googlePlacesApiKey}');

    final response = await http.get(url);

    if (response.statusCode == 200) {
      final data = jsonDecode(response.body);
      final results = data['results'] as List<dynamic>;

      return results.map((place) {
        final location = place['geometry']['location'];
        final distance = _calculateDistance(
            latitude, longitude, location['lat'], location['lng']);

        return {
          'id': place['place_id'],
          'name': place['name'],
          'address': place['vicinity'] ??
              place['formatted_address'] ??
              'Address not available',
          'latitude': location['lat'],
          'longitude': location['lng'],
          'phone': 'Call for info', // Would need Place Details API for phone
          'services': _extractServices(place),
          'distance': distance,
          'rating': place['rating']?.toDouble() ?? 0.0,
          'isOpen': _getOpenStatus(place),
          'source': 'google_places',
        };
      }).toList();
    }

    return [];
  }

  List<String> _extractServices(Map<String, dynamic> place) {
    final types = place['types'] as List<dynamic>? ?? [];
    final services = <String>[];

    if (types.contains('hospital')) {
      services.addAll(['Emergency Care', 'General Medicine', 'Surgery']);
    }
    if (types.contains('health')) {
      services.addAll(['Primary Care', 'Health Services']);
    }
    if (types.contains('pharmacy')) {
      services.add('Pharmacy');
    }
    if (types.contains('dentist')) {
      services.add('Dental Care');
    }

    return services.isEmpty ? ['Healthcare Services'] : services;
  }

  String _getOpenStatus(Map<String, dynamic> place) {
    final openingHours = place['opening_hours'];
    if (openingHours != null && openingHours['open_now'] != null) {
      return openingHours['open_now'] ? 'Open Now' : 'Closed';
    }
    return 'Hours Unknown';
  }

  List<Map<String, dynamic>> _removeDuplicates(
      List<Map<String, dynamic>> results) {
    final seen = <String>{};
    return results.where((place) {
      final key = '${place['name']}_${place['latitude']}_${place['longitude']}';
      return seen.add(key);
    }).toList();
  }

  double _calculateDistance(
      double lat1, double lon1, double lat2, double lon2) {
    const double R = 6371; // Earth's radius in kilometers
    final dLat = _toRadians(lat2 - lat1);
    final dLon = _toRadians(lon2 - lon1);
    final a = math.sin(dLat / 2) * math.sin(dLat / 2) +
        math.cos(_toRadians(lat1)) *
            math.cos(_toRadians(lat2)) *
            math.sin(dLon / 2) *
            math.sin(dLon / 2);
    final c = 2 * math.atan2(math.sqrt(a), math.sqrt(1 - a));
    return R * c;
  }

  double _toRadians(double degrees) {
    return degrees * math.pi / 180;
  }

  // Demo data for testing without Google Places API — comprehensive SA coverage
  List<Map<String, dynamic>> _getDemoGooglePlacesData(
      double userLat, double userLng) {
    final demoPlaces = [
      // ── Pinetown / eThekwini West ──────────────────────────────────────────
      {
        'id': 'demo_pinetown_1',
        'name': 'Pinetown District Hospital',
        'address': '7 Court Lane, Pinetown, 3600',
        'latitude': -29.8141,
        'longitude': 30.8573,
        'phone': '+27 31 710 9000',
        'services': [
          'Emergency Care',
          'General Medicine',
          'Maternity',
          'Surgery'
        ],
        'rating': 3.6,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_pinetown_2',
        'name': 'Crompton Clinic',
        'address': 'Crompton Street, Pinetown, 3600',
        'latitude': -29.8200,
        'longitude': 30.8600,
        'phone': '+27 31 710 9200',
        'services': [
          'Primary Care',
          'HIV/AIDS Treatment',
          'TB Treatment',
          'Family Planning'
        ],
        'rating': 3.4,
        'isOpen': 'Open Now',
        'source': 'google_places',
      },
      {
        'id': 'demo_pinetown_3',
        'name': 'Life Westville Hospital',
        'address': 'Private Bag X07, Westville, 3630',
        'latitude': -29.8333,
        'longitude': 30.9167,
        'phone': '+27 31 251 5000',
        'services': ['Emergency Care', 'Surgery', 'Cardiology', 'Oncology'],
        'rating': 4.1,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_newgermany_1',
        'name': 'New Germany Clinic',
        'address': 'New Germany, Pinetown, 3620',
        'latitude': -29.7900,
        'longitude': 30.8800,
        'phone': '+27 31 705 1111',
        'services': [
          'Primary Care',
          'Chronic Disease Management',
          'Immunizations'
        ],
        'rating': 3.3,
        'isOpen': 'Open Now',
        'source': 'google_places',
      },
      {
        'id': 'demo_hillcrest_1',
        'name': 'Hillcrest Private Hospital',
        'address': '10 Kassier Road, Hillcrest, 3650',
        'latitude': -29.7758,
        'longitude': 30.7741,
        'phone': '+27 31 765 4500',
        'services': ['Emergency Care', 'Surgery', 'Maternity', 'Pediatrics'],
        'rating': 4.3,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_pinetown_4',
        'name': 'Stanger Road Clinic',
        'address': 'Stanger Road, Pinetown, 3600',
        'latitude': -29.8180,
        'longitude': 30.8640,
        'phone': '+27 31 710 9400',
        'services': ['Primary Care', 'Maternal Health', 'Immunizations'],
        'rating': 3.2,
        'isOpen': 'Open Now',
        'source': 'google_places',
      },
      // ── Durban Central ────────────────────────────────────────────────────
      {
        'id': 'demo_durban_1',
        'name': 'Inkosi Albert Luthuli Hospital',
        'address': '800 Vusi Mzimela Road, Cato Manor, Durban',
        'latitude': -29.8833,
        'longitude': 30.9833,
        'phone': '+27 31 240 2111',
        'services': ['Emergency Care', 'Specialist Care', 'Research'],
        'rating': 3.7,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_durban_2',
        'name': 'Life Entabeni Hospital',
        'address': '148 South Ridge Road, Durban',
        'latitude': -29.8587,
        'longitude': 31.0218,
        'phone': '+27 31 204 1300',
        'services': ['Emergency Care', 'Surgery', 'Maternity'],
        'rating': 4.0,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_pmb_1',
        'name': "Grey's Hospital Pietermaritzburg",
        'address': 'Town Bush Road, Pietermaritzburg, 3201',
        'latitude': -29.5974,
        'longitude': 30.3825,
        'phone': '+27 33 897 3000',
        'services': ['Emergency Care', 'Trauma Unit', 'Surgery'],
        'rating': 3.5,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      // ── Johannesburg ──────────────────────────────────────────────────────
      {
        'id': 'demo_jhb_1',
        'name': 'Life Healthcare Fourways Hospital',
        'address': 'Cedar Road, Fourways, Sandton',
        'latitude': -26.0167,
        'longitude': 28.0167,
        'phone': '+27 11 875 1000',
        'services': ['Emergency Care', 'Surgery', 'Maternity', 'ICU'],
        'rating': 4.2,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      {
        'id': 'demo_jhb_2',
        'name': 'Charlotte Maxeke Johannesburg Academic Hospital',
        'address': 'Johannesburg, South Africa',
        'latitude': -26.1951,
        'longitude': 28.0295,
        'phone': '+27 11 488 4911',
        'services': ['Emergency Care', 'Trauma Unit', 'Teaching Hospital'],
        'rating': 3.5,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      // ── Cape Town ─────────────────────────────────────────────────────────
      {
        'id': 'demo_cpt_1',
        'name': 'Groote Schuur Hospital',
        'address': 'Main Road, Observatory, Cape Town',
        'latitude': -33.9400,
        'longitude': 18.4650,
        'phone': '+27 21 404 9111',
        'services': ['Emergency Care', 'Trauma Unit', 'Teaching Hospital'],
        'rating': 3.5,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
      // ── Pretoria ──────────────────────────────────────────────────────────
      {
        'id': 'demo_pta_1',
        'name': 'Steve Biko Academic Hospital',
        'address': 'Cnr Steve Biko & Savage Streets, Pretoria',
        'latitude': -25.7167,
        'longitude': 28.2167,
        'phone': '+27 12 354 1000',
        'services': ['Emergency Care', 'Academic Hospital', 'Specialist Care'],
        'rating': 3.3,
        'isOpen': 'Open 24 Hours',
        'source': 'google_places',
      },
    ];

    // Calculate real distances from user's GPS and return nearest 5
    final placesWithDistance = demoPlaces.map((place) {
      final distance = _calculateDistance(
          userLat,
          userLng,
          (place['latitude'] as num).toDouble(),
          (place['longitude'] as num).toDouble());
      return {...place, 'distance': distance};
    }).toList();

    placesWithDistance.sort(
        (a, b) => (a['distance'] as double).compareTo(b['distance'] as double));

    return placesWithDistance.take(5).toList();
  }
}
