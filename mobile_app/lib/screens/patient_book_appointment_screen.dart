import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';

class PatientBookAppointmentScreen extends StatefulWidget {
  const PatientBookAppointmentScreen({super.key});

  @override
  State<PatientBookAppointmentScreen> createState() =>
      _PatientBookAppointmentScreenState();
}

class _PatientBookAppointmentScreenState
    extends State<PatientBookAppointmentScreen> {
  final _formKey = GlobalKey<FormState>();

  List<dynamic> _clinics = [];
  String? _selectedClinicId;
  String _appointmentType = 'checkup';
  DateTime _selectedDate = DateTime.now().add(const Duration(days: 1));
  TimeOfDay _selectedTime = const TimeOfDay(hour: 9, minute: 0);
  final _notesCtrl = TextEditingController();
  bool _isLoading = false;
  bool _loadingClinics = true;
  String? _errorMessage;

  static const _appointmentTypes = [
    ('checkup', '🩺 General Check-up'),
    ('chronic', '💊 Chronic Condition Follow-up'),
    ('medication_refill', '📋 Medication Refill'),
    ('vaccination', '💉 Vaccination'),
    ('maternal', '🤰 Maternal Health'),
    ('child_health', '👶 Child Health'),
    ('mental_health', '🧠 Mental Health'),
    ('other', '📌 Other'),
  ];

  @override
  void initState() {
    super.initState();
    _loadClinics();
  }

  @override
  void dispose() {
    _notesCtrl.dispose();
    super.dispose();
  }

  Future<void> _loadClinics() async {
    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      final clinics = await api.getClinics(token: auth.token);
      setState(() {
        _clinics = clinics;
        // Pre-select patient's clinic if available
        final patientClinicId = auth.currentUser?.clinicId;
        if (patientClinicId != null) {
          _selectedClinicId = patientClinicId;
        }
        _loadingClinics = false;
      });
    } catch (_) {
      setState(() => _loadingClinics = false);
    }
  }

  Future<void> _pickDate() async {
    final picked = await showDatePicker(
      context: context,
      initialDate: _selectedDate,
      firstDate: DateTime.now().add(const Duration(hours: 1)),
      lastDate: DateTime.now().add(const Duration(days: 90)),
      builder: (context, child) => Theme(
        data: Theme.of(context).copyWith(
          colorScheme: const ColorScheme.light(primary: Color(0xFF16A34A)),
        ),
        child: child!,
      ),
    );
    if (picked != null) setState(() => _selectedDate = picked);
  }

  Future<void> _pickTime() async {
    final picked = await showTimePicker(
      context: context,
      initialTime: _selectedTime,
      builder: (context, child) => Theme(
        data: Theme.of(context).copyWith(
          colorScheme: const ColorScheme.light(primary: Color(0xFF16A34A)),
        ),
        child: child!,
      ),
    );
    if (picked != null) setState(() => _selectedTime = picked);
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedClinicId == null) {
      setState(() => _errorMessage = 'Please select a clinic');
      return;
    }

    final scheduledDateTime = DateTime(
      _selectedDate.year,
      _selectedDate.month,
      _selectedDate.day,
      _selectedTime.hour,
      _selectedTime.minute,
    );

    if (scheduledDateTime
        .isBefore(DateTime.now().add(const Duration(hours: 1)))) {
      setState(() =>
          _errorMessage = 'Please select a time at least 1 hour from now');
      return;
    }

    setState(() {
      _isLoading = true;
      _errorMessage = null;
    });

    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();

      await api.bookPatientAppointment({
        'patientId': auth.currentUser?.patientId,
        'clinicId': _selectedClinicId,
        'scheduledDateTime': scheduledDateTime.toUtc().toIso8601String(),
        'appointmentType': _appointmentType,
        'notes': _notesCtrl.text.trim(),
      }, token: auth.token);

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('✅ Appointment booked successfully!'),
            backgroundColor: Color(0xFF16A34A),
          ),
        );
        Navigator.pop(context, true);
      }
    } catch (e) {
      setState(() {
        _isLoading = false;
        _errorMessage = e.toString().replaceAll('Exception: ', '');
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF16A34A),
        foregroundColor: Colors.white,
        title: const Text('Book Appointment'),
        elevation: 0,
      ),
      body: _loadingClinics
          ? const Center(
              child: CircularProgressIndicator(color: Color(0xFF16A34A)))
          : Form(
              key: _formKey,
              child: SingleChildScrollView(
                padding: const EdgeInsets.all(16),
                child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      if (_errorMessage != null)
                        Container(
                          width: double.infinity,
                          margin: const EdgeInsets.only(bottom: 16),
                          padding: const EdgeInsets.all(12),
                          decoration: BoxDecoration(
                            color: Colors.red.shade50,
                            border: Border(
                                left: BorderSide(
                                    color: Colors.red.shade400, width: 4)),
                            borderRadius: BorderRadius.circular(8),
                          ),
                          child: Text(_errorMessage!,
                              style: TextStyle(color: Colors.red.shade700)),
                        ),

                      // Clinic selection
                      _section('🏥 Select Clinic'),
                      const SizedBox(height: 8),
                      if (_clinics.isEmpty)
                        const Text('No clinics available',
                            style: TextStyle(color: Colors.grey))
                      else
                        ..._clinics.map((c) {
                          final id = c['id'].toString();
                          final selected = _selectedClinicId == id;
                          return GestureDetector(
                            onTap: () => setState(() => _selectedClinicId = id),
                            child: AnimatedContainer(
                              duration: const Duration(milliseconds: 150),
                              margin: const EdgeInsets.only(bottom: 8),
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 4, vertical: 2),
                              decoration: BoxDecoration(
                                color: selected
                                    ? const Color(0xFFDCFCE7)
                                    : Colors.white,
                                borderRadius: BorderRadius.circular(12),
                                border: Border.all(
                                  color: selected
                                      ? const Color(0xFF16A34A)
                                      : Colors.grey.shade200,
                                  width: selected ? 2 : 1,
                                ),
                              ),
                              child: RadioListTile<String>(
                                value: id,
                                groupValue: _selectedClinicId,
                                onChanged: (v) =>
                                    setState(() => _selectedClinicId = v),
                                activeColor: const Color(0xFF16A34A),
                                contentPadding: EdgeInsets.zero,
                                title: Text(c['name'] ?? '',
                                    style: const TextStyle(
                                        fontWeight: FontWeight.bold,
                                        fontSize: 14)),
                                subtitle: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(c['address'] ?? '',
                                        style: const TextStyle(
                                            fontSize: 12, color: Colors.grey)),
                                    if ((c['operatingHours'] ?? '').isNotEmpty)
                                      Text('🕐 ${c['operatingHours']}',
                                          style: const TextStyle(
                                              fontSize: 11,
                                              color: Colors.grey)),
                                  ],
                                ),
                              ),
                            ),
                          );
                        }),

                      const SizedBox(height: 20),

                      // Appointment type
                      _section('🩺 Appointment Type'),
                      const SizedBox(height: 8),
                      Wrap(
                        spacing: 8,
                        runSpacing: 8,
                        children: _appointmentTypes.map((t) {
                          final selected = _appointmentType == t.$1;
                          return GestureDetector(
                            onTap: () =>
                                setState(() => _appointmentType = t.$1),
                            child: Container(
                              padding: const EdgeInsets.symmetric(
                                  horizontal: 12, vertical: 8),
                              decoration: BoxDecoration(
                                color: selected
                                    ? const Color(0xFFDCFCE7)
                                    : Colors.white,
                                borderRadius: BorderRadius.circular(20),
                                border: Border.all(
                                  color: selected
                                      ? const Color(0xFF16A34A)
                                      : Colors.grey.shade300,
                                  width: selected ? 2 : 1,
                                ),
                              ),
                              child: Text(t.$2,
                                  style: TextStyle(
                                    fontSize: 13,
                                    color: selected
                                        ? const Color(0xFF16A34A)
                                        : Colors.grey.shade700,
                                    fontWeight: selected
                                        ? FontWeight.bold
                                        : FontWeight.normal,
                                  )),
                            ),
                          );
                        }).toList(),
                      ),

                      const SizedBox(height: 20),

                      // Date & Time
                      _section('📆 Date & Time'),
                      const SizedBox(height: 8),
                      Row(children: [
                        Expanded(
                          child: GestureDetector(
                            onTap: _pickDate,
                            child: Container(
                              padding: const EdgeInsets.all(14),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                border: Border.all(color: Colors.grey.shade300),
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: Row(children: [
                                const Icon(Icons.calendar_today,
                                    size: 18, color: Color(0xFF16A34A)),
                                const SizedBox(width: 8),
                                Text(
                                  '${_selectedDate.day}/${_selectedDate.month}/${_selectedDate.year}',
                                  style: const TextStyle(fontSize: 15),
                                ),
                              ]),
                            ),
                          ),
                        ),
                        const SizedBox(width: 12),
                        Expanded(
                          child: GestureDetector(
                            onTap: _pickTime,
                            child: Container(
                              padding: const EdgeInsets.all(14),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                border: Border.all(color: Colors.grey.shade300),
                                borderRadius: BorderRadius.circular(10),
                              ),
                              child: Row(children: [
                                const Icon(Icons.access_time,
                                    size: 18, color: Color(0xFF16A34A)),
                                const SizedBox(width: 8),
                                Text(
                                  '${_selectedTime.hour.toString().padLeft(2, '0')}:${_selectedTime.minute.toString().padLeft(2, '0')}',
                                  style: const TextStyle(fontSize: 15),
                                ),
                              ]),
                            ),
                          ),
                        ),
                      ]),

                      const SizedBox(height: 20),

                      // Notes
                      _section('📝 Notes (optional)'),
                      const SizedBox(height: 8),
                      TextFormField(
                        controller: _notesCtrl,
                        maxLines: 3,
                        decoration: InputDecoration(
                          hintText:
                              'Describe your symptoms or reason for visit...',
                          border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(10)),
                          filled: true,
                          fillColor: Colors.white,
                        ),
                      ),

                      const SizedBox(height: 28),

                      SizedBox(
                        width: double.infinity,
                        height: 52,
                        child: ElevatedButton(
                          onPressed: _isLoading ? null : _submit,
                          style: ElevatedButton.styleFrom(
                            backgroundColor: const Color(0xFF16A34A),
                            foregroundColor: Colors.white,
                            shape: RoundedRectangleBorder(
                                borderRadius: BorderRadius.circular(14)),
                          ),
                          child: _isLoading
                              ? const SizedBox(
                                  width: 20,
                                  height: 20,
                                  child: CircularProgressIndicator(
                                      strokeWidth: 2, color: Colors.white))
                              : const Text('Confirm Booking',
                                  style: TextStyle(
                                      fontSize: 16,
                                      fontWeight: FontWeight.bold)),
                        ),
                      ),
                      const SizedBox(height: 24),
                    ]),
              ),
            ),
    );
  }

  Widget _section(String title) => Text(title,
      style: const TextStyle(fontSize: 15, fontWeight: FontWeight.bold));
}
