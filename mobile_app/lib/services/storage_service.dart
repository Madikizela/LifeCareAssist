import 'dart:convert';
import 'package:shared_preferences/shared_preferences.dart';

class StorageService {
  static const String _patientsKey = 'cached_patients';
  static const String _appointmentsKey = 'cached_appointments';
  static const String _emergenciesKey = 'cached_emergencies';
  static const String _medicationsKey = 'cached_medications';
  static const String _lastSyncKey = 'last_sync_time';

  // Cache patients data
  Future<void> cachePatients(List<dynamic> patients) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_patientsKey, jsonEncode(patients));
    await _updateLastSync();
  }

  Future<List<dynamic>?> getCachedPatients() async {
    final prefs = await SharedPreferences.getInstance();
    final patientsJson = prefs.getString(_patientsKey);
    if (patientsJson != null) {
      return jsonDecode(patientsJson);
    }
    return null;
  }

  // Cache appointments data
  Future<void> cacheAppointments(List<dynamic> appointments) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_appointmentsKey, jsonEncode(appointments));
    await _updateLastSync();
  }

  Future<List<dynamic>?> getCachedAppointments() async {
    final prefs = await SharedPreferences.getInstance();
    final appointmentsJson = prefs.getString(_appointmentsKey);
    if (appointmentsJson != null) {
      return jsonDecode(appointmentsJson);
    }
    return null;
  }

  // Cache emergencies data
  Future<void> cacheEmergencies(List<dynamic> emergencies) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_emergenciesKey, jsonEncode(emergencies));
    await _updateLastSync();
  }

  Future<List<dynamic>?> getCachedEmergencies() async {
    final prefs = await SharedPreferences.getInstance();
    final emergenciesJson = prefs.getString(_emergenciesKey);
    if (emergenciesJson != null) {
      return jsonDecode(emergenciesJson);
    }
    return null;
  }

  // Cache medications data
  Future<void> cacheMedications(List<dynamic> medications) async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_medicationsKey, jsonEncode(medications));
    await _updateLastSync();
  }

  Future<List<dynamic>?> getCachedMedications() async {
    final prefs = await SharedPreferences.getInstance();
    final medicationsJson = prefs.getString(_medicationsKey);
    if (medicationsJson != null) {
      return jsonDecode(medicationsJson);
    }
    return null;
  }

  // Offline queue management
  Future<void> addToOfflineQueue(String action, Map<String, dynamic> data) async {
    final prefs = await SharedPreferences.getInstance();
    final queueJson = prefs.getString('offline_queue') ?? '[]';
    final queue = jsonDecode(queueJson) as List;
    
    queue.add({
      'id': DateTime.now().millisecondsSinceEpoch.toString(),
      'action': action,
      'data': data,
      'timestamp': DateTime.now().toIso8601String(),
    });
    
    await prefs.setString('offline_queue', jsonEncode(queue));
  }

  Future<List<dynamic>> getOfflineQueue() async {
    final prefs = await SharedPreferences.getInstance();
    final queueJson = prefs.getString('offline_queue') ?? '[]';
    return jsonDecode(queueJson);
  }

  Future<void> removeFromOfflineQueue(String id) async {
    final prefs = await SharedPreferences.getInstance();
    final queueJson = prefs.getString('offline_queue') ?? '[]';
    final queue = jsonDecode(queueJson) as List;
    
    queue.removeWhere((item) => item['id'] == id);
    await prefs.setString('offline_queue', jsonEncode(queue));
  }

  Future<void> clearOfflineQueue() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove('offline_queue');
  }

  // Sync management
  Future<void> _updateLastSync() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_lastSyncKey, DateTime.now().toIso8601String());
  }

  Future<DateTime?> getLastSyncTime() async {
    final prefs = await SharedPreferences.getInstance();
    final lastSyncStr = prefs.getString(_lastSyncKey);
    if (lastSyncStr != null) {
      return DateTime.parse(lastSyncStr);
    }
    return null;
  }

  // Clear all cache
  Future<void> clearAllCache() async {
    final prefs = await SharedPreferences.getInstance();
    await prefs.remove(_patientsKey);
    await prefs.remove(_appointmentsKey);
    await prefs.remove(_emergenciesKey);
    await prefs.remove(_medicationsKey);
    await prefs.remove(_lastSyncKey);
  }

  // Check if data is stale (older than 1 hour)
  Future<bool> isDataStale() async {
    final lastSync = await getLastSyncTime();
    if (lastSync == null) return true;
    
    final now = DateTime.now();
    final difference = now.difference(lastSync);
    return difference.inHours >= 1;
  }
}