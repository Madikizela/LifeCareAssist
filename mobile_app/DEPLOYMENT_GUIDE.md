# 📱 Rural Healthcare Mobile App - Deployment Guide

This guide will walk you through deploying the Rural Healthcare Mobile App to both Android and iOS platforms.

## 🔧 Prerequisites

### Development Environment
- **Flutter SDK**: Version 3.10.0 or higher
- **Dart SDK**: Version 3.0.0 or higher
- **Android Studio**: Latest version with Android SDK
- **Xcode**: Latest version (for iOS deployment)
- **Git**: For version control

### Platform Requirements

#### Android
- **Minimum SDK**: API 21 (Android 5.0)
- **Target SDK**: API 34 (Android 14)
- **Java**: JDK 11 or higher

#### iOS
- **Minimum iOS**: 12.0
- **Xcode**: 14.0 or higher
- **macOS**: Required for iOS builds

## 🚀 Quick Start Deployment

### 1. Environment Setup

```bash
# Clone the repository (if not already done)
git clone <repository-url>
cd mobile_app

# Install Flutter dependencies
flutter pub get

# Verify Flutter installation
flutter doctor
```

### 2. Configure API Endpoint

Update the API base URL in `lib/services/api_service.dart`:

```dart
// Replace with your actual API URL
static const String baseUrl = 'https://your-api-domain.com/api';
```

### 3. Android Deployment

#### Debug Build (Development)
```bash
# Connect Android device or start emulator
flutter devices

# Run debug build
flutter run
```

#### Release Build (Production)

**Step 1: Generate Keystore**
```bash
# Navigate to android directory
cd android

# Generate keystore (run once)
keytool -genkey -v -keystore keystore/rural_healthcare_keystore.jks -keyalg RSA -keysize 2048 -validity 10000 -alias rural_healthcare
```

**Step 2: Configure Signing**
Edit `android/key.properties`:
```properties
storePassword=your_actual_store_password
keyPassword=your_actual_key_password
keyAlias=rural_healthcare
storeFile=../keystore/rural_healthcare_keystore.jks
```

**Step 3: Build Release APK**
```bash
# Build APK
flutter build apk --release

# Build App Bundle (recommended for Play Store)
flutter build appbundle --release
```

**Output Files:**
- APK: `build/app/outputs/flutter-apk/app-release.apk`
- App Bundle: `build/app/outputs/bundle/release/app-release.aab`

### 4. iOS Deployment

#### Debug Build (Development)
```bash
# Open iOS project in Xcode
open ios/Runner.xcworkspace

# Or run directly
flutter run
```

#### Release Build (Production)

**Step 1: Configure Xcode Project**
1. Open `ios/Runner.xcworkspace` in Xcode
2. Select Runner project → Signing & Capabilities
3. Set your Team and Bundle Identifier
4. Configure provisioning profiles

**Step 2: Build for Release**
```bash
# Build iOS app
flutter build ios --release

# Or build from Xcode
# Product → Archive → Distribute App
```

## 📋 Pre-Deployment Checklist

### ✅ Code Quality
- [ ] All tests passing: `flutter test`
- [ ] No linting errors: `flutter analyze`
- [ ] Code formatted: `flutter format .`

### ✅ Configuration
- [ ] API endpoint configured correctly
- [ ] App icons added to `android/app/src/main/res/` and `ios/Runner/Assets.xcassets/`
- [ ] App name and version updated in `pubspec.yaml`
- [ ] Permissions configured in manifests

### ✅ Testing
- [ ] Tested on physical devices (Android & iOS)
- [ ] Offline functionality verified
- [ ] Location services tested
- [ ] Camera/photo picker tested
- [ ] Notifications working

### ✅ Security
- [ ] API keys secured (not in source code)
- [ ] Keystore files secured and backed up
- [ ] Network security configured
- [ ] User data encryption verified

## 🏪 Store Deployment

### Google Play Store (Android)

#### 1. Prepare Store Listing
- **App Title**: Rural Healthcare Mobile
- **Short Description**: Healthcare management for rural communities
- **Full Description**: [See store listing template below]
- **Screenshots**: Prepare 2-8 screenshots per device type
- **Feature Graphic**: 1024 x 500 pixels
- **App Icon**: 512 x 512 pixels

