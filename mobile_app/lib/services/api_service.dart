import 'dart:async';
import 'dart:convert';
import 'dart:math' as math;
import 'package:http/http.dart' as http;
import '../config/api_config.dart';
import 'storage_service.dart';
import 'connectivity_service.dart';
import 'google_places_service.dart';
import 'token_service.dart';

class ApiService {
  /// Base URL is read from --dart-define=API_BASE_URL at build time.
  /// Falls back to emulator localhost in debug, production URL in release.
  static String get baseUrl => ApiConfig.apiBaseUrl;

  final StorageService _storageService = StorageService();
  final ConnectivityService _connectivityService = ConnectivityService();
  final GooglePlacesService _googlePlacesService = GooglePlacesService();
  final TokenService _tokenService = TokenService();

  // Prevent concurrent refresh races
  bool _isRefreshing = false;

  // ── Auth helpers ──────────────────────────────────────────────────────────

  /// Returns authenticated headers, proactively refreshing the access token
  /// if it is expired or within 60 seconds of expiry.
  Future<Map<String, String>> _authHeaders({String? explicitToken}) async {
    final headers = <String, String>{'Content-Type': 'application/json'};

    if (explicitToken != null) {
      headers['Authorization'] = 'Bearer $explicitToken';
      return headers;
    }

    // Proactive refresh
    if (await _tokenService.isAccessTokenExpiredOrMissing()) {
      await _tryRefreshTokens();
    }

    final token = await _tokenService.getAccessToken();
    if (token != null && token.isNotEmpty) {
      headers['Authorization'] = 'Bearer $token';
    }

    return headers;
  }

