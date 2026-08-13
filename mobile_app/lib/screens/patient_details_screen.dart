import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';

class PatientDetailsScreen extends StatefulWidget {
  final String patientId;

  const PatientDetailsScreen({super.key, required this.patientId});

  @override
  State<PatientDetailsScreen> createState() => _PatientDetailsScreenState();
}

class _PatientDetailsScreenState extends State<PatientDetailsScreen> {
  Map<String, dynamic>? _patient;
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _loadPatientDetails();
  }

  Future<void> _loadPatientDetails() async {
    try {
      final apiService = context.read<ApiService>();
      final authService = context.read<AuthService>();

      final patient = await apiService.getPatient(
        widget.patientId,
        token: authService.token,
      );

      setState(() {
        _patient = patient;
        _isLoading = false;
      });
    } catch (e) {
      setState(() => _isLoading = false);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Failed to load patient details: $e'),
            backgroundColor: Colors.red,
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_patient != null
            ? '${_patient!['firstName']} ${_patient!['lastName']}'
            : 'Patient Details'),
        backgroundColor: Colors.blue.shade600,
        foregroundColor: Colors.white,
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _patient == null
              ? const Center(
                  child: Text('Patient not found'),
                )
              : RefreshIndicator(
                  onRefresh: _loadPatientDetails,
                  child: SingleChildScrollView(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        // Patient Header
                        Container(
                          width: double.infinity,
                          padding: const EdgeInsets.all(20),
                          decoration: BoxDecoration(
                            gradient: LinearGradient(
                              colors: [
                                Colors.blue.shade600,
                                Colors.blue.shade400
                              ],
                              begin: Alignment.topLeft,
                              end: Alignment.bottomRight,
                            ),
                            borderRadius: BorderRadius.circular(16),
                          ),
                          child: Column(
                            children: [
                              CircleAvatar(
                                radius: 40,
                                backgroundColor: Colors.white.withOpacity(0.2),
                                child: Text(
                                  '${_patient!['firstName'][0]}${_patient!['lastName'][0]}'
                                      .toUpperCase(),
                                  style: const TextStyle(
                                    color: Colors.white,
                                    fontSize: 24,
                                    fontWeight: FontWeight.bold,
                                  ),
                                ),
                              ),
                              const SizedBox(height: 12),
                              Text(
                                '${_patient!['firstName']} ${_patient!['lastName']}',
                                style: const TextStyle(
                                  color: Colors.white,
                                  fontSize: 20,
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                              const SizedBox(height: 4),
                              Text(
                                _patient!['phoneNumber'] ?? '',
                                style: TextStyle(
                                  color: Colors.white.withOpacity(0.9),
                                  fontSize: 16,
                                ),
                              ),
                            ],
                          ),
                        ),

                        const SizedBox(height: 24),

                        // Basic Information
                        _buildSection(
                          'Basic Information',
                          Icons.person,
                          [
                            _buildInfoRow('ID Number',
                                _patient!['idNumber'] ?? 'Not provided'),
                            _buildInfoRow('Date of Birth',
                                _formatDate(_patient!['dateOfBirth'])),
                            _buildInfoRow(
                                'Preferred Language',
                                _getLanguageName(
                                    _patient!['preferredLanguage'])),
                          ],
                        ),

                        const SizedBox(height: 16),

                        // Contact Information
                        _buildSection(
                          'Contact Information',
                          Icons.contact_phone,
                          [
                            _buildInfoRow('Home Address',
                                _patient!['homeAddress'] ?? 'Not provided'),
                            _buildInfoRow(
                                'Emergency Contact',
                                _patient!['emergencyContactName'] ??
                                    'Not provided'),
                            _buildInfoRow(
                                'Emergency Phone',
                                _patient!['emergencyContactPhone'] ??
                                    'Not provided'),
                          ],
                        ),

                        const SizedBox(height: 16),

                        // Medical Information
                        _buildSection(
                          'Medical Information',
                          Icons.medical_services,
                          [
                            _buildInfoRow(
                              'Chronic Conditions',
                              _patient!['chronicConditions'] != null &&
                                      (_patient!['chronicConditions'] as List)
                                          .isNotEmpty
                                  ? (_patient!['chronicConditions'] as List)
                                      .join(', ')
                                  : 'None recorded',
                            ),
                            _buildInfoRow(
                              'Allergies',
                              _patient!['allergies'] != null &&
                                      (_patient!['allergies'] as List)
                                          .isNotEmpty
                                  ? (_patient!['allergies'] as List).join(', ')
                                  : 'None recorded',
                            ),
                          ],
                        ),

                        const SizedBox(height: 16),

                        // Current Medications
                        if (_patient!['medications'] != null &&
                            (_patient!['medications'] as List).isNotEmpty)
                          _buildMedicationsSection(),

                        const SizedBox(height: 16),

                        // Upcoming Appointments
                        if (_patient!['upcomingAppointments'] != null &&
                            (_patient!['upcomingAppointments'] as List)
                                .isNotEmpty)
                          _buildAppointmentsSection(),
                      ],
                    ),
                  ),
                ),
    );
  }

  Widget _buildSection(String title, IconData icon, List<Widget> children) {
    return Container(
      width: double.infinity,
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
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(icon, color: Colors.blue.shade600, size: 20),
              const SizedBox(width: 8),
              Text(
                title,
                style: const TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          ...children,
        ],
      ),
    );
  }

  Widget _buildInfoRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 120,
            child: Text(
              label,
              style: TextStyle(
                color: Colors.grey.shade600,
                fontSize: 14,
              ),
            ),
          ),
          Expanded(
            child: Text(
              value,
              style: const TextStyle(
                fontSize: 14,
                fontWeight: FontWeight.w500,
              ),
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildMedicationsSection() {
    final medications = _patient!['medications'] as List;

    return Container(
      width: double.infinity,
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
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(Icons.medication, color: Colors.orange.shade600, size: 20),
              const SizedBox(width: 8),
              const Text(
                'Current Medications',
                style: TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          ...medications.map((med) => Container(
                margin: const EdgeInsets.only(bottom: 8),
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Colors.orange.shade50,
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: Colors.orange.shade200),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      med['name'],
                      style: const TextStyle(
                        fontWeight: FontWeight.bold,
                        fontSize: 14,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      '${med['dosage']} - ${med['frequency']}',
                      style: TextStyle(
                        color: Colors.grey.shade700,
                        fontSize: 12,
                      ),
                    ),
                  ],
                ),
              )),
        ],
      ),
    );
  }

  Widget _buildAppointmentsSection() {
    final appointments = _patient!['upcomingAppointments'] as List;

    return Container(
      width: double.infinity,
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
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Icon(Icons.calendar_today,
                  color: Colors.green.shade600, size: 20),
              const SizedBox(width: 8),
              const Text(
                'Upcoming Appointments',
                style: TextStyle(
                  fontSize: 16,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          ...appointments.map((apt) => Container(
                margin: const EdgeInsets.only(bottom: 8),
                padding: const EdgeInsets.all(12),
                decoration: BoxDecoration(
                  color: Colors.green.shade50,
                  borderRadius: BorderRadius.circular(8),
                  border: Border.all(color: Colors.green.shade200),
                ),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      _formatDateTime(apt['scheduledDateTime']),
                      style: const TextStyle(
                        fontWeight: FontWeight.bold,
                        fontSize: 14,
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      apt['appointmentType']
                          .toString()
                          .replaceAll('_', ' ')
                          .toUpperCase(),
                      style: TextStyle(
                        color: Colors.green.shade700,
                        fontSize: 12,
                        fontWeight: FontWeight.w500,
                      ),
                    ),
                    if (apt['notes'] != null && apt['notes'].isNotEmpty) ...[
                      const SizedBox(height: 4),
                      Text(
                        apt['notes'],
                        style: TextStyle(
                          color: Colors.grey.shade700,
                          fontSize: 12,
                        ),
                      ),
                    ],
                  ],
                ),
              )),
        ],
      ),
    );
  }

  String _formatDate(String? dateStr) {
    if (dateStr == null) return 'Not provided';
    try {
      final date = DateTime.parse(dateStr);
      return '${date.day}/${date.month}/${date.year}';
    } catch (e) {
      return dateStr;
    }
  }

  String _formatDateTime(String? dateTimeStr) {
    if (dateTimeStr == null) return 'Not provided';
    try {
      final dateTime = DateTime.parse(dateTimeStr);
      return '${dateTime.day}/${dateTime.month}/${dateTime.year} at ${dateTime.hour.toString().padLeft(2, '0')}:${dateTime.minute.toString().padLeft(2, '0')}';
    } catch (e) {
      return dateTimeStr;
    }
  }

  String _getLanguageName(String? code) {
    switch (code) {
      case 'en':
        return 'English';
      case 'af':
        return 'Afrikaans';
      case 'zu':
        return 'Zulu';
      case 'xh':
        return 'Xhosa';
      default:
        return code ?? 'Not specified';
    }
  }
}