#### 2. Upload App Bundle
1. Go to [Google Play Console](https://play.google.com/console)
2. Create new app or select existing
3. Upload the `.aab` file from `build/app/outputs/bundle/release/`
4. Fill in store listing details
5. Set content rating and pricing
6. Submit for review

#### 3. Release Management
```bash
# Build with version increment
flutter build appbundle --release --build-number=2 --build-name=1.0.1
```

### Apple App Store (iOS)

#### 1. Prepare App Store Connect
1. Go to [App Store Connect](https://appstoreconnect.apple.com)
2. Create new app
3. Fill in app information
4. Upload screenshots and metadata

#### 2. Upload Build
```bash
# Archive and upload via Xcode
# Or use command line tools
flutter build ios --release
```

#### 3. Submit for Review
1. Select build in App Store Connect
2. Fill in review information
3. Submit for App Store review

## 🔧 Advanced Configuration

### Environment-Specific Builds

#### Development Environment
```dart
// lib/config/environment.dart
class Environment {
  static const String apiBaseUrl = 'http://localhost:5000/api';
  static const bool isProduction = false;
  static const bool enableLogging = true;
}
```

#### Production Environment
```dart
// lib/config/environment.dart
class Environment {
  static const String apiBaseUrl = 'https://api.ruralhealthcare.com/api';
  static const bool isProduction = true;
  static const bool enableLogging = false;
}
```

### Build Flavors

#### Android Flavors
Add to `android/app/build.gradle`:
```gradle
android {
    flavorDimensions "environment"
    
    productFlavors {
        development {
            dimension "environment"
            applicationIdSuffix ".dev"
            versionNameSuffix "-dev"
        }
        
        production {
            dimension "environment"
        }
    }
}
```

#### Build Commands
```bash
# Development build
flutter build apk --flavor development

# Production build
flutter build apk --flavor production
```

### Code Signing & Security

#### Android Signing
```bash
# Verify APK signature
jarsigner -verify -verbose -certs app-release.apk

# Check APK alignment
zipalign -c -v 4 app-release.apk
```

#### iOS Code Signing
- Use Xcode's automatic signing for development
- Configure distribution certificates for App Store
- Set up provisioning profiles correctly

## 📊 Performance Optimization

### Build Optimization
```bash
# Optimize build size
flutter build apk --release --shrink

# Enable obfuscation
flutter build apk --release --obfuscate --split-debug-info=debug-info/
```

### Asset Optimization
- Compress images in `assets/images/`
- Use vector graphics where possible
- Optimize font files

## 🔍 Testing & Quality Assurance

### Automated Testing
```bash
# Run all tests
flutter test

# Run integration tests
flutter test integration_test/

# Generate test coverage
flutter test --coverage
```

### Manual Testing Checklist
- [ ] Login/logout functionality
- [ ] Patient management (CRUD operations)
- [ ] Appointment scheduling
- [ ] Medication tracking
- [ ] Emergency call creation
- [ ] Offline mode functionality
- [ ] Data synchronization
- [ ] Notifications
- [ ] Location services
- [ ] Camera/photo features

### Performance Testing
```bash
# Profile app performance
flutter run --profile

# Analyze app size
flutter build apk --analyze-size
```

## 🚨 Troubleshooting

### Common Issues

#### Build Failures
```bash
# Clean build cache
flutter clean
flutter pub get

# Reset Android build
cd android && ./gradlew clean && cd ..

# Reset iOS build
cd ios && rm -rf Pods Podfile.lock && pod install && cd ..
```

#### Permission Issues
- Verify all permissions in `AndroidManifest.xml` and `Info.plist`
- Test permission requests on physical devices
- Check runtime permission handling

#### Network Issues
- Verify API endpoint accessibility
- Check network security configuration
- Test with different network conditions

### Debug Commands
```bash
# View device logs
flutter logs

# Debug network requests
flutter run --verbose

# Profile memory usage
flutter run --profile --trace-startup
```

## 📈 Monitoring & Analytics

### Crash Reporting
Consider integrating:
- Firebase Crashlytics
- Sentry
- Bugsnag

### Analytics
Consider integrating:
- Firebase Analytics
- Google Analytics
- Custom analytics solution

### Performance Monitoring
- Firebase Performance Monitoring
- Custom performance metrics
- User experience tracking

## 🔄 Continuous Integration/Deployment

### GitHub Actions Example
```yaml
# .github/workflows/deploy.yml
name: Deploy Mobile App

on:
  push:
    branches: [ main ]

jobs:
  build-android:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3
      - uses: subosito/flutter-action@v2
      - run: flutter pub get
      - run: flutter test
      - run: flutter build apk --release
      
  build-ios:
    runs-on: macos-latest
    steps:
      - uses: actions/checkout@v3
      - uses: subosito/flutter-action@v2
      - run: flutter pub get
      - run: flutter test
      - run: flutter build ios --release --no-codesign
```

## 📝 Store Listing Template

### App Description
```
Rural Healthcare Mobile - Comprehensive healthcare management for rural communities.

KEY FEATURES:
🏥 Patient Management - Complete patient records and medical history
📅 Appointment Scheduling - Easy appointment booking and tracking
💊 Medication Tracking - Dosage management and reminders
🚨 Emergency Calls - Quick emergency response with location services
📱 Offline Support - Works without internet connection
🔄 Real-time Sync - Automatic data synchronization
🔐 Secure & Private - Role-based access and data encryption

DESIGNED FOR:
- Healthcare workers in rural areas
- Clinic administrators
- Caregivers and medical staff

OFFLINE CAPABILITIES:
- View patient records
- Schedule appointments
- Track medications
- Create emergency calls
- Automatic sync when online

SECURITY & PRIVACY:
- Encrypted data storage
- Secure authentication
- Role-based permissions
- HIPAA-compliant design

Perfect for healthcare facilities in areas with limited internet connectivity.
```

### Keywords
```
healthcare, rural, medical, patient, appointment, medication, emergency, offline, clinic, hospital, doctor, nurse, telemedicine
```

## 🎯 Post-Deployment

### Monitoring
- Monitor app store reviews and ratings
- Track crash reports and fix issues
- Monitor API usage and performance
- Collect user feedback

### Updates
- Plan regular updates with new features
- Security patches and bug fixes
- Performance improvements
- User experience enhancements

### Support
- Set up user support channels
- Create user documentation
- Training materials for healthcare workers
- FAQ and troubleshooting guides

## 📞 Support & Resources

### Documentation
- [Flutter Documentation](https://docs.flutter.dev/)
- [Android Developer Guide](https://developer.android.com/)
- [iOS Developer Guide](https://developer.apple.com/)

### Community
- Flutter Community Discord
- Stack Overflow
- GitHub Issues

### Professional Support
- Flutter consulting services
- Mobile app development agencies
- Healthcare IT specialists

---

**Ready to deploy? Follow this guide step by step, and your Rural Healthcare Mobile App will be live and helping healthcare workers in rural communities! 🚀**