import 'package:flutter/material.dart';
import 'package:provider/provider.dart';
import '../services/auth_service.dart';
import '../services/api_service.dart';

class PatientProfileScreen extends StatefulWidget {
  const PatientProfileScreen({super.key});

  @override
  State<PatientProfileScreen> createState() => _PatientProfileScreenState();
}

class _PatientProfileScreenState extends State<PatientProfileScreen> {
  Map<String, dynamic> _profile = {};
  bool _isLoading = true;
  bool _isEditing = false;
  bool _isSaving = false;

  final _phoneCtrl = TextEditingController();
  final _altPhoneCtrl = TextEditingController();
  final _addressCtrl = TextEditingController();
  final _emergencyNameCtrl = TextEditingController();
  final _emergencyPhoneCtrl = TextEditingController();
  String _language = 'en';

  static const _languages = {
    'en': 'English',
    'zu': 'isiZulu',
    'xh': 'isiXhosa',
    'st': 'Sesotho',
    'tn': 'Setswana',
  };

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _phoneCtrl.dispose();
    _altPhoneCtrl.dispose();
    _addressCtrl.dispose();
    _emergencyNameCtrl.dispose();
    _emergencyPhoneCtrl.dispose();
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

      final data = await api.getPatientById(patientId, token: auth.token);
      setState(() {
        _profile = data;
        _phoneCtrl.text = data['phoneNumber'] ?? '';
        _altPhoneCtrl.text = data['alternativePhoneNumber'] ?? '';
        _addressCtrl.text = data['homeAddress'] ?? '';
        _emergencyNameCtrl.text = data['emergencyContactName'] ?? '';
        _emergencyPhoneCtrl.text = data['emergencyContactPhone'] ?? '';
        _language = data['preferredLanguage'] ?? 'en';
        _isLoading = false;
      });
    } catch (_) {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _save() async {
    setState(() => _isSaving = true);
    try {
      final api = context.read<ApiService>();
      final auth = context.read<AuthService>();
      final patientId = auth.currentUser?.patientId;
      if (patientId == null) return;

      await api.updatePatientProfile(
          patientId,
          {
            'phoneNumber': _phoneCtrl.text.trim(),
            'alternativePhoneNumber': _altPhoneCtrl.text.trim(),
            'homeAddress': _addressCtrl.text.trim(),
            'preferredLanguage': _language,
            'emergencyContactName': _emergencyNameCtrl.text.trim(),
            'emergencyContactPhone': _emergencyPhoneCtrl.text.trim(),
          },
          token: auth.token);

      setState(() {
        _isSaving = false;
        _isEditing = false;
      });
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
              content: Text('✅ Profile updated'),
              backgroundColor: Color(0xFF16A34A)),
        );
      }
    } catch (e) {
      setState(() => _isSaving = false);
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
              content: Text('Failed to save: $e'), backgroundColor: Colors.red),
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

    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        // Avatar + name
        Center(
            child: Column(children: [
          CircleAvatar(
            radius: 40,
            backgroundColor: const Color(0xFF16A34A),
            child: Text(
              (_profile['firstName'] ?? 'P')
                  .toString()
                  .substring(0, 1)
                  .toUpperCase(),
              style: const TextStyle(
                  fontSize: 36,
                  color: Colors.white,
                  fontWeight: FontWeight.bold),
            ),
          ),
          const SizedBox(height: 12),
          Text(
            '${_profile['firstName'] ?? ''} ${_profile['lastName'] ?? ''}',
            style: const TextStyle(fontSize: 20, fontWeight: FontWeight.bold),
          ),
          const SizedBox(height: 4),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
            decoration: BoxDecoration(
              color: const Color(0xFFDCFCE7),
              borderRadius: BorderRadius.circular(20),
            ),
            child: const Text('Patient Account',
                style: TextStyle(
                    color: Color(0xFF16A34A),
                    fontSize: 12,
                    fontWeight: FontWeight.w600)),
          ),
        ])),

        const SizedBox(height: 24),

        // Read-only medical info
        _card('🩺 Medical Information', [
          _row('ID Number', _profile['idNumber'] ?? '—'),
          _row('Date of Birth', _formatDate(_profile['dateOfBirth'])),
          _row('Blood Type', _profile['bloodType'] ?? 'Not recorded'),
          if ((_profile['chronicConditions'] as List? ?? []).isNotEmpty)
            _chips(
                'Chronic Conditions',
                (_profile['chronicConditions'] as List).cast<String>(),
                Colors.orange),
          if ((_profile['allergies'] as List? ?? []).isNotEmpty)
            _chips('Allergies', (_profile['allergies'] as List).cast<String>(),
                Colors.red),
        ]),

        const SizedBox(height: 16),

        // Editable contact info
        _card('📞 Contact Details', [
          if (!_isEditing) ...[
            _row('Phone', _profile['phoneNumber'] ?? '—'),
            _row('Alt Phone', _profile['alternativePhoneNumber'] ?? '—'),
            _row('Address', _profile['homeAddress'] ?? '—'),
            _row('Language',
                _languages[_profile['preferredLanguage']] ?? 'English'),
            const SizedBox(height: 8),
            SizedBox(
              width: double.infinity,
              child: OutlinedButton.icon(
                icon: const Icon(Icons.edit, size: 16),
                label: const Text('Edit Contact Info'),
                style: OutlinedButton.styleFrom(
                  foregroundColor: const Color(0xFF16A34A),
                  side: const BorderSide(color: Color(0xFF16A34A)),
                  shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(10)),
                ),
                onPressed: () => setState(() => _isEditing = true),
              ),
            ),
          ] else ...[
            _editField('Phone Number', _phoneCtrl,
                keyboardType: TextInputType.phone),
            const SizedBox(height: 10),
            _editField('Alternative Phone', _altPhoneCtrl,
                keyboardType: TextInputType.phone),
            const SizedBox(height: 10),
            _editField('Home Address', _addressCtrl, maxLines: 2),
            const SizedBox(height: 10),
            DropdownButtonFormField<String>(
              initialValue: _language,
              decoration: InputDecoration(
                labelText: 'Preferred Language',
                border:
                    OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
                contentPadding:
                    const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
              ),
              items: _languages.entries
                  .map((e) =>
                      DropdownMenuItem(value: e.key, child: Text(e.value)))
                  .toList(),
              onChanged: (v) => setState(() => _language = v!),
            ),
            const SizedBox(height: 14),
            Row(children: [
              Expanded(
                child: OutlinedButton(
                  onPressed: () => setState(() => _isEditing = false),
                  style: OutlinedButton.styleFrom(
                    foregroundColor: Colors.grey,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(10)),
                  ),
                  child: const Text('Cancel'),
                ),
              ),
              const SizedBox(width: 10),
              Expanded(
                child: ElevatedButton(
                  onPressed: _isSaving ? null : _save,
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF16A34A),
                    foregroundColor: Colors.white,
                    shape: RoundedRectangleBorder(
                        borderRadius: BorderRadius.circular(10)),
                  ),
                  child: _isSaving
                      ? const SizedBox(
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(
                              strokeWidth: 2, color: Colors.white))
                      : const Text('Save'),
                ),
              ),
            ]),
          ],
        ]),

        const SizedBox(height: 16),

        // Emergency contact
        _card('🚨 Emergency Contact', [
          if (!_isEditing) ...[
            _row('Name', _profile['emergencyContactName'] ?? '—'),
            _row('Phone', _profile['emergencyContactPhone'] ?? '—'),
          ] else ...[
            _editField('Contact Name', _emergencyNameCtrl),
            const SizedBox(height: 10),
            _editField('Contact Phone', _emergencyPhoneCtrl,
                keyboardType: TextInputType.phone),
          ],
        ]),

        const SizedBox(height: 32),
      ]),
    );
  }

  Widget _card(String title, List<Widget> children) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        boxShadow: [
          BoxShadow(color: Colors.grey.withValues(alpha: 0.08), blurRadius: 8)
        ],
      ),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(title,
            style: const TextStyle(fontSize: 15, fontWeight: FontWeight.bold)),
        const Divider(height: 16),
        ...children,
      ]),
    );
  }

  Widget _row(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(mainAxisAlignment: MainAxisAlignment.spaceBetween, children: [
        Text(label, style: const TextStyle(color: Colors.grey, fontSize: 13)),
        Flexible(
            child: Text(value,
                style:
                    const TextStyle(fontWeight: FontWeight.w500, fontSize: 13),
                textAlign: TextAlign.end)),
      ]),
    );
  }

  Widget _chips(String label, List<String> items, Color color) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Column(crossAxisAlignment: CrossAxisAlignment.start, children: [
        Text(label, style: const TextStyle(color: Colors.grey, fontSize: 13)),
        const SizedBox(height: 4),
        Wrap(
            spacing: 6,
            runSpacing: 4,
            children: items
                .map((i) => Container(
                      padding: const EdgeInsets.symmetric(
                          horizontal: 8, vertical: 4),
                      decoration: BoxDecoration(
                        color: color.withValues(alpha: 0.1),
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: Text(i,
                          style: TextStyle(
                              fontSize: 12,
                              color: color,
                              fontWeight: FontWeight.w500)),
                    ))
                .toList()),
      ]),
    );
  }

  Widget _editField(String label, TextEditingController ctrl,
      {TextInputType? keyboardType, int maxLines = 1}) {
    return TextFormField(
      controller: ctrl,
      keyboardType: keyboardType,
      maxLines: maxLines,
      decoration: InputDecoration(
        labelText: label,
        border: OutlineInputBorder(borderRadius: BorderRadius.circular(10)),
        contentPadding:
            const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      ),
    );
  }

  String _formatDate(dynamic d) {
    if (d == null) return '—';
    final dt = DateTime.tryParse(d.toString());
    if (dt == null) return '—';
    return '${dt.day}/${dt.month}/${dt.year}';
  }
}