  /// Silently attempts a token refresh. On failure clears stored tokens so
  /// the app routes the user back to the login screen.
  Future<bool> _tryRefreshTokens() async {
    if (_isRefreshing) {
      // Wait briefly and let the in-flight refresh complete
      await Future.delayed(const Duration(milliseconds: 300));
      return !(await _tokenService.isAccessTokenExpiredOrMissing());
    }

    _isRefreshing = true;
    try {
      final accessToken = await _tokenService.getAccessToken();
      final refreshToken = await _tokenService.getRefreshToken();

      if (refreshToken == null || refreshToken.isEmpty) {
        await _tokenService.clearTokens();
        return false;
      }

      final response = await http
          .post(
            Uri.parse('$baseUrl/auth/refresh'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode({
              'accessToken': accessToken ?? '',
              'refreshToken': refreshToken,
            }),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode == 200) {
        final data = jsonDecode(response.body) as Map<String, dynamic>;
        await _tokenService.saveTokens(
          accessToken: data['accessToken'] as String,
          refreshToken: data['refreshToken'] as String,
        );
        return true;
      } else {
        // Refresh token rejected — force logout
        await _tokenService.clearTokens();
        return false;
      }
    } on Exception {
      return false;
    } finally {
      _isRefreshing = false;
    }
  }

  /// Sends an authenticated request and retries once after a 401 by
  /// attempting a token refresh — handles race conditions where the server
  /// rejects a token that was technically still valid on the client.
  Future<http.Response> _authedRequest(
    Future<http.Response> Function(Map<String, String> headers) request, {
    String? explicitToken,
  }) async {
    var headers = await _authHeaders(explicitToken: explicitToken);
    var response = await request(headers);

    if (response.statusCode == 401 && explicitToken == null) {
      final refreshed = await _tryRefreshTokens();
      if (refreshed) {
        headers = await _authHeaders();
        response = await request(headers);
      }
    }

    return response;
  }

  Future<Map<String, dynamic>> login(String email, String password) async {
    try {
      final response = await http
          .post(
            Uri.parse('$baseUrl/auth/login'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode({'email': email, 'password': password}),
          )
          .timeout(const Duration(seconds: 10));

      if (response.statusCode == 200) {
        final data = jsonDecode(response.body) as Map<String, dynamic>;
        // Persist tokens so all subsequent requests are authenticated
        await _tokenService.saveTokens(
          accessToken: data['accessToken'] as String,
          refreshToken: data['refreshToken'] as String,
        );
        return data;
      } else if (response.statusCode == 429) {
        throw Exception('Account locked. Please try again in 15 minutes.');
      } else {
        final body = jsonDecode(response.body) as Map<String, dynamic>?;
        throw Exception(body?['message'] ?? 'Login failed');
      }
    } on TimeoutException {
      throw Exception(
          'Server not reachable. Please check your network and try again.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Login failed: $e');
    }
  }

  Future<List<dynamic>> getPatients({String? search, String? token}) async {
    try {
      if (await _connectivityService.hasInternetConnection()) {
        final uri = Uri.parse('$baseUrl/patients').replace(
          queryParameters: search != null ? {'search': search} : null,
        );

        final response = await _authedRequest(
          (headers) => http.get(uri, headers: headers),
          explicitToken: token,
        );

        if (response.statusCode == 200) {
          final patients = jsonDecode(response.body) as List<dynamic>;
          await _storageService.cachePatients(patients);
          return patients;
        } else {
          throw Exception('Failed to load patients');
        }
      } else {
        final cachedPatients = await _storageService.getCachedPatients();
        if (cachedPatients != null) return cachedPatients;
        throw Exception('No internet connection and no cached data available');
      }
    } catch (e) {
      final cachedPatients = await _storageService.getCachedPatients();
      if (cachedPatients != null) return cachedPatients;
      rethrow;
    }
  }

  Future<Map<String, dynamic>> getPatient(String id, {String? token}) async {
    final response = await http.get(
      Uri.parse('$baseUrl/patients/$id'),
      headers: _getHeaders(token),
    );

    if (response.statusCode == 200) {
      return jsonDecode(response.body);
    } else {
      throw Exception('Failed to load patient');
    }
  }

  Future<Map<String, dynamic>> createPatient(Map<String, dynamic> patientData,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      final response = await http.post(
        Uri.parse('$baseUrl/patients'),
        headers: _getHeaders(token),
        body: jsonEncode(patientData),
      );

      if (response.statusCode == 201) {
        return jsonDecode(response.body);
      } else {
        throw Exception('Failed to create patient: ${response.body}');
      }
    } else {
      // Queue for later sync when online
      await _storageService.addToOfflineQueue('create_patient', patientData);
      // Return a mock response for offline mode
      return {
        'id': 'offline_${DateTime.now().millisecondsSinceEpoch}',
        ...patientData,
        'createdAt': DateTime.now().toIso8601String(),
        'isOffline': true,
      };
    }
  }

  Future<List<dynamic>> getAppointments({String? filter, String? token}) async {
    try {
      if (await _connectivityService.hasInternetConnection()) {
        final uri = Uri.parse('$baseUrl/appointments').replace(
          queryParameters: filter != null ? {'filter': filter} : null,
        );

        final response = await http.get(
          uri,
          headers: _getHeaders(token),
        );

        if (response.statusCode == 200) {
          final appointments = jsonDecode(response.body) as List<dynamic>;
          await _storageService.cacheAppointments(appointments);
          return appointments;
        } else {
          throw Exception('Failed to load appointments');
        }
      } else {
        final cachedAppointments =
            await _storageService.getCachedAppointments();
        if (cachedAppointments != null) {
          return cachedAppointments;
        } else {
          throw Exception(
              'No internet connection and no cached data available');
        }
      }
    } catch (e) {
      final cachedAppointments = await _storageService.getCachedAppointments();
      if (cachedAppointments != null) {
        return cachedAppointments;
      }
      rethrow;
    }
  }

  Future<Map<String, dynamic>> createAppointment(
      Map<String, dynamic> appointmentData,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      final response = await http.post(
        Uri.parse('$baseUrl/appointments'),
        headers: _getHeaders(token),
        body: jsonEncode(appointmentData),
      );

      if (response.statusCode == 201) {
        return jsonDecode(response.body);
      } else {
        throw Exception('Failed to create appointment: ${response.body}');
      }
    } else {
      await _storageService.addToOfflineQueue(
          'create_appointment', appointmentData);
      return {
        'id': 'offline_${DateTime.now().millisecondsSinceEpoch}',
        ...appointmentData,
        'status': 'scheduled',
        'createdAt': DateTime.now().toIso8601String(),
        'isOffline': true,
      };
    }
  }

