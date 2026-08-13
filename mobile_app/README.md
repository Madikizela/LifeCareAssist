# Rural Healthcare Mobile App

A comprehensive Flutter mobile application for rural healthcare management, designed to work seamlessly with the Rural Healthcare Platform backend.

## Features

### 🏥 Core Healthcare Management
- **Patient Management**: Create, view, and manage patient records with comprehensive medical information
- **Appointment Scheduling**: Schedule, track, and manage patient appointments with real-time status updates
- **Medication Tracking**: Manage patient medications with dosage, frequency, and reminder capabilities
- **Emergency Calls**: Create and track emergency calls with location services and priority levels

### 📱 Mobile-First Design
- **Responsive UI**: Clean, intuitive interface optimized for mobile devices
- **Role-Based Access**: Different features available based on user roles (Clinic Admin, Health Worker, Caregiver)
- **Offline Support**: Full offline functionality with automatic sync when connection is restored
- **Real-time Notifications**: Push notifications for appointments, emergencies, and system updates

### 🔄 Advanced Features
- **Offline Mode**: Cache data locally and sync when online
- **Location Services**: GPS integration for emergency calls and location tracking
- **Search & Filter**: Advanced search and filtering across all data types
- **Data Export**: Export patient and appointment data for reporting
- **Multi-language Support**: Support for English, Afrikaans, Zulu, and Xhosa

## Screenshots

### Dashboard
- Overview of key metrics and quick actions
- Recent appointments and emergency alerts
- Connectivity status and sync information

### Patient Management
- Comprehensive patient profiles with medical history
- Search and filter capabilities
- Easy patient registration with form validation

### Appointments
- Calendar view of scheduled appointments
- Status tracking (Scheduled, Completed, Missed)
- Quick appointment creation and updates

### Medications
- Active medication tracking
- Dosage and frequency management
- Medication reminders and alerts

### Emergency Calls
- Quick emergency call creation
- Location services integration
- Priority level management
- Anonymous call support

## Technical Architecture

### State Management
- **Provider**: Used for state management across the app
- **Services**: Modular service architecture for API, storage, and notifications
- **Models**: Clean data models for all entities

### Offline Support
- **Local Storage**: SharedPreferences for caching and offline data
- **Sync Queue**: Automatic queuing of offline actions for later sync
- **Connectivity Detection**: Real-time network status monitoring

### Security
- **Token-based Authentication**: Secure JWT token authentication
- **Role-based Access Control**: Feature access based on user roles
- **Secure Storage**: Sensitive data stored securely

## Installation

### Prerequisites
- Flutter SDK (>=3.10.0)
- Dart SDK (>=3.0.0)
- Android Studio / VS Code
- Android device or emulator

### Setup
1. Clone the repository
2. Navigate to the mobile_app directory
3. Install dependencies:
   ```bash
   flutter pub get
   ```
4. Configure the API endpoint in `lib/services/api_service.dart`
5. Run the app:
   ```bash
   flutter run
   ```

## Configuration

### API Configuration
Update the base URL in `lib/services/api_service.dart`:
```dart
static const String baseUrl = 'https://your-api-url.com/api';
```

### Permissions
The app requires the following permissions:
- **Location**: For emergency call location services
- **Internet**: For API communication
- **Storage**: For offline data caching

## Dependencies

### Core Dependencies
- `flutter`: Flutter SDK
- `provider`: State management
- `http`: HTTP client for API calls
- `shared_preferences`: Local storage

### Feature Dependencies
- `geolocator`: Location services
- `permission_handler`: Runtime permissions
- `intl`: Internationalization
- `connectivity_plus`: Network connectivity
- `image_picker`: Image selection
- `flutter_local_notifications`: Local notifications
- `flutter_secure_storage`: Secure storage

## Project Structure

```
lib/
├── main.dart                 # App entry point
├── screens/                  # UI screens
│   ├── login_screen.dart
│   ├── home_screen.dart
│   ├── patients_screen.dart
│   ├── appointments_screen.dart
│   ├── medications_screen.dart
│   ├── emergency_screen.dart
│   ├── patient_details_screen.dart
│   └── settings_screen.dart
├── services/                 # Business logic services
│   ├── auth_service.dart
│   ├── api_service.dart
│   ├── storage_service.dart
│   ├── connectivity_service.dart
│   └── notification_service.dart
└── models/                   # Data models
    ├── user.dart
    ├── patient.dart
    ├── appointment.dart
    └── medication.dart
```

## User Roles & Permissions

### Clinic Admin
- Full access to all features
- User management capabilities
- System configuration access

### Health Worker
- Patient management
- Appointment scheduling
- Medication management
- Emergency call creation

### Caregiver
- View patient information
- Create emergency calls
- Limited appointment access

## Offline Functionality

The app provides comprehensive offline support:

### Cached Data
- Patient records
- Appointment schedules
- Medication lists
- Emergency call history

### Offline Actions
- Create new patients
- Schedule appointments
- Add medications
- Create emergency calls
- Update appointment status

### Sync Process
- Automatic sync when connection is restored
- Manual sync option in settings
- Conflict resolution for data changes
- Progress indicators for sync status

## Security Features

### Authentication
- JWT token-based authentication
- Automatic token refresh
- Secure logout with token cleanup

### Data Protection
- Encrypted local storage for sensitive data
- Role-based feature access
- Secure API communication (HTTPS)

### Privacy
- Anonymous emergency call support
- Data export controls
- User consent management

## Performance Optimizations

### Efficient Data Loading
- Lazy loading for large datasets
- Pagination for patient and appointment lists
- Image compression and caching

### Memory Management
- Proper disposal of controllers and streams
- Efficient state management
- Background task optimization

### Network Optimization
- Request caching
- Retry mechanisms for failed requests
- Bandwidth-aware sync

## Testing

### Unit Tests
```bash
flutter test
```

### Integration Tests
```bash
flutter test integration_test/
```

### Widget Tests
Individual screen and component tests available in `test/` directory.

## Deployment

### Android
1. Build APK:
   ```bash
   flutter build apk --release
   ```
2. Build App Bundle:
   ```bash
   flutter build appbundle --release
   ```

### iOS
1. Build iOS app:
   ```bash
   flutter build ios --release
   ```

## Contributing

1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Add tests for new functionality
5. Submit a pull request

## Support

For technical support or questions:
- Check the FAQ in the app settings
- Contact your system administrator
- Review the documentation

## License

This project is licensed under the MIT License - see the LICENSE file for details.

## Changelog

### Version 1.0.0
- Initial release
- Core healthcare management features
- Offline support
- Multi-language support
- Role-based access control

### Planned Features
- Telemedicine integration
- Advanced reporting
- Biometric authentication
- Voice notes
- Photo documentation
- Barcode scanning for medications