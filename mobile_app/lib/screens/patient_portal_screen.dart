import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';
import 'patient_book_appointment_screen.dart';
import 'patient_medications_screen.dart';
import 'patient_appointments_screen.dart';
import 'patient_profile_screen.dart';
import 'guest_screen.dart';

class PatientPortalScreen extends StatefulWidget {
  const PatientPortalScreen({super.key});

  @override
  State<PatientPortalScreen> createState() => _PatientPortalScreenState();
}

class _PatientPortalScreenState extends State<PatientPortalScreen> {
  int _selectedIndex = 0;

  final _tabs = const [
    _DashboardTab(),
    PatientAppointmentsScreen(),
    PatientMedicationsScreen(),
    PatientProfileScreen(),
  ];

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthService>();
    final firstName = auth.currentUser?.firstName ?? 'Patient';

    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF16A34A),
        foregroundColor: Colors.white,
        elevation: 0,
        title: Row(children: [
          const Text('🏥 ', style: TextStyle(fontSize: 20)),
          Text('Hello, $firstName',
              style: const TextStyle(fontWeight: FontWeight.bold)),
        ]),
        actions: [
          IconButton(
            icon: const Icon(Icons.emergency, color: Colors.white),
            tooltip: 'Emergency',
            onPressed: () => _callEmergency(context),
          ),
          PopupMenuButton<String>(
            icon: CircleAvatar(
              backgroundColor: Colors.white.withValues(alpha: 0.2),
              child: Text(
                firstName.isNotEmpty ? firstName[0].toUpperCase() : 'P',
                style: const TextStyle(
                    color: Colors.white, fontWeight: FontWeight.bold),
              ),
            ),
            onSelected: (v) async {
              if (v == 'logout') {
                final confirm = await showDialog<bool>(
                  context: context,
                  builder: (_) => AlertDialog(
                    title: const Text('Logout'),
                    content: const Text('Are you sure you want to logout?'),
                    actions: [
                      TextButton(
                          onPressed: () => Navigator.pop(context, false),
                          child: const Text('Cancel')),
                      ElevatedButton(
                        onPressed: () => Navigator.pop(context, true),
                        style: ElevatedButton.styleFrom(
                            backgroundColor: Colors.red,
                            foregroundColor: Colors.white),
                        child: const Text('Logout'),
                      ),
                    ],
                  ),
                );
                if (confirm == true && context.mounted) {
                  await context.read<AuthService>().logout();
                  if (context.mounted) {
                    Navigator.pushAndRemoveUntil(
                      context,
                      MaterialPageRoute(builder: (_) => const GuestScreen()),
                      (route) => false,
                    );
                  }
                }
              }
            },
            itemBuilder: (_) => [
              PopupMenuItem(
                enabled: false,
                child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(auth.currentUser?.fullName ?? '',
                          style: const TextStyle(fontWeight: FontWeight.bold)),
                      const Text('Patient Account',
                          style: TextStyle(color: Colors.grey, fontSize: 12)),
                    ]),
              ),
              const PopupMenuDivider(),
              const PopupMenuItem(
                  value: 'logout',
                  child: Row(children: [
                    Icon(Icons.logout, size: 18),
                    SizedBox(width: 8),
                    Text('Logout'),
                  ])),
            ],
          ),
        ],
      ),
      body: _tabs[_selectedIndex],
      bottomNavigationBar: BottomNavigationBar(
        currentIndex: _selectedIndex,
        onTap: (i) => setState(() => _selectedIndex = i),
        type: BottomNavigationBarType.fixed,
        selectedItemColor: const Color(0xFF16A34A),
        unselectedItemColor: Colors.grey,
        items: const [
          BottomNavigationBarItem(
              icon: Icon(Icons.home_outlined),
              activeIcon: Icon(Icons.home),
              label: 'Home'),
          BottomNavigationBarItem(
              icon: Icon(Icons.calendar_today_outlined),
              activeIcon: Icon(Icons.calendar_today),
              label: 'Appointments'),
          BottomNavigationBarItem(
              icon: Icon(Icons.medication_outlined),
              activeIcon: Icon(Icons.medication),
              label: 'Medications'),
          BottomNavigationBarItem(
              icon: Icon(Icons.person_outline),
              activeIcon: Icon(Icons.person),
              label: 'Profile'),
        ],
      ),
      floatingActionButton: _selectedIndex == 1
          ? FloatingActionButton.extended(
              backgroundColor: const Color(0xFF16A34A),
              foregroundColor: Colors.white,
              icon: const Icon(Icons.add),
              label: const Text('Book'),
              onPressed: () => Navigator.push(
                  context,
                  MaterialPageRoute(
                      builder: (_) => const PatientBookAppointmentScreen())),
            )
          : null,
    );
  }

  void _callEmergency(BuildContext context) {
    showModalBottomSheet(
      context: context,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (_) => Container(
        padding: const EdgeInsets.all(24),
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          const Text('🚨', style: TextStyle(fontSize: 48)),
          const SizedBox(height: 12),
          const Text('Emergency Services',
              style: TextStyle(fontSize: 20, fontWeight: FontWeight.bold)),
          const SizedBox(height: 8),
          const Text('Choose an option below',
              style: TextStyle(color: Colors.grey)),
          const SizedBox(height: 24),
          SizedBox(
            width: double.infinity,
            child: ElevatedButton.icon(
              icon: const Icon(Icons.call),
              label: const Text('Call Ambulance (10177)'),
              style: ElevatedButton.styleFrom(
                backgroundColor: Colors.red,
                foregroundColor: Colors.white,
                padding: const EdgeInsets.symmetric(vertical: 14),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12)),
              ),
              onPressed: () {
                Navigator.pop(context);
                ScaffoldMessenger.of(context).showSnackBar(
                  const SnackBar(
                      content: Text('Calling 10177...'),
                      backgroundColor: Colors.red),
                );
              },
            ),
          ),
          const SizedBox(height: 12),
          SizedBox(
            width: double.infinity,
            child: OutlinedButton.icon(
              icon: const Icon(Icons.local_hospital),
              label: const Text('Log Emergency in System'),
              style: OutlinedButton.styleFrom(
                foregroundColor: Colors.red,
                side: const BorderSide(color: Colors.red),
                padding: const EdgeInsets.symmetric(vertical: 14),
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(12)),
              ),
              onPressed: () {
                Navigator.pop(context);
                // Navigate to emergency form
              },
            ),
          ),
        ]),
      ),
    );
  }
}