  Future<void> updateAppointmentStatus(String id, String status,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      final response = await http.put(
        Uri.parse('$baseUrl/appointments/$id/status'),
        headers: _getHeaders(token),
        body: jsonEncode({'status': status}),
      );

      if (response.statusCode != 200) {
        throw Exception('Failed to update appointment status');
      }
    } else {
      await _storageService.addToOfflineQueue('update_appointment_status', {
        'id': id,
        'status': status,
      });
    }
  }

  Future<Map<String, dynamic>> createEmergency(
      Map<String, dynamic> emergencyData,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      try {
        final response = await http
            .post(
              Uri.parse('$baseUrl/emergency'),
              headers: _getHeaders(token),
              body: jsonEncode(emergencyData),
            )
            .timeout(const Duration(seconds: 10));

        if (response.statusCode == 201) {
          return jsonDecode(response.body);
        } else {
          throw Exception('Failed to create emergency call: ${response.body}');
        }
      } catch (e) {
        // Server unreachable — save offline and return success so user isn't stuck
        await _storageService.addToOfflineQueue(
            'create_emergency', emergencyData);
        return {
          'id': 'offline_${DateTime.now().millisecondsSinceEpoch}',
          ...emergencyData,
          'callTime': DateTime.now().toIso8601String(),
          'status': 'pending',
          'isOffline': true,
        };
      }
    } else {
      await _storageService.addToOfflineQueue(
          'create_emergency', emergencyData);
      return {
        'id': 'offline_${DateTime.now().millisecondsSinceEpoch}',
        ...emergencyData,
        'callTime': DateTime.now().toIso8601String(),
        'status': 'pending',
        'isOffline': true,
      };
    }
  }

  Future<List<dynamic>> getEmergencies({String? token}) async {
    try {
      if (await _connectivityService.hasInternetConnection()) {
        final response = await http.get(
          Uri.parse('$baseUrl/emergency'),
          headers: _getHeaders(token),
        );

        if (response.statusCode == 200) {
          final emergencies = jsonDecode(response.body) as List<dynamic>;
          await _storageService.cacheEmergencies(emergencies);
          return emergencies;
        } else {
          throw Exception('Failed to load emergencies');
        }
      } else {
        final cachedEmergencies = await _storageService.getCachedEmergencies();
        if (cachedEmergencies != null) {
          return cachedEmergencies;
        } else {
          throw Exception(
              'No internet connection and no cached data available');
        }
      }
    } catch (e) {
      final cachedEmergencies = await _storageService.getCachedEmergencies();
      if (cachedEmergencies != null) {
        return cachedEmergencies;
      }
      rethrow;
    }
  }

  // Medications API
  Future<List<dynamic>> getMedications({String? filter, String? token}) async {
    try {
      if (await _connectivityService.hasInternetConnection()) {
        final uri = Uri.parse('$baseUrl/medications').replace(
          queryParameters: filter != null ? {'filter': filter} : null,
        );

        final response = await http.get(
          uri,
          headers: _getHeaders(token),
        );

        if (response.statusCode == 200) {
          final medications = jsonDecode(response.body) as List<dynamic>;
          await _storageService.cacheMedications(medications);
          return medications;
        } else {
          throw Exception('Failed to load medications');
        }
      } else {
        final cachedMedications = await _storageService.getCachedMedications();
        if (cachedMedications != null) {
          return cachedMedications;
        } else {
          throw Exception(
              'No internet connection and no cached data available');
        }
      }
    } catch (e) {
      final cachedMedications = await _storageService.getCachedMedications();
      if (cachedMedications != null) {
        return cachedMedications;
      }
      rethrow;
    }
  }

  Future<Map<String, dynamic>> createMedication(
      Map<String, dynamic> medicationData,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      final response = await http.post(
        Uri.parse('$baseUrl/medications'),
        headers: _getHeaders(token),
        body: jsonEncode(medicationData),
      );

      if (response.statusCode == 201) {
        return jsonDecode(response.body);
      } else {
        throw Exception('Failed to create medication: ${response.body}');
      }
    } else {
      await _storageService.addToOfflineQueue(
          'create_medication', medicationData);
      return {
        'id': 'offline_${DateTime.now().millisecondsSinceEpoch}',
        ...medicationData,
        'createdAt': DateTime.now().toIso8601String(),
        'isOffline': true,
      };
    }
  }

  Future<void> updateMedicationStatus(String id, String status,
      {String? token}) async {
    if (await _connectivityService.hasInternetConnection()) {
      final response = await http.put(
        Uri.parse('$baseUrl/medications/$id/status'),
        headers: _getHeaders(token),
        body: jsonEncode({'status': status}),
      );

      if (response.statusCode != 200) {
        throw Exception('Failed to update medication status');
      }
    } else {
      await _storageService.addToOfflineQueue('update_medication_status', {
        'id': id,
        'status': status,
      });
    }
  }

  // Sync offline queue when connection is restored
  Future<void> syncOfflineQueue({String? token}) async {
    if (!await _connectivityService.hasInternetConnection()) {
      return; // Still offline
    }

    final queue = await _storageService.getOfflineQueue();
    final List<String> processedIds = [];

    for (final item in queue) {
      try {
        switch (item['action']) {
          case 'create_patient':
            await createPatient(item['data'], token: token);
            break;
          case 'create_appointment':
            await createAppointment(item['data'], token: token);
            break;
          case 'create_emergency':
            await createEmergency(item['data'], token: token);
            break;
          case 'create_medication':
            await createMedication(item['data'], token: token);
            break;
          case 'update_appointment_status':
            await updateAppointmentStatus(
              item['data']['id'],
              item['data']['status'],
              token: token,
            );
            break;
          case 'update_medication_status':
            await updateMedicationStatus(
              item['data']['id'],
              item['data']['status'],
              token: token,
            );
            break;
        }
        processedIds.add(item['id']);
      } catch (e) {
        // Log error but continue with other items
        print('Failed to sync item ${item['id']}: $e');
      }
    }

    // Remove successfully processed items
    for (final id in processedIds) {
      await _storageService.removeFromOfflineQueue(id);
    }
  }

  // Get nearest clinics combining system data and Google Places
  Future<Map<String, List<Map<String, dynamic>>>> getNearestClinics(
      double latitude, double longitude) async {
    final results = <String, List<Map<String, dynamic>>>{
      'system_clinics': [],
      'google_places': [],
    };

    try {
      if (await _connectivityService.hasInternetConnection()) {
        // Try to get system clinics from API
        try {
          final response = await http.get(
            Uri.parse('$baseUrl/clinics/nearest?lat=$latitude&lng=$longitude'),
            headers: {'Content-Type': 'application/json'},
          ).timeout(const Duration(seconds: 8));

          if (response.statusCode == 200) {
            final clinics = jsonDecode(response.body) as List<dynamic>;
            results['system_clinics'] = clinics.cast<Map<String, dynamic>>();
          } else {
            print('API Error: ${response.statusCode} - ${response.body}');
            // Fallback to local system clinics
            results['system_clinics'] =
                _getMockClinicsNearLocation(latitude, longitude);
          }
        } catch (e) {
          print('Error fetching system clinics: $e');
          // Fallback to local system clinics
          results['system_clinics'] =
              _getMockClinicsNearLocation(latitude, longitude);
        }

        // Get Google Places results
        try {
          print('Fetching Google Places for location: $latitude, $longitude');
          final googleResults = await _googlePlacesService
              .findNearbyHealthcareFacilities(latitude, longitude);
          print('Google Places API returned ${googleResults.length} results');
          results['google_places'] = googleResults;
        } catch (e) {
          print('Error fetching Google Places: $e');
          results['google_places'] = [];
        }
      } else {
        // Offline - return system clinics and demo Google Places
        results['system_clinics'] =
            _getMockClinicsNearLocation(latitude, longitude);

        // Even when offline, show demo Google Places data
        try {
          print(
              'Offline: Fetching demo Google Places for location: $latitude, $longitude');
          final googleResults = await _googlePlacesService
              .findNearbyHealthcareFacilities(latitude, longitude);
          print(
              'Offline: Google Places returned ${googleResults.length} demo results');
          results['google_places'] = googleResults;
        } catch (e) {
          print('Offline: Error fetching Google Places: $e');
          results['google_places'] = [];
        }
      }
    } catch (e) {
      print('Error in getNearestClinics: $e');
      // Fallback to local system clinics only
      results['system_clinics'] =
          _getMockClinicsNearLocation(latitude, longitude);
      results['google_places'] = [];
    }

    return results;
  }

  // Legacy method for backward compatibility - returns combined results
  Future<List<Map<String, dynamic>>> getNearestClinicsLegacy(
      double latitude, double longitude) async {
    final results = await getNearestClinics(latitude, longitude);
    final combined = <Map<String, dynamic>>[];

    // Add system clinics first (prioritized)
    combined.addAll(results['system_clinics'] ?? []);

    // Add Google Places results
    combined.addAll(results['google_places'] ?? []);

    // Sort by distance and return top 10
    combined.sort(
        (a, b) => (a['distance'] as double).compareTo(b['distance'] as double));
    return combined.take(10).toList();
  }

  // Get mock clinics but calculate real distances from user location
  List<Map<String, dynamic>> _getMockClinicsNearLocation(
      double userLat, double userLng) {
    final allClinics = _getMockClinics();

    // Calculate distances and sort by proximity
    final clinicsWithDistance = allClinics.map((clinic) {
      final clinicLat = clinic['latitude'] as double;
      final clinicLng = clinic['longitude'] as double;
      final distance =
          _calculateDistance(userLat, userLng, clinicLat, clinicLng);

      return {
        ...clinic,
        'distance': distance,
      };
    }).toList();

    // Sort by distance and return nearest 5
    clinicsWithDistance.sort(
        (a, b) => (a['distance'] as double).compareTo(b['distance'] as double));
    return clinicsWithDistance.take(5).toList();
  }

  // Calculate distance between two points using Haversine formula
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

  // Get platform stats for landing page
  Future<Map<String, int>> getPlatformStats() async {
    try {
      if (await _connectivityService.hasInternetConnection()) {
        final response = await http.get(
          Uri.parse('$baseUrl/stats'),
          headers: {'Content-Type': 'application/json'},
        );

        if (response.statusCode == 200) {
          final stats = jsonDecode(response.body) as Map<String, dynamic>;
          return {
            'totalPatients': stats['totalPatients'] ?? 0,
            'activeClinics': stats['activeClinics'] ?? 0,
          };
        } else {
          throw Exception('Failed to load stats');
        }
      } else {
        // Return mock data when offline
        return _getMockStats();
      }
    } catch (e) {
      // Return mock data on error
      return _getMockStats();
    }
  }

  Map<String, int> _getMockStats() {
    return {
      'totalPatients': 1247,
      'activeClinics': 25, // Updated to reflect real clinic count
    };
  }

  List<Map<String, dynamic>> _getMockClinics() {
    return [
      // Johannesburg Area Clinics
      {
        'id': '1',
        'name': 'Soweto Community Clinic',
        'address': '123 Main Road, Soweto, Johannesburg, 1804',
        'latitude': -26.2678,
        'longitude': 27.8585,
        'phone': '+27 11 987 6543',
        'services': [
          'General Practice',
          'Emergency Care',
          'HIV/AIDS Treatment',
          'Family Planning'
        ],
      },
      {
        'id': '2',
        'name': 'Alexandra Community Clinic',
        'address': '45 1st Avenue, Alexandra, Johannesburg',
        'latitude': -26.1050,
        'longitude': 28.1070,
        'phone': '+27 11 555 5555',
        'services': [
          'Primary Care',
          'Maternal Health',
          'TB Treatment',
          'Chronic Disease Management'
        ],
      },
      {
        'id': '3',
        'name': 'Diepsloot Community Health Centre',
        'address': 'Extension 1, Diepsloot, Johannesburg',
        'latitude': -25.9320,
        'longitude': 28.0187,
        'phone': '+27 11 444 4444',
        'services': [
          'Emergency Care',
          'Pediatric Care',
          'Mental Health',
          'Immunizations'
        ],
      },
      {
        'id': '4',
        'name': 'Orange Farm Clinic',
        'address': 'Extension 7, Orange Farm, Johannesburg',
        'latitude': -26.5167,
        'longitude': 27.8833,
        'phone': '+27 11 333 3333',
        'services': [
          'General Practice',
          'Diabetes Care',
          'Hypertension Management'
        ],
      },
      {
        'id': '5',
        'name': 'Tembisa Hospital',
        'address': 'Andrew Mapheto Drive, Tembisa, 1632',
        'latitude': -25.9957,
        'longitude': 28.2293,
        'phone': '+27 11 999 8888',
        'services': [
          'Emergency Care',
          'Surgery',
          'Specialist Care',
          '24/7 Services'
        ],
      },

      // Cape Town Area Clinics
      {
        'id': '6',
        'name': 'Khayelitsha District Hospital',
        'address': 'Khayelitsha, Cape Town, 7784',
        'latitude': -34.0341,
        'longitude': 18.6920,
        'phone': '+27 21 360 2111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Pediatrics',
          '24/7 Services'
        ],
      },
      {
        'id': '7',
        'name': 'Mitchells Plain Community Health Centre',
        'address': 'Mitchells Plain, Cape Town, 7785',
        'latitude': -34.0364,
        'longitude': 18.6147,
        'phone': '+27 21 370 1111',
        'services': [
          'Primary Care',
          'Chronic Disease Management',
          'Family Planning',
          'TB Treatment'
        ],
      },
      {
        'id': '8',
        'name': 'Gugulethu Community Health Centre',
        'address': 'Gugulethu, Cape Town, 7750',
        'latitude': -33.9767,
        'longitude': 18.5833,
        'phone': '+27 21 637 8111',
        'services': [
          'General Practice',
          'HIV/AIDS Treatment',
          'Mental Health',
          'Immunizations'
        ],
      },

      // Durban Area Clinics
      {
        'id': '9',
        'name': 'Umlazi Clinic',
        'address': 'Umlazi, Durban, 4031',
        'latitude': -29.9667,
        'longitude': 30.8833,
        'phone': '+27 31 907 8111',
        'services': [
          'Primary Care',
          'Maternal Health',
          'HIV/AIDS Treatment',
          'TB Treatment'
        ],
      },
      {
        'id': '10',
        'name': 'Inanda Community Health Centre',
        'address': 'Inanda, Durban, 4310',
        'latitude': -29.7000,
        'longitude': 30.8833,
        'phone': '+27 31 777 1111',
        'services': [
          'General Practice',
          'Emergency Care',
          'Chronic Disease Management',
          'Family Planning'
        ],
      },
      {
        'id': '11',
        'name': 'Chatsworth Community Health Centre',
        'address': 'Chatsworth, Durban, 4092',
        'latitude': -29.9167,
        'longitude': 30.8667,
        'phone': '+27 31 451 1111',
        'services': [
          'Primary Care',
          'Diabetes Care',
          'Hypertension Management',
          'Mental Health'
        ],
      },

      // Pretoria Area Clinics
      {
        'id': '12',
        'name': 'Mamelodi Hospital',
        'address': 'Mamelodi, Pretoria, 0122',
        'latitude': -25.7167,
        'longitude': 28.3667,
        'phone': '+27 12 841 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Pediatrics',
          '24/7 Services'
        ],
      },
      {
        'id': '13',
        'name': 'Atteridgeville Community Health Centre',
        'address': 'Atteridgeville, Pretoria, 0008',
        'latitude': -25.7833,
        'longitude': 27.9833,
        'phone': '+27 12 373 1111',
        'services': [
          'Primary Care',
          'HIV/AIDS Treatment',
          'TB Treatment',
          'Family Planning'
        ],
      },

      // Eastern Cape Clinics
      {
        'id': '14',
        'name': 'Mdantsane Community Health Centre',
        'address': 'Mdantsane, East London, 5219',
        'latitude': -32.9833,
        'longitude': 27.6167,
        'phone': '+27 43 708 1111',
        'services': [
          'General Practice',
          'Maternal Health',
          'Chronic Disease Management',
          'Immunizations'
        ],
      },
      {
        'id': '15',
        'name': 'New Brighton Community Health Centre',
        'address': 'New Brighton, Port Elizabeth, 6205',
        'latitude': -33.8667,
        'longitude': 25.6167,
        'phone': '+27 41 406 1111',
        'services': [
          'Primary Care',
          'Emergency Care',
          'Mental Health',
          'TB Treatment'
        ],
      },

      // Free State Clinics
      {
        'id': '16',
        'name': 'Botshabelo Hospital',
        'address': 'Botshabelo, Bloemfontein, 9781',
        'latitude': -29.2333,
        'longitude': 26.7167,
        'phone': '+27 51 534 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'HIV/AIDS Treatment',
          '24/7 Services'
        ],
      },

      // KwaZulu-Natal Pinetown / eThekwini West Clinics
      {
        'id': 'pt1',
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
      },
      {
        'id': 'pt2',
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
      },
      {
        'id': 'pt3',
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
      },
      {
        'id': 'pt4',
        'name': 'Stanger Road Clinic',
        'address': 'Stanger Road, Pinetown, 3600',
        'latitude': -29.8180,
        'longitude': 30.8640,
        'phone': '+27 31 710 9400',
        'services': ['Primary Care', 'Maternal Health', 'Immunizations'],
      },
      {
        'id': 'pt5',
        'name': 'Hillcrest Private Hospital',
        'address': '10 Kassier Road, Hillcrest, 3650',
        'latitude': -29.7758,
        'longitude': 30.7741,
        'phone': '+27 31 765 4500',
        'services': ['Emergency Care', 'Surgery', 'Maternity', 'Pediatrics'],
      },
      {
        'id': 'pt6',
        'name': 'Life Westville Hospital',
        'address': 'Private Bag X07, Westville, 3630',
        'latitude': -29.8333,
        'longitude': 30.9167,
        'phone': '+27 31 251 5000',
        'services': ['Emergency Care', 'Surgery', 'Cardiology', 'Oncology'],
      },
      // KwaZulu-Natal Rural Clinics
      {
        'id': '17',
        'name': 'Empangeni Hospital',
        'address': 'Empangeni, KwaZulu-Natal, 3880',
        'latitude': -28.7500,
        'longitude': 31.9000,
        'phone': '+27 35 907 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'TB Treatment',
          '24/7 Services'
        ],
      },
      {
        'id': '18',
        'name': 'Ladysmith Hospital',
        'address': 'Ladysmith, KwaZulu-Natal, 3370',
        'latitude': -28.5667,
        'longitude': 29.7833,
        'phone': '+27 36 637 1111',
        'services': [
          'Emergency Care',
          'General Practice',
          'Chronic Disease Management',
          'Pediatrics'
        ],
      },

      // Limpopo Rural Clinics
      {
        'id': '19',
        'name': 'Polokwane Hospital',
        'address': 'Polokwane, Limpopo, 0700',
        'latitude': -23.9045,
        'longitude': 29.4689,
        'phone': '+27 15 287 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Specialist Care',
          '24/7 Services'
        ],
      },
      {
        'id': '20',
        'name': 'Thohoyandou Health Centre',
        'address': 'Thohoyandou, Limpopo, 0950',
        'latitude': -22.9500,
        'longitude': 30.4833,
        'phone': '+27 15 962 1111',
        'services': [
          'Primary Care',
          'HIV/AIDS Treatment',
          'TB Treatment',
          'Family Planning'
        ],
      },

      // North West Province Clinics
      {
        'id': '21',
        'name': 'Rustenburg Hospital',
        'address': 'Rustenburg, North West, 0300',
        'latitude': -25.6667,
        'longitude': 27.2500,
        'phone': '+27 14 590 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Mining Health Services',
          '24/7 Services'
        ],
      },

      // Mpumalanga Clinics
      {
        'id': '22',
        'name': 'Witbank Hospital',
        'address': 'Witbank, Mpumalanga, 1035',
        'latitude': -25.8667,
        'longitude': 29.2333,
        'phone': '+27 13 650 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Occupational Health',
          '24/7 Services'
        ],
      },
      {
        'id': '23',
        'name': 'Nelspruit Hospital',
        'address': 'Nelspruit, Mpumalanga, 1200',
        'latitude': -25.4667,
        'longitude': 30.9833,
        'phone': '+27 13 759 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Specialist Care',
          '24/7 Services'
        ],
      },

      // Northern Cape Clinics
      {
        'id': '24',
        'name': 'Kimberley Hospital',
        'address': 'Kimberley, Northern Cape, 8301',
        'latitude': -28.7333,
        'longitude': 24.7667,
        'phone': '+27 53 802 1111',
        'services': [
          'Emergency Care',
          'Surgery',
          'Maternity',
          'Specialist Care',
          '24/7 Services'
        ],
      },
      {
        'id': '25',
        'name': 'Upington Hospital',
        'address': 'Upington, Northern Cape, 8801',
        'latitude': -28.4500,
        'longitude': 21.2500,
        'phone': '+27 54 337 1111',
        'services': [
          'Emergency Care',
          'General Practice',
          'Chronic Disease Management',
          'Rural Health'
        ],
      },
    ];
  }

  // Check if device is online
  Future<bool> isOnline() async {
    return await _connectivityService.hasInternetConnection();
  }

  // ─── Patient Self-Service API Methods ──────────────────────────────────────

  Future<Map<String, dynamic>> registerPatient(
      Map<String, dynamic> data) async {
    try {
      final response = await http
          .post(
            Uri.parse('$baseUrl/patient/register'),
            headers: {'Content-Type': 'application/json'},
            body: jsonEncode(data),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200 || response.statusCode == 201) {
        final result = jsonDecode(response.body) as Map<String, dynamic>;
        // Save tokens so the user is immediately authenticated after registration
        if (result.containsKey('accessToken')) {
          await _tokenService.saveTokens(
            accessToken: result['accessToken'] as String,
            refreshToken: result['refreshToken'] as String,
          );
        }
        return result;
      }
      final body = jsonDecode(response.body);
      throw Exception(body['message'] ?? 'Registration failed');
    } on TimeoutException {
      throw Exception(
          'Server not reachable. Please check your connection and try again.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Registration failed: $e');
    }
  }

  Future<Map<String, dynamic>> getPatientById(String patientId,
      {String? token}) async {
    try {
      final response = await http
          .get(Uri.parse('$baseUrl/patients/$patientId'),
              headers: _getHeaders(token))
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200) return jsonDecode(response.body);
      throw Exception('Failed to load patient profile');
    } on TimeoutException {
      throw Exception('Server not reachable. Please check your connection.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Failed to load patient profile: $e');
    }
  }

  Future<List<dynamic>> getPatientAppointments(String patientId,
      {String? token}) async {
    try {
      final response = await http
          .get(Uri.parse('$baseUrl/patient/$patientId/appointments'),
              headers: _getHeaders(token))
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200) return jsonDecode(response.body) as List;
    } on TimeoutException {
      // Silently return empty on timeout
    } catch (_) {}
    return [];
  }

  Future<List<dynamic>> getPatientMedications(String patientId,
      {String? token}) async {
    try {
      final response = await http
          .get(Uri.parse('$baseUrl/patient/$patientId/medications'),
              headers: _getHeaders(token))
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200) return jsonDecode(response.body) as List;
    } on TimeoutException {
      // Silently return empty on timeout
    } catch (_) {}
    return [];
  }

  Future<List<dynamic>> getTodayMedicationLogs(String patientId,
      {String? token}) async {
    try {
      final response = await http
          .get(Uri.parse('$baseUrl/patient/$patientId/medication-logs/today'),
              headers: _getHeaders(token))
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200) return jsonDecode(response.body) as List;
    } catch (_) {}
    return [];
  }

  Future<void> logMedicationDose(String medicationId, bool taken,
      {String? token}) async {
    try {
      final response = await http
          .post(
            Uri.parse('$baseUrl/patient/medications/$medicationId/log'),
            headers: _getHeaders(token),
            body: jsonEncode({'taken': taken}),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode != 200 && response.statusCode != 201) {
        throw Exception('Failed to log dose');
      }
    } on TimeoutException {
      throw Exception('Server not reachable. Please try again.');
    }
  }

  Future<void> bookPatientAppointment(Map<String, dynamic> data,
      {String? token}) async {
    try {
      final response = await http
          .post(
            Uri.parse('$baseUrl/appointments'),
            headers: _getHeaders(token),
            body: jsonEncode(data),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode != 200 && response.statusCode != 201) {
        final body = jsonDecode(response.body);
        throw Exception(body['message'] ?? 'Failed to book appointment');
      }
    } on TimeoutException {
      throw Exception('Server not reachable. Please try again.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Failed to book appointment: $e');
    }
  }

  Future<void> cancelPatientAppointment(String id, {String? token}) async {
    try {
      final response = await http
          .put(
            Uri.parse('$baseUrl/appointments/$id/status'),
            headers: _getHeaders(token),
            body: jsonEncode({'status': 'cancelled'}),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode != 200) {
        throw Exception('Failed to cancel appointment');
      }
    } on TimeoutException {
      throw Exception('Server not reachable. Please try again.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Failed to cancel appointment: $e');
    }
  }

  Future<List<dynamic>> getClinics({String? token}) async {
    try {
      final response = await http
          .get(
            Uri.parse('$baseUrl/clinics'),
            headers: _getHeaders(token),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode == 200) return jsonDecode(response.body) as List;
    } catch (_) {}
    return _getMockClinics().take(5).toList();
  }

  Future<void> updatePatientProfile(String patientId, Map<String, dynamic> data,
      {String? token}) async {
    try {
      final response = await http
          .put(
            Uri.parse('$baseUrl/patient/$patientId/profile'),
            headers: _getHeaders(token),
            body: jsonEncode(data),
          )
          .timeout(const Duration(seconds: 10));
      if (response.statusCode != 200) {
        throw Exception('Failed to update profile');
      }
    } on TimeoutException {
      throw Exception('Server not reachable. Please try again.');
    } catch (e) {
      if (e is Exception) rethrow;
      throw Exception('Failed to update profile: $e');
    }
  }

  Map<String, String> _getHeaders(String? token) {
    final headers = {'Content-Type': 'application/json'};
    if (token != null) {
      headers['Authorization'] = 'Bearer $token';
    }
    return headers;
  }

  // ── Logout ───────────────────────────────────────────────────────────────

  /// Calls the server logout endpoint (revokes refresh token) and clears
  /// locally stored tokens regardless of the server response.
  Future<void> logout() async {
    try {
      final headers = await _authHeaders();
      await http
          .post(Uri.parse('$baseUrl/auth/logout'), headers: headers)
          .timeout(const Duration(seconds: 5));
    } catch (_) {
      // Best-effort — always clear local tokens
    }
    await _tokenService.clearTokens();
  }

  /// Expose token state so auth services can check whether the user is
  /// still considered logged in without triggering a network call.
  Future<bool> hasValidSession() async =>
      !(await _tokenService.isAccessTokenExpiredOrMissing()) ||
      (await _tokenService.getRefreshToken() != null);
}
