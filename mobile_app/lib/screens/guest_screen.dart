import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import 'package:geolocator/geolocator.dart';
import 'package:url_launcher/url_launcher.dart';
import '../services/api_service.dart';
import '../services/connectivity_service.dart';
import '../services/storage_service.dart';
import 'login_screen.dart';
import 'patient_login_screen.dart';

class GuestScreen extends StatefulWidget {
  const GuestScreen({super.key});

  @override
  State<GuestScreen> createState() => _GuestScreenState();
}

class _GuestScreenState extends State<GuestScreen> {
  int totalPatients = 0;
  int activeClinics = 0;
  Position? _currentLocation;
  bool _isGettingLocation = false;

  @override
  void initState() {
    super.initState();
    _loadStats();
  }

  Future<void> _loadStats() async {
    try {
      final apiService = context.read<ApiService>();
      final stats = await apiService.getPlatformStats();

      setState(() {
        totalPatients = stats['totalPatients'] ?? 0;
        activeClinics = stats['activeClinics'] ?? 0;
      });
    } catch (e) {
      // Fallback to default values
      setState(() {
        totalPatients = 1247;
        activeClinics = 25;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: SingleChildScrollView(
        child: Column(
          children: [
            // Hero Section
            Container(
              decoration: const BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.topLeft,
                  end: Alignment.bottomRight,
                  colors: [
                    Color(0xFF2563EB), // blue-600
                    Color(0xFF1E40AF), // blue-800
                  ],
                ),
              ),
              child: SafeArea(
                child: Padding(
                  padding: const EdgeInsets.all(16.0),
                  child: Column(
                    children: [
                      // Navigation
                      Row(
                        mainAxisAlignment: MainAxisAlignment.spaceBetween,
                        children: [
                          Row(
                            children: [
                              Container(
                                padding: const EdgeInsets.all(8),
                                decoration: BoxDecoration(
                                  color: Colors.white.withOpacity(0.2),
                                  borderRadius: BorderRadius.circular(8),
                                ),
                                child: const Text(
                                  '🏥',
                                  style: TextStyle(fontSize: 24),
                                ),
                              ),
                              const SizedBox(width: 12),
                              const Text(
                                'Rural Healthcare',
                                style: TextStyle(
                                  fontSize: 20,
                                  fontWeight: FontWeight.bold,
                                  color: Colors.white,
                                ),
                              ),
                            ],
                          ),
                          ElevatedButton(
                            onPressed: () {
                              Navigator.push(
                                context,
                                MaterialPageRoute(
                                  builder: (context) => const LoginScreen(),
                                ),
                              );
                            },
                            style: ElevatedButton.styleFrom(
                              backgroundColor: Colors.white,
                              foregroundColor: const Color(0xFF2563EB),
                            ),
                            child: const Text('Staff Login'),
                          ),
                        ],
                      ),

                      const SizedBox(height: 32),

                      // Hero Content
                      Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          const Text(
                            'Healthcare for Rural South Africa',
                            style: TextStyle(
                              fontSize: 32,
                              fontWeight: FontWeight.bold,
                              color: Colors.white,
                              height: 1.2,
                            ),
                          ),
                          const SizedBox(height: 16),
                          Text(
                            'Connecting patients, clinics, and health workers through technology. Medication reminders, emergency services, and community care.',
                            style: TextStyle(
                              fontSize: 18,
                              color: Colors.blue.shade100,
                              height: 1.5,
                            ),
                          ),
                          const SizedBox(height: 32),

                          // Action Buttons
                          Column(
                            children: [
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton(
                                  onPressed: () {
                                    Navigator.push(
                                      context,
                                      MaterialPageRoute(
                                        builder: (_) =>
                                            const PatientLoginScreen(),
                                      ),
                                    );
                                  },
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF16A34A),
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(
                                        vertical: 16),
                                    textStyle: const TextStyle(
                                        fontSize: 18,
                                        fontWeight: FontWeight.bold),
                                  ),
                                  child: const Text('👤 Patient Portal'),
                                ),
                              ),
                              const SizedBox(height: 12),
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton(
                                  onPressed: () => _showEmergencyCallForm(),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.red,
                                    foregroundColor: Colors.white,
                                    padding: const EdgeInsets.symmetric(
                                        vertical: 16),
                                    textStyle: const TextStyle(fontSize: 18),
                                  ),
                                  child: const Text('🚑 Emergency Call'),
                                ),
                              ),
                              const SizedBox(height: 12),
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton(
                                  onPressed: _isGettingLocation
                                      ? null
                                      : () => _findNearestClinic(),
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: Colors.white,
                                    foregroundColor: const Color(0xFF2563EB),
                                    padding: const EdgeInsets.symmetric(
                                        vertical: 16),
                                    textStyle: const TextStyle(fontSize: 18),
                                  ),
                                  child: _isGettingLocation
                                      ? const Row(
                                          mainAxisAlignment:
                                              MainAxisAlignment.center,
                                          children: [
                                            SizedBox(
                                                width: 20,
                                                height: 20,
                                                child: CircularProgressIndicator(
                                                    strokeWidth: 2,
                                                    valueColor:
                                                        AlwaysStoppedAnimation<
                                                                Color>(
                                                            Color(
                                                                0xFF2563EB)))),
                                            SizedBox(width: 12),
                                            Text('Getting Location...'),
                                          ],
                                        )
                                      : const Text('🏥 Find Clinics'),
                                ),
                              ),
                            ],
                          ),

                          const SizedBox(height: 32),

                          // Stats
                          Row(
                            children: [
                              Expanded(
                                child: Container(
                                  padding: const EdgeInsets.all(16),
                                  decoration: BoxDecoration(
                                    color:
                                        Colors.blue.shade700.withOpacity(0.5),
                                    borderRadius: BorderRadius.circular(12),
                                  ),
                                  child: Column(
                                    children: [
                                      Text(
                                        '$totalPatients+',
                                        style: const TextStyle(
                                          fontSize: 24,
                                          fontWeight: FontWeight.bold,
                                          color: Colors.white,
                                        ),
                                      ),
                                      Text(
                                        'Patients Served',
                                        style: TextStyle(
                                          color: Colors.blue.shade200,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                              const SizedBox(width: 16),
                              Expanded(
                                child: Container(
                                  padding: const EdgeInsets.all(16),
                                  decoration: BoxDecoration(
                                    color:
                                        Colors.blue.shade700.withOpacity(0.5),
                                    borderRadius: BorderRadius.circular(12),
                                  ),
                                  child: Column(
                                    children: [
                                      Text(
                                        '$activeClinics+',
                                        style: const TextStyle(
                                          fontSize: 24,
                                          fontWeight: FontWeight.bold,
                                          color: Colors.white,
                                        ),
                                      ),
                                      Text(
                                        'Active Clinics',
                                        style: TextStyle(
                                          color: Colors.blue.shade200,
                                        ),
                                      ),
                                    ],
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
            ),

            // Features Section
            Padding(
              padding: const EdgeInsets.all(16.0),
              child: Column(
                children: [
                  const SizedBox(height: 32),
                  const Text(
                    'How We Help Rural Communities',
                    style: TextStyle(
                      fontSize: 24,
                      fontWeight: FontWeight.bold,
                      color: Colors.black87,
                    ),
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 8),
                  const Text(
                    'Comprehensive healthcare management designed for South African rural areas',
                    style: TextStyle(
                      fontSize: 16,
                      color: Colors.grey,
                    ),
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 32),

                  // Features Grid
                  Column(
                    children: [
                      _buildFeatureRow(
                        _buildFeatureCard(
                          '💊',
                          'Medication Reminders',
                          'Automated SMS and voice reminders in your language. Never miss a dose again.',
                        ),
                        _buildFeatureCard(
                          '🚑',
                          'Emergency Services',
                          'One-tap emergency calls with GPS location. Fastest ambulance dispatch to your location.',
                        ),
                      ),
                      const SizedBox(height: 16),
                      _buildFeatureRow(
                        _buildFeatureCard(
                          '👨‍⚕️',
                          'Community Health Workers',
                          'Home visits, patient check-ins, and referrals. Connecting rural patients with healthcare.',
                        ),
                        _buildFeatureCard(
                          '📅',
                          'Appointment Management',
                          'Schedule clinic visits, reduce queues, and get reminders 24 hours before your appointment.',
                        ),
                      ),
                      const SizedBox(height: 16),
                      _buildFeatureRow(
                        _buildFeatureCard(
                          '🌍',
                          'Multi-Language Support',
                          'English, isiZulu, isiXhosa, Sesotho, and Setswana. Healthcare in your language.',
                        ),
                        _buildFeatureCard(
                          '📱',
                          'Works Offline',
                          'USSD support for basic phones. SMS fallback when data is unavailable.',
                        ),
                      ),
                    ],
                  ),
                ],
              ),
            ),

            // Emergency Section
            Container(
              margin: const EdgeInsets.all(16),
              padding: const EdgeInsets.all(24),
              decoration: BoxDecoration(
                color: Colors.red.shade50,
                border: Border(
                  top: BorderSide(color: Colors.red.shade500, width: 4),
                ),
                borderRadius: BorderRadius.circular(12),
              ),
              child: Column(
                children: [
                  const Text('🚨', style: TextStyle(fontSize: 48)),
                  const SizedBox(height: 16),
                  const Text(
                    'Medical Emergency?',
                    style: TextStyle(
                      fontSize: 24,
                      fontWeight: FontWeight.bold,
                      color: Colors.black87,
                    ),
                  ),
                  const SizedBox(height: 8),
                  const Text(
                    'Get immediate help. Our system will dispatch the nearest ambulance to your location.',
                    style: TextStyle(
                      fontSize: 16,
                      color: Colors.grey,
                    ),
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 24),
                  SizedBox(
                    width: double.infinity,
                    child: ElevatedButton(
                      onPressed: () => _showEmergencyCallForm(),
                      style: ElevatedButton.styleFrom(
                        backgroundColor: Colors.red,
                        foregroundColor: Colors.white,
                        padding: const EdgeInsets.symmetric(vertical: 16),
                        textStyle: const TextStyle(fontSize: 18),
                      ),
                      child: const Text('🚑 Call Emergency Services Now'),
                    ),
                  ),
                  const SizedBox(height: 16),
                  const Text(
                    'Available 24/7 • GPS-enabled • Multi-language support',
                    style: TextStyle(
                      fontSize: 12,
                      color: Colors.grey,
                    ),
                    textAlign: TextAlign.center,
                  ),
                ],
              ),
            ),

            // Stats Section
            Container(
              color: const Color(0xFF2563EB),
              padding: const EdgeInsets.all(24),
              child: Column(
                children: [
                  const Text(
                    'Platform Statistics',
                    style: TextStyle(
                      fontSize: 20,
                      fontWeight: FontWeight.bold,
                      color: Colors.white,
                    ),
                  ),
                  const SizedBox(height: 24),
                  Row(
                    children: [
                      Expanded(
                        child: _buildStatItem('87%', 'Medication Adherence'),
                      ),
                      Expanded(
                        child:
                            _buildStatItem('<15min', 'Avg Emergency Response'),
                      ),
                    ],
                  ),
                  const SizedBox(height: 16),
                  Row(
                    children: [
                      Expanded(
                        child: _buildStatItem('5', 'Languages Supported'),
                      ),
                      Expanded(
                        child: _buildStatItem('24/7', 'Always Available'),
                      ),
                    ],
                  ),
                ],
              ),
            ),

            // Footer
            Container(
              color: const Color(0xFF1F2937), // gray-800
              padding: const EdgeInsets.all(24.0),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text(
                    'Rural Healthcare Platform',
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                      color: Colors.white,
                    ),
                  ),
                  const SizedBox(height: 8),
                  const Text(
                    'Serving South African rural communities with accessible, technology-driven healthcare solutions.',
                    style: TextStyle(
                      color: Colors.grey,
                    ),
                  ),
                  const SizedBox(height: 24),

                  // Quick Actions
                  Row(
                    children: [
                      Expanded(
                        child: ElevatedButton(
                          onPressed: () => _showEmergencyCallForm(),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: Colors.red,
                            foregroundColor: Colors.white,
                          ),
                          child: const Text('Emergency'),
                        ),
                      ),
                      const SizedBox(width: 12),
                      Expanded(
                        child: ElevatedButton(
                          onPressed: _isGettingLocation
                              ? null
                              : () => _findNearestClinic(),
                          style: ElevatedButton.styleFrom(
                            backgroundColor: Colors.green,
                            foregroundColor: Colors.white,
                          ),
                          child: _isGettingLocation
                              ? const SizedBox(
                                  width: 16,
                                  height: 16,
                                  child: CircularProgressIndicator(
                                    strokeWidth: 2,
                                    valueColor: AlwaysStoppedAnimation<Color>(
                                        Colors.white),
                                  ),
                                )
                              : const Text('Find Clinic'),
                        ),
                      ),
                    ],
                  ),

                  const SizedBox(height: 24),
                  const Text(
                    '© 2024 Rural Healthcare Platform. Built with ❤️ for South African communities.',
                    style: TextStyle(
                      color: Colors.grey,
                      fontSize: 12,
                    ),
                    textAlign: TextAlign.center,
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildFeatureRow(Widget left, Widget right) {
    return IntrinsicHeight(
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Expanded(child: left),
          const SizedBox(width: 16),
          Expanded(child: right),
        ],
      ),
    );
  }

  Widget _buildFeatureCard(String emoji, String title, String description) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        boxShadow: [
          BoxShadow(
            color: Colors.grey.withOpacity(0.1),
            blurRadius: 8,
            offset: const Offset(0, 2),
          ),
        ],
      ),
      child: Column(
        mainAxisAlignment: MainAxisAlignment.start,
        crossAxisAlignment: CrossAxisAlignment.center,
        children: [
          Text(
            emoji,
            style: const TextStyle(fontSize: 32),
          ),
          const SizedBox(height: 12),
          Text(
            title,
            style: const TextStyle(
              fontSize: 16,
              fontWeight: FontWeight.bold,
              color: Colors.black87,
            ),
            textAlign: TextAlign.center,
          ),
          const SizedBox(height: 8),
          Text(
            description,
            style: const TextStyle(
              fontSize: 12,
              color: Colors.grey,
              height: 1.4,
            ),
            textAlign: TextAlign.center,
          ),
        ],
      ),
    );
  }

  Widget _buildStatItem(String value, String label) {
    return Column(
      children: [
        Text(
          value,
          style: const TextStyle(
            fontSize: 32,
            fontWeight: FontWeight.bold,
            color: Colors.white,
          ),
        ),
        Text(
          label,
          style: TextStyle(
            color: Colors.blue.shade200,
          ),
          textAlign: TextAlign.center,
        ),
      ],
    );
  }

  void _showEmergencyCallForm() {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) => GuestEmergencyForm(
        onEmergencyCreated: () {
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(
              content: Text('Emergency call created successfully'),
              backgroundColor: Colors.green,
            ),
          );
        },
      ),
    );
  }

  Future<void> _findNearestClinic() async {
    setState(() => _isGettingLocation = true);

    try {
      // Show initial feedback
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('📍 Getting your location...'),
            backgroundColor: Colors.blue,
            duration: Duration(seconds: 2),
          ),
        );
      }

      // Get current location
      LocationPermission permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
        if (permission == LocationPermission.denied) {
          throw Exception(
              'Location permissions are denied. Please enable location access in your device settings.');
        }
      }

      if (permission == LocationPermission.deniedForever) {
        throw Exception(
            'Location permissions are permanently denied. Please enable location access in your device settings.');
      }

      final position = await Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high,
        timeLimit: const Duration(seconds: 10),
      );

      setState(() {
        _currentLocation = position;
        _isGettingLocation = false;
      });

      if (mounted) {
        // Show location captured feedback
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
                '✅ Location captured: ${position.latitude.toStringAsFixed(4)}, ${position.longitude.toStringAsFixed(4)}'),
            backgroundColor: Colors.green,
            duration: const Duration(seconds: 2),
          ),
        );
        _showNearestClinics(position);
      }
    } catch (e) {
      setState(() => _isGettingLocation = false);
      if (mounted) {
        String errorMessage = 'Failed to get location';
        if (e.toString().contains('permissions')) {
          errorMessage =
              'Location permission required. Please enable location access in settings.';
        } else if (e.toString().contains('timeout') ||
            e.toString().contains('time')) {
          errorMessage =
              'Location request timed out. Please try again or check your GPS signal.';
        }

        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(errorMessage),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 4),
            action: SnackBarAction(
              label: 'Retry',
              textColor: Colors.white,
              onPressed: _findNearestClinic,
            ),
          ),
        );
      }
    }
  }

  void _showNearestClinics(Position position) {
    showModalBottomSheet(
      context: context,
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
      builder: (context) => NearestClinicsSheet(
        userLocation: position,
      ),
    );
  }
}

