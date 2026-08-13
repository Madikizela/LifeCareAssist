import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';

class PatientMedicationsScreen extends StatefulWidget {
  const PatientMedicationsScreen({super.key});

  @override
  State<PatientMedicationsScreen> createState() =>
      _PatientMedicationsScreenState();
}

class _PatientMedicationsScreenState extends State<PatientMedicationsScreen> {
  List<dynamic> _medications = [];
  Map<String, bool?> _todayLogs = {}; // medicationId -> taken?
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
      if (patientId == null) {
        setState(() => _isLoading = false);
        return;
      }

      final meds =
          await api.getPatientMedications(patientId, token: auth.token);
      final logs =
          await api.getTodayMedicationLogs(patientId, token: auth.token);

      final logMap = <String, bool?>{};
      for (final log in logs) {
        logMap[log['medicationId'].toString()] = log['wasTaken'] as bool?;
      }

      setState(() {
        _medications = meds.where((m) => m['isActive'] == true).toList();
        _todayLogs = logMap;
        _isLoading = false;
      });
    } catch (_) {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _logDose(String medicationId, bool taken) async {
    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      await api.logMedicationDose(medicationId, taken, token: auth.token);
      setState(() => _todayLogs[medicationId] = taken);

      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(
                taken ? '✅ Dose marked as taken!' : '❌ Dose marked as missed'),
            backgroundColor: taken ? const Color(0xFF16A34A) : Colors.orange,
            duration: const Duration(seconds: 2),
          ),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
              content: Text('Failed to log dose: $e'),
              backgroundColor: Colors.red),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoading) {
      return const Center(
          child: CircularProgressIndicator(color: Color(0xFF16A34A)));
    }

    if (_medications.isEmpty) {
      return const Center(
        child: Column(mainAxisAlignment: MainAxisAlignment.center, children: [
          Text('💊', style: TextStyle(fontSize: 56)),
          SizedBox(height: 16),
          Text('No active medications',
              style: TextStyle(
                  fontSize: 18,
                  fontWeight: FontWeight.bold,
                  color: Colors.grey)),
          SizedBox(height: 8),
          Text('Your prescriptions will appear here',
              style: TextStyle(color: Colors.grey)),
        ]),
      );
    }

    // Progress summary
    final taken = _todayLogs.values.where((v) => v == true).length;
    final total = _medications.length;
    final pct = total > 0 ? taken / total : 0.0;

    return RefreshIndicator(
      onRefresh: _load,
      color: const Color(0xFF16A34A),
      child: SingleChildScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        padding: const EdgeInsets.all(16),
        child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
          // Today's progress card
          Container(
            width: double.infinity,
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: pct == 1.0
                    ? [const Color(0xFF16A34A), const Color(0xFF0D9488)]
                    : pct >= 0.5
                        ? [Colors.orange.shade600, Colors.orange.shade400]
                        : [Colors.grey.shade700, Colors.grey.shade500],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
              borderRadius: BorderRadius.circular(16),
            ),
            child:
                Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
              const Text("Today's Progress",
                  style: TextStyle(color: Colors.white70, fontSize: 13)),
              const SizedBox(height: 4),
              Text('$taken / $total doses taken',
                  style: const TextStyle(
                      color: Colors.white,
                      fontSize: 22,
                      fontWeight: FontWeight.bold)),
              const SizedBox(height: 12),
              ClipRRect(
                borderRadius: BorderRadius.circular(6),
                child: LinearProgressIndicator(
                  value: pct,
                  backgroundColor: Colors.white.withValues(alpha: 0.3),
                  valueColor: const AlwaysStoppedAnimation<Color>(Colors.white),
                  minHeight: 8,
                ),
              ),
              const SizedBox(height: 6),
              Text('${(pct * 100).round()}% complete',
                  style: const TextStyle(color: Colors.white70, fontSize: 12)),
            ]),
          ),

          const SizedBox(height: 20),

          const Text('Your Medications',
              style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold)),
          const SizedBox(height: 12),

          ..._medications.map((med) {
            final id = med['id'].toString();
            final logged = _todayLogs.containsKey(id);
            final taken = _todayLogs[id] == true;

            Color borderColor = logged
                ? (taken ? const Color(0xFF16A34A) : Colors.red.shade400)
                : Colors.grey.shade200;

            return Card(
              margin: const EdgeInsets.only(bottom: 12),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(14),
                side: BorderSide(color: borderColor, width: 2),
              ),
              elevation: 1,
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(children: [
                        Expanded(
                            child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                              Row(children: [
                                Text(med['name'] ?? '',
                                    style: const TextStyle(
                                        fontSize: 16,
                                        fontWeight: FontWeight.bold)),
                                const SizedBox(width: 8),
                                if (logged)
                                  Container(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 8, vertical: 2),
                                    decoration: BoxDecoration(
                                      color: taken
                                          ? const Color(0xFFDCFCE7)
                                          : Colors.red.shade50,
                                      borderRadius: BorderRadius.circular(10),
                                    ),
                                    child: Text(
                                      taken ? '✅ Taken' : '❌ Missed',
                                      style: TextStyle(
                                        fontSize: 11,
                                        color: taken
                                            ? const Color(0xFF16A34A)
                                            : Colors.red,
                                        fontWeight: FontWeight.w600,
                                      ),
                                    ),
                                  )
                                else
                                  Container(
                                    padding: const EdgeInsets.symmetric(
                                        horizontal: 8, vertical: 2),
                                    decoration: BoxDecoration(
                                      color: Colors.blue.shade50,
                                      borderRadius: BorderRadius.circular(10),
                                    ),
                                    child: const Text('⏰ Due today',
                                        style: TextStyle(
                                            fontSize: 11,
                                            color: Colors.blue,
                                            fontWeight: FontWeight.w600)),
                                  ),
                              ]),
                              const SizedBox(height: 4),
                              Text(
                                '${med['dosage'] ?? ''} · ${(med['frequency'] ?? '').toString().replaceAll('_', ' ')}',
                                style: const TextStyle(
                                    color: Colors.grey, fontSize: 13),
                              ),
                              if ((med['instructions'] ?? '').isNotEmpty)
                                Padding(
                                  padding: const EdgeInsets.only(top: 2),
                                  child: Text('📋 ${med['instructions']}',
                                      style: const TextStyle(
                                          color: Colors.grey, fontSize: 12)),
                                ),
                            ])),
                      ]),

                      const SizedBox(height: 12),

                      // Log dose buttons
                      if (!taken)
                        Row(children: [
                          Expanded(
                            child: ElevatedButton.icon(
                              icon: const Icon(Icons.check, size: 16),
                              label: const Text('Mark Taken'),
                              style: ElevatedButton.styleFrom(
                                backgroundColor: const Color(0xFF16A34A),
                                foregroundColor: Colors.white,
                                padding:
                                    const EdgeInsets.symmetric(vertical: 10),
                                shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(10)),
                              ),
                              onPressed: () => _logDose(id, true),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: OutlinedButton.icon(
                              icon: const Icon(Icons.close, size: 16),
                              label: const Text('Missed'),
                              style: OutlinedButton.styleFrom(
                                foregroundColor: Colors.red,
                                side: const BorderSide(color: Colors.red),
                                padding:
                                    const EdgeInsets.symmetric(vertical: 10),
                                shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(10)),
                              ),
                              onPressed: () => _logDose(id, false),
                            ),
                          ),
                        ])
                      else
                        Row(
                            mainAxisAlignment: MainAxisAlignment.end,
                            children: [
                              TextButton(
                                onPressed: () => _logDose(id, !taken),
                                child: Text(
                                    taken ? 'Mark as Missed' : 'Mark as Taken',
                                    style: const TextStyle(
                                        fontSize: 12, color: Colors.blue)),
                              ),
                            ]),
                    ]),
              ),
            );
          }),
        ]),
      ),
    );
  }
}
