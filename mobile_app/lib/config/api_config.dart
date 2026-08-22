import 'package:flutter/foundation.dart';

/// Central configuration for all API endpoints and keys.
///
/// Override [apiBaseUrl] at build time by passing a Dart define:
///   flutter run --dart-define=API_BASE_URL=https://api.lifecareassist.co.za/api
///
/// In CI/CD:
///   flutter build apk --dart-define=API_BASE_URL=${{ secrets.API_BASE_URL }}
class ApiConfig {
  // ── API base URL ────────────────────────────────────────────────────────────
  // Reads from --dart-define, falls back to environment-appropriate defaults.
  static const String apiBaseUrl = String.fromEnvironment(
    'API_BASE_URL',
    defaultValue: _defaultApiUrl,
  );

  static const String _defaultApiUrl = kDebugMode
      ? 'http://10.0.2.2:5000/api' // Android emulator → localhost
      : 'https://api.lifecareassist.co.za/api';

  // ── Google Places API key ──────────────────────────────────────────────────
  static const String googlePlacesApiKey = String.fromEnvironment(
    'GOOGLE_PLACES_API_KEY',
    defaultValue: '',
  );

  static bool get useDemoMode => googlePlacesApiKey.isEmpty;

  // ── Token storage keys (shared_preferences) ────────────────────────────────
  static const String accessTokenKey = 'auth_access_token';
  static const String refreshTokenKey = 'auth_refresh_token';
  static const String userDataKey = 'auth_user_data';
}
