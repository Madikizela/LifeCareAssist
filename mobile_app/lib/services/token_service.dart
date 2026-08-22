import 'dart:convert';
import 'package:shared_preferences/shared_preferences.dart';
import '../config/api_config.dart';

/// Manages JWT access + refresh token storage and expiry checks.
class TokenService {
  /// Persists the token pair returned by login / refresh / register.
  Future<void> saveTokens({
    required String accessToken,
    required String refreshToken,
  }) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(ApiConfig.accessTokenKey, accessToken);
    await prefs.setString(ApiConfig.refreshTokenKey, refreshToken);
  }

  Future<String?> getAccessToken() async {
    final prefs = await SharedPreferences.getInstance();
    return prefs.getString(ApiConfig.accessTokenKey);
  }

  Future<String?> getRefreshToken() async {
    final prefs = await SharedPreferences.getInstance();
    return prefs.getString(ApiConfig.refreshTokenKey);
  }

  Future<void> clearTokens() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(ApiConfig.accessTokenKey);
    await prefs.remove(ApiConfig.refreshTokenKey);
  }

  /// Returns true when the access token is absent or its `exp` claim is within
  /// 60 seconds of expiring — giving us a window to proactively refresh.
  Future<bool> isAccessTokenExpiredOrMissing() async {
    final token = await getAccessToken();
    if (token == null || token.isEmpty) return true;
    return _isJwtExpiredOrNearExpiry(token, bufferSeconds: 60);
  }

  // ─── Helpers ────────────────────────────────────────────────────────────────

  bool _isJwtExpiredOrNearExpiry(String token, {int bufferSeconds = 0}) {
    try {
      final parts = token.split('.');
      if (parts.length != 3) return true;

      // JWT payload is base64url encoded
      final payload = parts[1];
      final normalized = base64Url.normalize(payload);
      final decoded = utf8.decode(base64Url.decode(normalized));
      final map = jsonDecode(decoded) as Map<String, dynamic>;

      final exp = map['exp'];
      if (exp == null) return true;

      final expiry = DateTime.fromMillisecondsSinceEpoch(
          (exp as int) * 1000, isUtc: true);
      return DateTime.now().toUtc().isAfter(
          expiry.subtract(Duration(seconds: bufferSeconds)));
    } catch (_) {
      return true; // treat parse failures as expired
    }
  }
}