// Guest Emergency Form
class GuestEmergencyForm extends StatefulWidget {
  final VoidCallback onEmergencyCreated;

  const GuestEmergencyForm({super.key, required this.onEmergencyCreated});

  @override
  State<GuestEmergencyForm> createState() => _GuestEmergencyFormState();
}

class _GuestEmergencyFormState extends State<GuestEmergencyForm> {
  final _formKey = GlobalKey<FormState>();
  final _callerNameController = TextEditingController();
  final _callerPhoneController = TextEditingController();
  final _locationController = TextEditingController();
  final _descriptionController = TextEditingController();

  String _emergencyType = 'medical';
  String _priority = 'high';
  bool _isAnonymous = false;
  bool _isLoading = false;
  Position? _currentLocation;

  @override
  void dispose() {
    _callerNameController.dispose();
    _callerPhoneController.dispose();
    _locationController.dispose();
    _descriptionController.dispose();
    super.dispose();
  }

  Future<void> _getCurrentLocation() async {
    try {
      LocationPermission permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
        if (permission == LocationPermission.denied) {
          throw Exception('Location permissions are denied');
        }
      }

      if (permission == LocationPermission.deniedForever) {
        throw Exception('Location permissions are permanently denied');
      }

      final position = await Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high,
      );

      setState(() {
        _currentLocation = position;
        _locationController.text =
            'GPS: ${position.latitude.toStringAsFixed(6)}, ${position.longitude.toStringAsFixed(6)}';
      });

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Location captured successfully'),
            backgroundColor: Colors.green,
          ),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Failed to get location: $e'),
            backgroundColor: Colors.red,
          ),
        );
      }
    }
  }

  Future<void> _createEmergency() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() => _isLoading = true);

    try {
      final apiService = context.read<ApiService>();

      final emergencyData = <String, dynamic>{
        'emergencyType': _emergencyType,
        'priority': _priority,
        'description': _descriptionController.text.trim(),
        'location': _locationController.text.trim(),
        'isAnonymous': _isAnonymous,
        'isGuestCall': true,
      };

      if (!_isAnonymous) {
        emergencyData['callerName'] = _callerNameController.text.trim();
        emergencyData['callerPhone'] = _callerPhoneController.text.trim();
      }

      if (_currentLocation != null) {
        emergencyData['latitude'] = _currentLocation!.latitude;
        emergencyData['longitude'] = _currentLocation!.longitude;
      }

      // Create emergency without token (guest call)
      final result = await apiService.createEmergency(emergencyData);

      if (mounted) {
        Navigator.pop(context);
        final isOffline = result['isOffline'] == true;
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(isOffline
                ? 'Emergency saved — will be sent when server is available.'
                : 'Emergency call created! Help is on the way.'),
            backgroundColor: isOffline ? Colors.orange : Colors.green,
            duration: const Duration(seconds: 5),
          ),
        );
        widget.onEmergencyCreated();
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Failed to create emergency call: $e'),
            backgroundColor: Colors.red,
          ),
        );
      }
    } finally {
      if (mounted) {
        setState(() => _isLoading = false);
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Container(
      height: MediaQuery.of(context).size.height * 0.9,
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      child: Column(
        children: [
          // Header
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: Colors.red.shade50,
              borderRadius:
                  const BorderRadius.vertical(top: Radius.circular(20)),
            ),
            child: Row(
              children: [
                IconButton(
                  onPressed: () => Navigator.pop(context),
                  icon: const Icon(Icons.close),
                ),
                const Expanded(
                  child: Text(
                    'Emergency Call',
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                    ),
                    textAlign: TextAlign.center,
                  ),
                ),
                const SizedBox(width: 48),
              ],
            ),
          ),

          // Form
          Expanded(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(16),
              child: Form(
                key: _formKey,
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    // Anonymous toggle
                    SwitchListTile(
                      title: const Text('Anonymous Call'),
                      subtitle: const Text('Hide your personal information'),
                      value: _isAnonymous,
                      onChanged: (value) =>
                          setState(() => _isAnonymous = value),
                    ),

                    const SizedBox(height: 16),

                    // Caller Information (if not anonymous)
                    if (!_isAnonymous) ...[
                      TextFormField(
                        controller: _callerNameController,
                        decoration: const InputDecoration(
                          labelText: 'Your Name',
                          border: OutlineInputBorder(),
                        ),
                        validator: (value) {
                          if (!_isAnonymous &&
                              (value == null || value.trim().isEmpty)) {
                            return 'Please enter your name';
                          }
                          return null;
                        },
                      ),
                      const SizedBox(height: 16),
                      TextFormField(
                        controller: _callerPhoneController,
                        decoration: const InputDecoration(
                          labelText: 'Your Phone Number',
                          border: OutlineInputBorder(),
                        ),
                        keyboardType: TextInputType.phone,
                        validator: (value) {
                          if (!_isAnonymous &&
                              (value == null || value.trim().isEmpty)) {
                            return 'Please enter your phone number';
                          }
                          return null;
                        },
                      ),
                      const SizedBox(height: 16),
                    ],

                    // Emergency Type
                    DropdownButtonFormField<String>(
                      initialValue: _emergencyType,
                      decoration: const InputDecoration(
                        labelText: 'Emergency Type',
                        border: OutlineInputBorder(),
                      ),
                      items: const [
                        DropdownMenuItem(
                            value: 'medical', child: Text('Medical Emergency')),
                        DropdownMenuItem(
                            value: 'accident', child: Text('Accident')),
                        DropdownMenuItem(
                            value: 'security', child: Text('Security Issue')),
                      ],
                      onChanged: (value) =>
                          setState(() => _emergencyType = value!),
                    ),

                    const SizedBox(height: 16),

                    // Priority
                    DropdownButtonFormField<String>(
                      initialValue: _priority,
                      decoration: const InputDecoration(
                        labelText: 'Priority Level',
                        border: OutlineInputBorder(),
                      ),
                      items: const [
                        DropdownMenuItem(
                            value: 'critical', child: Text('Critical')),
                        DropdownMenuItem(value: 'high', child: Text('High')),
                        DropdownMenuItem(
                            value: 'medium', child: Text('Medium')),
                      ],
                      onChanged: (value) => setState(() => _priority = value!),
                    ),

                    const SizedBox(height: 16),

                    // Location
                    Row(
                      children: [
                        Expanded(
                          child: TextFormField(
                            controller: _locationController,
                            decoration: const InputDecoration(
                              labelText: 'Emergency Location',
                              border: OutlineInputBorder(),
                            ),
                            validator: (value) {
                              if (value == null || value.trim().isEmpty) {
                                return 'Please enter the emergency location';
                              }
                              return null;
                            },
                          ),
                        ),
                        const SizedBox(width: 8),
                        IconButton(
                          onPressed: _getCurrentLocation,
                          icon: const Icon(Icons.my_location),
                          tooltip: 'Use current location',
                        ),
                      ],
                    ),

                    const SizedBox(height: 16),

                    // Description
                    TextFormField(
                      controller: _descriptionController,
                      decoration: const InputDecoration(
                        labelText: 'Emergency Description',
                        border: OutlineInputBorder(),
                      ),
                      maxLines: 3,
                      validator: (value) {
                        if (value == null || value.trim().isEmpty) {
                          return 'Please describe the emergency';
                        }
                        return null;
                      },
                    ),

                    const SizedBox(height: 24),

                    // Submit Button
                    SizedBox(
                      width: double.infinity,
                      child: ElevatedButton(
                        onPressed: _isLoading ? null : _createEmergency,
                        style: ElevatedButton.styleFrom(
                          backgroundColor: Colors.red,
                          foregroundColor: Colors.white,
                          padding: const EdgeInsets.symmetric(vertical: 16),
                        ),
                        child: _isLoading
                            ? const CircularProgressIndicator(
                                color: Colors.white)
                            : const Text('Create Emergency Call'),
                      ),
                    ),
                  ],
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

// Nearest Clinics Sheet
class NearestClinicsSheet extends StatefulWidget {
  final Position userLocation;

  const NearestClinicsSheet({super.key, required this.userLocation});

  @override
  State<NearestClinicsSheet> createState() => _NearestClinicsSheetsState();
}

class _NearestClinicsSheetsState extends State<NearestClinicsSheet> {
  List<Map<String, dynamic>> _systemClinics = [];
  List<Map<String, dynamic>> _googlePlaces = [];
  bool _isLoading = true;
  int _selectedTab = 0; // 0 = System Clinics, 1 = Google Places

  @override
  void initState() {
    super.initState();
    _loadNearestClinics();
  }

  Future<void> _loadNearestClinics() async {
    try {
      final apiService = context.read<ApiService>();
      final results = await apiService.getNearestClinics(
        widget.userLocation.latitude,
        widget.userLocation.longitude,
      );

      setState(() {
        _systemClinics = results['system_clinics'] ?? [];
        _googlePlaces = results['google_places'] ?? [];
        _isLoading = false;
      });

      // Debug: Print the results to see what we're getting
      print('System clinics found: ${_systemClinics.length}');
      print('Google Places found: ${_googlePlaces.length}');
      if (_googlePlaces.isNotEmpty) {
        print('First Google Place: ${_googlePlaces.first['name']}');
      }

      // Show success message if we found clinics
      if (mounted && (_systemClinics.isNotEmpty || _googlePlaces.isNotEmpty)) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
                'Found ${_systemClinics.length} system clinics + ${_googlePlaces.length} Google Places nearby'),
            backgroundColor: Colors.green,
            duration: const Duration(seconds: 3),
          ),
        );
      }
    } catch (e) {
      setState(() => _isLoading = false);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: const Text(
                'Using offline data. Check your internet connection for more results.'),
            backgroundColor: Colors.orange,
            duration: const Duration(seconds: 3),
            action: SnackBarAction(
              label: 'Retry',
              textColor: Colors.white,
              onPressed: () {
                setState(() => _isLoading = true);
                _loadNearestClinics();
              },
            ),
          ),
        );
      }
    }
  }

  Widget _buildClinicsList() {
    final currentList = _selectedTab == 0 ? _systemClinics : _googlePlaces;
    final isSystemTab = _selectedTab == 0;

    if (currentList.isEmpty) {
      return Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(
              Icons.location_off,
              size: 64,
              color: Colors.grey,
            ),
            const SizedBox(height: 16),
            Text(
              isSystemTab
                  ? 'No system clinics found nearby'
                  : 'No Google Places found nearby',
              style: const TextStyle(
                fontSize: 16,
                color: Colors.grey,
              ),
            ),
            if (!isSystemTab) ...[
              const SizedBox(height: 8),
              const Text(
                'Make sure you have internet connection\nand Google Places API is configured',
                style: TextStyle(
                  fontSize: 12,
                  color: Colors.grey,
                ),
                textAlign: TextAlign.center,
              ),
            ],
          ],
        ),
      );
    }

    return ListView.builder(
      padding: const EdgeInsets.all(16),
      itemCount: currentList.length,
      itemBuilder: (context, index) {
        final clinic = currentList[index];
        final distance = clinic['distance'] ??
            _calculateDistance(
              widget.userLocation.latitude,
              widget.userLocation.longitude,
              clinic['latitude'] ?? 0.0,
              clinic['longitude'] ?? 0.0,
            );

        return Card(
          margin: const EdgeInsets.only(bottom: 12),
          child: ListTile(
            leading: Container(
              padding: const EdgeInsets.all(8),
              decoration: BoxDecoration(
                color:
                    isSystemTab ? Colors.green.shade100 : Colors.blue.shade100,
                borderRadius: BorderRadius.circular(8),
              ),
              child: Icon(
                Icons.local_hospital,
                color:
                    isSystemTab ? Colors.green.shade600 : Colors.blue.shade600,
              ),
            ),
            title: Row(
              children: [
                Expanded(
                  child: Text(
                    clinic['name'] ?? 'Unknown Clinic',
                    style: const TextStyle(fontWeight: FontWeight.bold),
                    overflow: TextOverflow.ellipsis,
                    maxLines: 2,
                  ),
                ),
                if (!isSystemTab &&
                    clinic['rating'] != null &&
                    clinic['rating'] > 0)
                  Flexible(
                    flex: 0,
                    child: Container(
                      margin: const EdgeInsets.only(left: 6),
                      padding: const EdgeInsets.symmetric(
                          horizontal: 6, vertical: 2),
                      decoration: BoxDecoration(
                        color: Colors.orange.shade100,
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.star,
                              size: 12, color: Colors.orange.shade600),
                          const SizedBox(width: 2),
                          Text(
                            clinic['rating'].toStringAsFixed(1),
                            style: TextStyle(
                              fontSize: 10,
                              color: Colors.orange.shade600,
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
              ],
            ),
            subtitle: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (clinic['address'] != null) Text(clinic['address']),
                const SizedBox(height: 4),
                Wrap(
                  spacing: 8,
                  runSpacing: 4,
                  crossAxisAlignment: WrapCrossAlignment.center,
                  children: [
                    Text(
                      '${distance.toStringAsFixed(1)} km away',
                      style: TextStyle(
                        color: isSystemTab
                            ? Colors.green.shade600
                            : Colors.blue.shade600,
                        fontWeight: FontWeight.w500,
                      ),
                    ),
                    if (!isSystemTab && clinic['isOpen'] != null)
                      Container(
                        padding: const EdgeInsets.symmetric(
                            horizontal: 6, vertical: 2),
                        decoration: BoxDecoration(
                          color: (clinic['isOpen'] as String)
                                  .toLowerCase()
                                  .contains('open')
                              ? Colors.green.shade100
                              : Colors.red.shade100,
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: Text(
                          clinic['isOpen'],
                          style: TextStyle(
                            fontSize: 10,
                            color: (clinic['isOpen'] as String)
                                    .toLowerCase()
                                    .contains('open')
                                ? Colors.green.shade700
                                : Colors.red.shade700,
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                      ),
                  ],
                ),
                if (clinic['services'] != null &&
                    clinic['services'].isNotEmpty) ...[
                  const SizedBox(height: 4),
                  Wrap(
                    spacing: 4,
                    runSpacing: 2,
                    children: (clinic['services'] as List<dynamic>)
                        .take(3)
                        .map((service) => Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 6, vertical: 2),
                              decoration: BoxDecoration(
                                color: Colors.grey.shade200,
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: Text(
                                service.toString(),
                                style: const TextStyle(
                                  fontSize: 10,
                                  color: Colors.grey,
                                ),
                              ),
                            ))
                        .toList(),
                  ),
                ],
              ],
            ),
            trailing: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                if (clinic['phone'] != null &&
                    clinic['phone'] != 'Call for info')
                  IconButton(
                    onPressed: () => _makePhoneCall(clinic['phone']),
                    icon: const Icon(Icons.phone),
                    tooltip: 'Call clinic',
                  ),
                IconButton(
                  onPressed: () => _openMaps(
                    clinic['latitude'] ?? 0.0,
                    clinic['longitude'] ?? 0.0,
                    clinic['name'] ?? 'Clinic',
                  ),
                  icon: const Icon(Icons.directions),
                  tooltip: 'Get directions',
                ),
              ],
            ),
            isThreeLine: true,
          ),
        );
      },
    );
  }

  double _calculateDistance(
      double lat1, double lon1, double lat2, double lon2) {
    return Geolocator.distanceBetween(lat1, lon1, lat2, lon2) /
        1000; // Convert to km
  }

  Future<void> _makePhoneCall(String phoneNumber) async {
    final Uri phoneUri = Uri.parse('tel:$phoneNumber');
    if (await canLaunchUrl(phoneUri)) {
      await launchUrl(phoneUri);
    } else {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Unable to make phone call'),
            backgroundColor: Colors.red,
          ),
        );
      }
    }
  }

  Future<void> _openMaps(double lat, double lng, String name) async {
    final Uri mapsUri =
        Uri.parse('https://www.google.com/maps/search/?api=1&query=$lat,$lng');
    if (await canLaunchUrl(mapsUri)) {
      await launchUrl(mapsUri);
    } else {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Unable to open maps'),
            backgroundColor: Colors.red,
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Container(
      height: MediaQuery.of(context).size.height * 0.8,
      decoration: const BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
      ),
      child: Column(
        children: [
          // Header
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: Colors.green.shade50,
              borderRadius:
                  const BorderRadius.vertical(top: Radius.circular(20)),
            ),
            child: Row(
              children: [
                IconButton(
                  onPressed: () => Navigator.pop(context),
                  icon: const Icon(Icons.close),
                ),
                const Expanded(
                  child: Text(
                    'Nearest Healthcare Facilities',
                    style: TextStyle(
                      fontSize: 18,
                      fontWeight: FontWeight.bold,
                    ),
                    textAlign: TextAlign.center,
                  ),
                ),
                IconButton(
                  onPressed: _isLoading
                      ? null
                      : () {
                          setState(() => _isLoading = true);
                          _loadNearestClinics();
                        },
                  icon: _isLoading
                      ? const SizedBox(
                          width: 20,
                          height: 20,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Icon(Icons.refresh),
                  tooltip: 'Refresh results',
                ),
              ],
            ),
          ),

          // Tab Bar
          Container(
            decoration: BoxDecoration(
              color: Colors.grey.shade100,
              border: Border(bottom: BorderSide(color: Colors.grey.shade300)),
            ),
            child: Row(
              children: [
                Expanded(
                  child: GestureDetector(
                    onTap: () => setState(() => _selectedTab = 0),
                    child: Container(
                      padding: const EdgeInsets.symmetric(vertical: 12),
                      decoration: BoxDecoration(
                        color: _selectedTab == 0
                            ? Colors.green.shade50
                            : Colors.transparent,
                        border: Border(
                          bottom: BorderSide(
                            color: _selectedTab == 0
                                ? Colors.green
                                : Colors.transparent,
                            width: 2,
                          ),
                        ),
                      ),
                      child: Column(
                        children: [
                          Text(
                            'System Clinics',
                            style: TextStyle(
                              fontWeight: FontWeight.w500,
                              color: _selectedTab == 0
                                  ? Colors.green.shade700
                                  : Colors.grey.shade600,
                            ),
                          ),
                          Text(
                            '(${_systemClinics.length})',
                            style: TextStyle(
                              fontSize: 12,
                              color: _selectedTab == 0
                                  ? Colors.green.shade600
                                  : Colors.grey.shade500,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
                Expanded(
                  child: GestureDetector(
                    onTap: () => setState(() => _selectedTab = 1),
                    child: Container(
                      padding: const EdgeInsets.symmetric(vertical: 12),
                      decoration: BoxDecoration(
                        color: _selectedTab == 1
                            ? Colors.blue.shade50
                            : Colors.transparent,
                        border: Border(
                          bottom: BorderSide(
                            color: _selectedTab == 1
                                ? Colors.blue
                                : Colors.transparent,
                            width: 2,
                          ),
                        ),
                      ),
                      child: Column(
                        children: [
                          Text(
                            'Google Places',
                            style: TextStyle(
                              fontWeight: FontWeight.w500,
                              color: _selectedTab == 1
                                  ? Colors.blue.shade700
                                  : Colors.grey.shade600,
                            ),
                          ),
                          Text(
                            '(${_googlePlaces.length})',
                            style: TextStyle(
                              fontSize: 12,
                              color: _selectedTab == 1
                                  ? Colors.blue.shade600
                                  : Colors.grey.shade500,
                            ),
                          ),
                        ],
                      ),
                    ),
                  ),
                ),
              ],
            ),
          ),

          // Content
          Expanded(
            child: _isLoading
                ? const Center(child: CircularProgressIndicator())
                : _buildClinicsList(),
          ),
        ],
      ),
    );
  }
}
