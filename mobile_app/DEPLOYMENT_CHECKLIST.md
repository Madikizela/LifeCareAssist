# 📋 Rural Healthcare Mobile App - Deployment Checklist

Use this checklist to ensure a smooth deployment process.

## 🔧 Pre-Deployment Setup

### ✅ Development Environment
- [ ] Flutter SDK installed (3.10.0+)
- [ ] Android Studio installed with Android SDK
- [ ] Xcode installed (for iOS, macOS only)
- [ ] Git configured
- [ ] Code editor setup (VS Code/Android Studio)

### ✅ Project Configuration
- [ ] API endpoint configured in `lib/services/api_service.dart`
- [ ] App name and version updated in `pubspec.yaml`
- [ ] App icons added to platform folders
- [ ] Permissions configured in manifests
- [ ] Signing keys generated and configured

## 🧪 Pre-Build Testing

### ✅ Code Quality
- [ ] All tests passing: `flutter test`
- [ ] No analyzer issues: `flutter analyze`
- [ ] Code properly formatted: `flutter format .`
- [ ] No TODO/FIXME comments in production code

### ✅ Functionality Testing
- [ ] Login/logout works correctly
- [ ] Patient management (create, view, edit)
- [ ] Appointment scheduling and management
- [ ] Medication tracking
- [ ] Emergency call creation
- [ ] Offline mode functionality
- [ ] Data synchronization
- [ ] Location services (emergency calls)
- [ ] Camera/photo picker
- [ ] Notifications display correctly

### ✅ Device Testing
- [ ] Tested on Android physical device
- [ ] Tested on iOS physical device (if applicable)
- [ ] Tested on different screen sizes
- [ ] Tested with poor network conditions
- [ ] Tested offline functionality
- [ ] Tested with location services disabled/enabled

## 📱 Android Deployment

### ✅ Build Configuration
- [ ] Keystore generated and secured
- [ ] `android/key.properties` configured
- [ ] `android/app/build.gradle` updated with signing config
- [ ] App permissions in `AndroidManifest.xml`
- [ ] App icons in `android/app/src/main/res/`

### ✅ Build Process
- [ ] Clean build: `flutter clean && flutter pub get`
- [ ] APK build successful: `flutter build apk --release`
- [ ] App Bundle build successful: `flutter build appbundle --release`
- [ ] APK tested on physical device
- [ ] App Bundle verified

### ✅ Google Play Store (if applicable)
- [ ] Google Play Console account setup
- [ ] App listing information prepared
- [ ] Screenshots taken (2-8 per device type)
- [ ] Feature graphic created (1024x500)
- [ ] App description written
- [ ] Content rating completed
- [ ] Pricing and distribution set
- [ ] App Bundle uploaded
- [ ] Store listing reviewed
- [ ] App submitted for review

## 🍎 iOS Deployment (if applicable)

### ✅ Build Configuration
- [ ] Apple Developer account active
- [ ] App ID created in Apple Developer Portal
- [ ] Development certificates installed
- [ ] Distribution certificates installed
- [ ] Provisioning profiles configured
- [ ] `ios/Runner/Info.plist` permissions configured

### ✅ Build Process
- [ ] Clean build: `flutter clean && flutter pub get`
- [ ] iOS build successful: `flutter build ios --release`
- [ ] Archive created in Xcode
- [ ] IPA exported successfully
- [ ] App tested on physical iOS device

### ✅ App Store Connect (if applicable)
- [ ] App Store Connect app created
- [ ] App information filled
- [ ] Screenshots uploaded
- [ ] App description written
- [ ] Keywords and categories set
- [ ] Pricing and availability configured
- [ ] Build uploaded via Xcode or Application Loader
- [ ] Build selected for release
- [ ] App submitted for review

## 🚀 Deployment Execution

### ✅ Using Automated Scripts
- [ ] Run `setup.bat` for initial setup
- [ ] Use `deploy.bat` for quick deployment
- [ ] Or use `scripts/deploy_android.ps1` for detailed Android deployment
- [ ] Or use `scripts/deploy_ios.sh` for iOS deployment (macOS)

### ✅ Manual Deployment Steps
1. **Prepare Environment**
   ```bash
   flutter clean
   flutter pub get
   flutter test
   flutter analyze
   ```

2. **Build Android**
   ```bash
   flutter build apk --release
   flutter build appbundle --release
   ```

3. **Build iOS** (macOS only)
   ```bash
   flutter build ios --release
   # Then use Xcode to archive and export
   ```

## 📦 Post-Deployment

### ✅ Verification
- [ ] APK installs correctly on test devices
- [ ] App launches without crashes
- [ ] All core features work as expected
- [ ] Network connectivity handled properly
- [ ] Offline mode works correctly
- [ ] Performance is acceptable

### ✅ Distribution
- [ ] APK distributed to test users (if internal testing)
- [ ] App Bundle uploaded to Play Store (if public release)
- [ ] IPA uploaded to App Store Connect (if iOS release)
- [ ] Release notes prepared
- [ ] Support documentation updated

### ✅ Monitoring
- [ ] Crash reporting configured (if using services like Firebase)
- [ ] Analytics tracking setup (if applicable)
- [ ] User feedback channels established
- [ ] Support contact information available

## 🔧 Troubleshooting

### Common Issues and Solutions

#### Build Failures
```bash
# Clean everything and rebuild
flutter clean
cd android && ./gradlew clean && cd ..  # Linux/macOS
cd android && gradlew.bat clean && cd .. # Windows
flutter pub get
```

#### Signing Issues (Android)
- Verify keystore path in `android/key.properties`
- Check keystore password and alias
- Ensure keystore file exists and is accessible

#### iOS Code Signing Issues
- Verify certificates in Keychain Access
- Check provisioning profiles in Xcode
- Ensure bundle ID matches App ID

#### Permission Issues
- Check `AndroidManifest.xml` for Android permissions
- Check `Info.plist` for iOS permissions
- Test permission requests on physical devices

## 📞 Support Resources

### Documentation
- [Flutter Deployment Guide](https://flutter.dev/docs/deployment)
- [Android App Bundle Guide](https://developer.android.com/guide/app-bundle)
- [iOS App Store Guide](https://developer.apple.com/app-store/)

### Tools
- [Flutter Doctor](https://flutter.dev/docs/get-started/install) - Environment verification
- [Android Studio](https://developer.android.com/studio) - Android development
- [Xcode](https://developer.apple.com/xcode/) - iOS development

### Community
- [Flutter Community](https://flutter.dev/community)
- [Stack Overflow](https://stackoverflow.com/questions/tagged/flutter)
- [GitHub Issues](https://github.com/flutter/flutter/issues)

---

## ✅ Final Checklist

Before marking deployment as complete:

- [ ] All tests pass
- [ ] App builds successfully for target platforms
- [ ] App tested on physical devices
- [ ] Core functionality verified
- [ ] Performance is acceptable
- [ ] Security measures in place
- [ ] Documentation updated
- [ ] Support channels ready
- [ ] Monitoring configured
- [ ] Backup of signing keys secured

**Deployment Status: [ ] Complete**

**Deployed By:** _________________ **Date:** _________________

**Notes:**
_________________________________________________________________
_________________________________________________________________
_________________________________________________________________