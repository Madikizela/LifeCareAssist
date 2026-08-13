import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';
import 'patient_book_appointment_screen.dart';

class PatientAppointmentsScreen extends StatefulWidget {
  const PatientAppointmentsScreen({super.key});

  @override
  State<PatientAppointmentsScreen> createState() =>
      _PatientAppointmentsScreenState();
}

class _PatientAppointmentsScreenState extends State<PatientAppointmentsScreen>
    with SingleTickerProviderStateMixin {
  late TabController _tabController;
  List<dynamic> _upcoming = [];
  List<dynamic> _past = [];
  bool _isLoading = true;

  @override
  void initState() {
    super.initState();
    _tabController = TabController(length: 2, vsync: this);
    _load();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      final patientId = auth.currentUser?.patientId;
      if (patientId == null) {
        setState(() => _isLoading = false);
        return;
      }

      final all =
          await api.getPatientAppointments(patientId, token: auth.token);
      final allList = List<dynamic>.from(all);
      final now = DateTime.now();

      setState(() {
        _upcoming = allList.where((a) {
          final dt =
              DateTime.tryParse(a['scheduledDateTime'] ?? '') ?? DateTime(2000);
          return dt.isAfter(now) && a['status'] == 'scheduled';
        }).toList()
          ..sort((a, b) {
            final da = DateTime.tryParse(a['scheduledDateTime'] ?? '') ??
                DateTime(2000);
            final db = DateTime.tryParse(b['scheduledDateTime'] ?? '') ??
                DateTime(2000);
            return da.compareTo(db);
          });
        _past = allList.where((a) {
          final dt =
              DateTime.tryParse(a['scheduledDateTime'] ?? '') ?? DateTime(2000);
          return dt.isBefore(now) || a['status'] != 'scheduled';
        }).toList()
          ..sort((a, b) {
            final da = DateTime.tryParse(a['scheduledDateTime'] ?? '') ??
                DateTime(2000);
            final db = DateTime.tryParse(b['scheduledDateTime'] ?? '') ??
                DateTime(2000);
            return db.compareTo(da);
          });

        _isLoading = false;
      });
    } catch (_) {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _cancel(String id) async {
    final confirm = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Cancel Appointment'),
        content:
            const Text('Are you sure you want to cancel this appointment?'),
        actions: [
          TextButton(
              onPressed: () => Navigator.pop(context, false),
              child: const Text('No')),
          ElevatedButton(
            onPressed: () => Navigator.pop(context, true),
            style: ElevatedButton.styleFrom(
                backgroundColor: Colors.red, foregroundColor: Colors.white),
            child: const Text('Yes, Cancel'),
          ),
        ],
      ),
    );

    if (confirm != true) return;

    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      await api.cancelPatientAppointment(id, token: auth.token);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
            content: Text('Appointment cancelled'),
            backgroundColor: Colors.orange),
      );
      _load();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
            content: Text('Could not cancel: $e'), backgroundColor: Colors.red),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    return Column(
      children: [
        Container(
          color: const Color(0xFF16A34A),
          child: TabBar(
            controller: _tabController,
            labelColor: Colors.white,
            unselectedLabelColor: Colors.white60,
            indicatorColor: Colors.white,
            tabs: [
              Tab(text: 'Upcoming (${_upcoming.length})'),
              Tab(text: 'Past (${_past.length})'),
            ],
          ),
        ),
        Expanded(
          child: _isLoading
              ? const Center(
                  child: CircularProgressIndicator(color: Color(0xFF16A34A)))
              : TabBarView(
                  controller: _tabController,
                  children: [
                    _buildList(_upcoming, isUpcoming: true),
                    _buildList(_past, isUpcoming: false),
                  ],
                ),
        ),
      ],
    );
  }

  Widget _buildList(List<dynamic> items, {required bool isUpcoming}) {
    if (items.isEmpty) {
      return Center(
        child: Column(mainAxisAlignment: MainAxisAlignment.center, children: [
          const Text('📭', style: TextStyle(fontSize: 48)),
          const SizedBox(height: 12),
          Text(
            isUpcoming ? 'No upcoming appointments' : 'No past appointments',
            style: const TextStyle(fontSize: 16, color: Colors.grey),
          ),
          if (isUpcoming) ...[
            const SizedBox(height: 16),
            ElevatedButton.icon(
              icon: const Icon(Icons.add),
              label: const Text('Book Appointment'),
              style: ElevatedButton.styleFrom(
                backgroundColor: const Color(0xFF16A34A),
                foregroundColor: Colors.white,
                shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(10)),
              ),
              onPressed: () => Navigator.push(
                      context,
                      MaterialPageRoute(
                          builder: (_) => const PatientBookAppointmentScreen()))
                  .then((_) => _load()),
            ),
          ],
        ]),
      );
    }

    return RefreshIndicator(
      onRefresh: _load,
      color: const Color(0xFF16A34A),
      child: ListView.builder(
        padding: const EdgeInsets.all(16),
        itemCount: items.length,
        itemBuilder: (_, i) =>
            _appointmentCard(items[i], isUpcoming: isUpcoming),
      ),
    );
  }

  Widget _appointmentCard(Map<String, dynamic> appt,
      {required bool isUpcoming}) {
    final date =
        DateTime.tryParse(appt['scheduledDateTime'] ?? '') ?? DateTime.now();
    final daysUntil = date.difference(DateTime.now()).inDays;

    final statusColors = {
      'scheduled': Colors.green,
      'completed': Colors.blue,
      'missed': Colors.red,
      'cancelled': Colors.grey,
    };
    final statusIcons = {
      'scheduled': '📅',
      'completed': '✅',
      'missed': '❌',
      'cancelled': '🚫',
    };

    final status = appt['status'] ?? 'scheduled';
    final color = statusColors[status] ?? Colors.grey;

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      elevation: 1,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          Row(children: [
            // Date bubble
            Container(
              width: 52,
              padding: const EdgeInsets.all(8),
              decoration: BoxDecoration(
                color: color.withValues(alpha: 0.1),
                borderRadius: BorderRadius.circular(10),
              ),
              child: Column(children: [
                Text(
                  _month(date.month),
                  style: TextStyle(
                      fontSize: 11, color: color, fontWeight: FontWeight.w600),
                ),
                Text(
                  '${date.day}',
                  style: TextStyle(
                      fontSize: 22, fontWeight: FontWeight.bold, color: color),
                ),
              ]),
            ),
            const SizedBox(width: 14),
            Expanded(
                child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                  Text(
                    (appt['appointmentType'] ?? '')
                        .toString()
                        .replaceAll('_', ' ')
                        .toUpperCase(),
                    style: const TextStyle(
                        fontWeight: FontWeight.bold, fontSize: 14),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    '🏥 ${appt['clinicName'] ?? 'Clinic TBC'}',
                    style: const TextStyle(color: Colors.grey, fontSize: 12),
                  ),
                  Text(
                    '🕐 ${date.hour.toString().padLeft(2, '0')}:${date.minute.toString().padLeft(2, '0')}',
                    style: const TextStyle(color: Colors.grey, fontSize: 12),
                  ),
                ])),
            // Status badge
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
              decoration: BoxDecoration(
                color: color.withValues(alpha: 0.1),
                borderRadius: BorderRadius.circular(8),
              ),
              child: Text(
                '${statusIcons[status]} ${status.toUpperCase()}',
                style: TextStyle(
                    color: color, fontSize: 11, fontWeight: FontWeight.bold),
              ),
            ),
          ]),
          if (appt['notes'] != null &&
              (appt['notes'] as String).isNotEmpty) ...[
            const SizedBox(height: 10),
            Container(
              padding: const EdgeInsets.all(10),
              decoration: BoxDecoration(
                color: Colors.grey.shade50,
                borderRadius: BorderRadius.circular(8),
              ),
              child: Text('📝 ${appt['notes']}',
                  style: const TextStyle(fontSize: 12, color: Colors.grey)),
            ),
          ],
          if (isUpcoming && status == 'scheduled' && daysUntil > 0) ...[
            const SizedBox(height: 10),
            Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                decoration: BoxDecoration(
                  color: daysUntil == 0
                      ? Colors.orange.shade50
                      : Colors.green.shade50,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Text(
                  daysUntil == 0
                      ? 'Today'
                      : daysUntil == 1
                          ? 'Tomorrow'
                          : 'In $daysUntil days',
                  style: TextStyle(
                    color: daysUntil == 0 ? Colors.orange : Colors.green,
                    fontSize: 12,
                    fontWeight: FontWeight.w600,
                  ),
                ),
              ),
              TextButton.icon(
                icon: const Icon(Icons.cancel_outlined, size: 16),
                label: const Text('Cancel', style: TextStyle(fontSize: 12)),
                style: TextButton.styleFrom(foregroundColor: Colors.red),
                onPressed: () => _cancel(appt['id'].toString()),
              ),
            ]),
          ],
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