// ─── Dashboard Tab ───────────────────────────────────────────────────────────

class _DashboardTab extends StatefulWidget {
  const _DashboardTab();

  @override
  State<_DashboardTab> createState() => _DashboardTabState();
}

class _DashboardTabState extends State<_DashboardTab> {
  Map<String, dynamic> _patientData = {};
  List<dynamic> _upcomingAppointments = [];
  List<dynamic> _medications = [];
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      final patientId = auth.currentUser?.patientId;

      if (patientId != null) {
        final data = await api.getPatientById(patientId, token: auth.token);
        final appts =
            await api.getPatientAppointments(patientId, token: auth.token);
        final meds =
            await api.getPatientMedications(patientId, token: auth.token);

        setState(() {
          _patientData = data;
          _upcomingAppointments =
              appts.where((a) => a['status'] == 'scheduled').take(3).toList();
          _medications =
              meds.where((m) => m['isActive'] == true).take(3).toList();
          _isLoading = false;
        });
      } else {
        setState(() => _isLoading = false);
      }
    } catch (_) {
      setState(() => _isLoading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = context.watch<AuthService>();

    return RefreshIndicator(
      onRefresh: _load,
      color: const Color(0xFF16A34A),
      child: SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          // Welcome banner
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              gradient: const LinearGradient(
                colors: [Color(0xFF16A34A), Color(0xFF0D9488)],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
              borderRadius: BorderRadius.circular(16),
            ),
            child:
                Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              Text('Welcome back,',
                  style: TextStyle(
                      color: Colors.white.withValues(alpha: 0.85),
                      fontSize: 14)),
              Text(auth.currentUser?.fullName ?? 'Patient',
                  style: const TextStyle(
                      color: Colors.white,
                      fontSize: 22,
                      fontWeight: FontWeight.bold)),
              const SizedBox(height: 12),
              ElevatedButton.icon(
                icon: const Icon(Icons.add, size: 18),
                label: const Text('Book Appointment'),
                style: ElevatedButton.styleFrom(
                  backgroundColor: Colors.white,
                  foregroundColor: const Color(0xFF16A34A),
                  padding:
                      const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
                  shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(10)),
                ),
                onPressed: () => Navigator.push(
                    context,
                    MaterialPageRoute(
                        builder: (_) => const PatientBookAppointmentScreen())),
              ),
            ]),
          ),

          const SizedBox(height: 20),

          if (_isLoading)
            const Center(
                child: Padding(
              padding: EdgeInsets.all(32),
              child: CircularProgressIndicator(color: Color(0xFF16A34A)),
            ))
          else ...[
            // Stats row
            Row(children: [
              _statCard('Upcoming', _upcomingAppointments.length.toString(),
                  Icons.calendar_today, Colors.blue),
              const SizedBox(width: 12),
              _statCard('Medications', _medications.length.toString(),
                  Icons.medication, Colors.purple),
              const SizedBox(width: 12),
              _statCard(
                  'Conditions',
                  (_patientData['chronicConditions'] as List? ?? [])
                      .length
                      .toString(),
                  Icons.monitor_heart,
                  Colors.orange),
            ]),

            const SizedBox(height: 24),

            // Upcoming Appointments
            _sectionHeader('📅 Upcoming Appointments', onTap: () {
              // Switch to appointments tab
            }),
            const SizedBox(height: 12),
            if (_upcomingAppointments.isEmpty)
              _emptyCard('No upcoming appointments',
                  'Tap + Book to schedule one', Icons.calendar_today)
            else
              ..._upcomingAppointments.map((a) => _appointmentCard(a)),

            const SizedBox(height: 24),

            // Medications
            _sectionHeader('💊 Active Medications', onTap: null),
            const SizedBox(height: 12),
            if (_medications.isEmpty)
              _emptyCard('No active medications',
                  'Your prescriptions appear here', Icons.medication)
            else
              ..._medications.map((m) => _medicationCard(m)),

            const SizedBox(height: 24),

            // Quick Actions
            _sectionHeader('⚡ Quick Actions', onTap: null),
            const SizedBox(height: 12),
            GridView.count(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              crossAxisCount: 2,
              crossAxisSpacing: 12,
              mainAxisSpacing: 12,
              childAspectRatio: 2.5,
              children: [
                _quickAction(
                    'Book Appointment',
                    Icons.event_available,
                    Colors.green,
                    () => Navigator.push(
                        context,
                        MaterialPageRoute(
                            builder: (_) =>
                                const PatientBookAppointmentScreen()))),
                _quickAction(
                    'My Medications', Icons.medication, Colors.purple, () {}),
                _quickAction(
                    'Find Clinic', Icons.local_hospital, Colors.blue, () {}),
                _quickAction('Emergency', Icons.emergency, Colors.red,
                    () => _callEmergency(context)),
              ],
            ),

            const SizedBox(height: 32),
          ],
        ]),
      ),
    );
  }

  void _callEmergency(BuildContext context) {
    showModalBottomSheet(
      context: context,
      shape: const RoundedRectangleBorder(
          borderRadius: BorderRadius.vertical(top: Radius.circular(20))),
      builder: (_) => Padding(
        padding: const EdgeInsets.all(24),
        child: Column(mainAxisSize: MainAxisSize.min, children: [
          const Text('🚨', style: TextStyle(fontSize: 48)),
          const Text('Emergency',
              style: TextStyle(fontSize: 22, fontWeight: FontWeight.bold)),
          const SizedBox(height: 20),
          SizedBox(
              width: double.infinity,
              child: ElevatedButton.icon(
                icon: const Icon(Icons.call),
                label: const Text('Call 10177 (Ambulance)'),
                style: ElevatedButton.styleFrom(
                  backgroundColor: Colors.red,
                  foregroundColor: Colors.white,
                  padding: const EdgeInsets.symmetric(vertical: 14),
                  shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(12)),
                ),
                onPressed: () => Navigator.pop(context),
              )),
        ]),
      ),
    );
  }

  Widget _statCard(String label, String value, IconData icon, Color color) {
    return Expanded(
      child: Container(
        padding: const EdgeInsets.all(12),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(12),
          boxShadow: [
            BoxShadow(color: Colors.grey.withValues(alpha: 0.08), blurRadius: 8)
          ],
        ),
        child: Column(children: [
          Icon(icon, color: color, size: 22),
          const SizedBox(height: 4),
          Text(value,
              style: TextStyle(
                  fontSize: 20, fontWeight: FontWeight.bold, color: color)),
          Text(label,
              style: const TextStyle(fontSize: 11, color: Colors.grey),
              textAlign: TextAlign.center),
        ]),
      ),
    );
  }

  Widget _sectionHeader(String title, {VoidCallback? onTap}) {
    return Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [
      Text(title,
          style: const TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
      if (onTap != null)
        GestureDetector(
          onTap: onTap,
          child: const Text('View all',
              style: TextStyle(color: Color(0xFF16A34A), fontSize: 13)),
        ),
    ]);
  }

  Widget _emptyCard(String title, String subtitle, IconData icon) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(20),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        boxShadow: [
          BoxShadow(color: Colors.grey.withValues(alpha: 0.08), blurRadius: 8)
        ],
      ),
      child: Column(children: [
        Icon(icon, size: 40, color: Colors.grey.shade300),
        const SizedBox(height: 8),
        Text(title,
            style: const TextStyle(
                fontWeight: FontWeight.w600, color: Colors.grey)),
        Text(subtitle,
            style: const TextStyle(fontSize: 12, color: Colors.grey)),
      ]),
    );
  }

  Widget _appointmentCard(Map<String, dynamic> appt) {
    final date =
        DateTime.tryParse(appt['scheduledDateTime'] ?? '') ?? DateTime.now();
    final daysUntil = date.difference(DateTime.now()).inDays;
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        border: Border(
            left: BorderSide(
                color: daysUntil == 0 ? Colors.orange : const Color(0xFF16A34A),
                width: 4)),
        boxShadow: [
          BoxShadow(color: Colors.grey.withValues(alpha: 0.08), blurRadius: 8)
        ],
      ),
      child: Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [
        Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Text(
              (appt['appointmentType'] ?? '')
                  .toString()
                  .replaceAll('_', ' ')
                  .toUpperCase(),
              style:
                  const TextStyle(fontWeight: FontWeight.bold, fontSize: 13)),
          const SizedBox(height: 2),
          Text(appt['clinicName'] ?? 'Clinic TBC',
              style: const TextStyle(color: Colors.grey, fontSize: 12)),
        ]),
        Column(crossAxisAlignment: CrossAxisAlignment.end, children: [
          Text('${date.day} ${_month(date.month)}',
              style: const TextStyle(
                  fontWeight: FontWeight.bold, color: Color(0xFF16A34A))),
          Text(
              '${date.hour.toString().padLeft(2, '0')}:${date.minute.toString().padLeft(2, '0')}',
              style: const TextStyle(color: Colors.grey, fontSize: 12)),
          if (daysUntil == 0)
            const Text('Today',
                style: TextStyle(
                    color: Colors.orange,
                    fontSize: 11,
                    fontWeight: FontWeight.w600))
          else if (daysUntil == 1)
            const Text('Tomorrow',
                style: TextStyle(color: Colors.blue, fontSize: 11))
          else
            Text('In $daysUntil days',
                style: const TextStyle(color: Colors.grey, fontSize: 11)),
        ]),
      ]),
    );
  }

  Widget _medicationCard(Map<String, dynamic> med) {
    return Container(
      margin: const EdgeInsets.only(bottom: 8),
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        border: const Border(left: BorderSide(color: Colors.purple, width: 4)),
        boxShadow: [
          BoxShadow(color: Colors.grey.withValues(alpha: 0.08), blurRadius: 8)
        ],
      ),
      child: Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [
        Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Text(med['name'] ?? '',
              style: const TextStyle(fontWeight: FontWeight.bold)),
          Text(
              '${med['dosage'] ?? ''} · ${(med['frequency'] ?? '').toString().replaceAll('_', ' ')}',
              style: const TextStyle(color: Colors.grey, fontSize: 12)),
        ]),
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
          decoration: BoxDecoration(
            color: Colors.purple.withValues(alpha: 0.1),
            borderRadius: BorderRadius.circular(8),
          ),
          child: const Text('Active',
              style: TextStyle(
                  color: Colors.purple,
                  fontSize: 12,
                  fontWeight: FontWeight.w600)),
        ),
      ]),
    );
  }

  Widget _quickAction(
      String label, IconData icon, Color color, VoidCallback onTap) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(12),
      child: Container(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
        decoration: BoxDecoration(
          color: color.withValues(alpha: 0.08),
          borderRadius: BorderRadius.circular(12),
          border: Border.all(color: color.withValues(alpha: 0.2)),
        ),
        child: Row(children: [
          Icon(icon, color: color, size: 20),
          const SizedBox(width: 8),
          Expanded(
              child: Text(label,
                  style: TextStyle(
                      color: color,
                      fontWeight: FontWeight.w600,
                      fontSize: 13))),
        ]),
      ),
    );
  }

  String _month(int m) {
    const months = [
      'Jan',
      'Feb',
      'Mar',
      'Apr',
      'May',
      'Jun',
      'Jul',
      'Aug',
      'Sep',
      'Oct',
      'Nov',
      'Dec'
    ];
    return months[m - 1];
  }
}
