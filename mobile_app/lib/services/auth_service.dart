import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'dart:convert';

class AuthService extends ChangeNotifier {
  User? _currentUser;
  String? _token;
  bool _isLoggedIn = false;

  User? get currentUser => _currentUser;
  String? get token => _token;
  bool get isLoggedIn => _isLoggedIn;

  AuthService() {
    _loadUserFromStorage();
  }

  Future<void> _loadUserFromStorage() async {
    final prefs = await SharedPreferences.getInstance();
    final userJson = prefs.getString('user');
    final token = prefs.getString('token');

    if (userJson != null && token != null) {
      _currentUser = User.fromJson(jsonDecode(userJson));
      _token = token;
      _isLoggedIn = true;
      notifyListeners();
    }
  }

  Future<bool> login(String email, String password) async {
    try {
      // This would normally make an API call
      // For now, simulate a successful login

      // Mock user data - replace with actual API call
      final userData = {
        'id': '123e4567-e89b-12d3-a456-426614174000',
        'email': email,
        'firstName': 'John',
        'lastName': 'Doe',
        'role': 'health_worker',
        'clinicId': null,
        'requirePasswordChange': false,
      };

      _currentUser = User.fromJson(userData);
      _token = 'mock_token_${DateTime.now().millisecondsSinceEpoch}';
      _isLoggedIn = true;

      // Save to storage
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('user', jsonEncode(userData));
      await prefs.setString('token', _token!);

      notifyListeners();
      return true;
    } catch (e) {
      return false;
    }
  }

  Future<void> loginWithApiResponse(Map<String, dynamic> response) async {
    try {
      final userData = response['user'];
      final token = response['token'];

      _currentUser = User.fromJson(userData);
      _token = token;
      _isLoggedIn = true;

      // Save to storage
      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('user', jsonEncode(userData));
      await prefs.setString('token', token);

      notifyListeners();
    } catch (e) {
      throw Exception('Failed to process login response: $e');
    }
  }

  Future<void> loginAsPatient(Map<String, dynamic> response) async {
    try {
      final userData = response['user'];
      final token = response['token'];

      _currentUser = User.fromJson(userData);
      _token = token;
      _isLoggedIn = true;

      final prefs = await SharedPreferences.getInstance();
      await prefs.setString('user', jsonEncode(userData));
      await prefs.setString('token', token);

      notifyListeners();
    } catch (e) {
      throw Exception('Failed to process patient login: $e');
    }
  }

  Future<void> logout() async {
    _currentUser = null;
    _token = null;
    _isLoggedIn = false;

    final prefs = await SharedPreferences.getInstance();
    await prefs.remove('user');
    await prefs.remove('token');

    notifyListeners();
  }

  bool hasRole(String role) {
    return _currentUser?.role == role;
  }

  bool canAccessFeature(String feature) {
    if (_currentUser == null) return false;

    switch (feature) {
      case 'create_patient':
        return ['clinic_admin', 'health_worker'].contains(_currentUser!.role);
      case 'create_appointment':
        return ['clinic_admin', 'health_worker'].contains(_currentUser!.role);
      case 'create_medication':
        return ['clinic_admin', 'health_worker'].contains(_currentUser!.role);
      case 'create_emergency':
        return true; // All roles can create emergency calls
      case 'view_patients':
        return ['clinic_admin', 'health_worker', 'caregiver']
            .contains(_currentUser!.role);
      default:
        return false;
    }
  }
}

class User {
  final String id;
  final String email;
  final String firstName;
  final String lastName;
  final String role;
  final String? clinicId;
  final String? patientId;
  final bool requirePasswordChange;

  User({
    required this.id,
    required this.email,
    required this.firstName,
    required this.lastName,
    required this.role,
    this.clinicId,
    this.patientId,
    required this.requirePasswordChange,
  });

  factory User.fromJson(Map<String, dynamic> json) {
    return User(
      id: json['id'],
      email: json['email'],
      firstName: json['firstName'],
      lastName: json['lastName'],
      role: json['role'],
      clinicId: json['clinicId'],
      patientId: json['patientId'],
      requirePasswordChange: json['requirePasswordChange'] ?? false,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'email': email,
      'firstName': firstName,
      'lastName': lastName,
      'role': role,
      'clinicId': clinicId,
      'patientId': patientId,
      'requirePasswordChange': requirePasswordChange,
    };
  }

  String get fullName => '$firstName $lastName';

  bool get isPatient => role == 'patient';

  String get roleDisplayName {
    switch (role) {
      case 'patient':
        return 'Patient';
      case 'clinic_admin':
        return 'Clinic Admin';
      case 'health_worker':
        return 'Health Worker';
      case 'caregiver':
        return 'Caregiver';
      default:
        return role;
    }
  }
}
