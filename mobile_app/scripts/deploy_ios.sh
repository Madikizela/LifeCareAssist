#!/bin/bash

# Rural Healthcare Mobile App - iOS Deployment Script
# This script automates the iOS build and deployment process

set -e  # Exit on any error

echo "🍎 Starting iOS deployment for Rural Healthcare Mobile App..."

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Configuration
APP_NAME="Rural Healthcare Mobile"
BUILD_TYPE="release"
SCHEME="Runner"
WORKSPACE="ios/Runner.xcworkspace"

# Function to print colored output
print_status() {
    echo -e "${BLUE}[INFO]${NC} $1"
}

print_success() {
    echo -e "${GREEN}[SUCCESS]${NC} $1"
}

print_warning() {
    echo -e "${YELLOW}[WARNING]${NC} $1"
}

print_error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Check if running on macOS
check_macos() {
    if [[ "$OSTYPE" != "darwin"* ]]; then
        print_error "iOS deployment requires macOS"
        exit 1
    fi
    print_success "Running on macOS"
}

# Check if Flutter is installed
check_flutter() {
    print_status "Checking Flutter installation..."
    if ! command -v flutter &> /dev/null; then
        print_error "Flutter is not installed or not in PATH"
        exit 1
    fi
    
    flutter --version
    print_success "Flutter is installed"
}

# Check if Xcode is installed
check_xcode() {
    print_status "Checking Xcode installation..."
    if ! command -v xcodebuild &> /dev/null; then
        print_error "Xcode is not installed or command line tools are not available"
        exit 1
    fi
    
    XCODE_VERSION=$(xcodebuild -version | head -n1)
    print_success "Xcode is installed: $XCODE_VERSION"
}

# Check iOS development setup
check_ios_setup() {
    print_status "Checking iOS development setup..."
    
    # Check for iOS simulator
    if xcrun simctl list devices | grep -q "iOS"; then
        print_success "iOS simulators are available"
    else
        print_warning "No iOS simulators found"
    fi
    
    # Check CocoaPods
    if command -v pod &> /dev/null; then
        print_success "CocoaPods is installed"
    else
        print_warning "CocoaPods is not installed"
        print_status "Installing CocoaPods..."
        sudo gem install cocoapods
    fi
}

# Clean previous builds
clean_build() {
    print_status "Cleaning previous builds..."
    flutter clean
    flutter pub get
    
    # Clean iOS build
    if [ -d "ios" ]; then
        cd ios
        rm -rf Pods Podfile.lock
        pod install
        cd ..
    fi
    
    print_success "Build cleaned"
}

# Run tests
run_tests() {
    print_status "Running tests..."
    if flutter test; then
        print_success "All tests passed"
    else
        print_error "Tests failed"
        read -p "Continue anyway? (y/N): " -n 1 -r
        echo
        if [[ ! $REPLY =~ ^[Yy]$ ]]; then
            exit 1
        fi
    fi
}

# Check code quality
check_code_quality() {
    print_status "Checking code quality..."
    
    # Run analyzer
    if flutter analyze; then
        print_success "Code analysis passed"
    else
        print_warning "Code analysis found issues"
    fi
    
    # Check formatting
    if flutter format --dry-run --set-exit-if-changed .; then
        print_success "Code formatting is correct"
    else
        print_warning "Code formatting issues found"
        print_status "Auto-formatting code..."
        flutter format .
    fi
}

# Build iOS app
build_ios() {
    print_status "Building iOS app..."
    
    # Get version info
    VERSION_NAME=$(grep "version:" pubspec.yaml | cut -d' ' -f2 | cut -d'+' -f1)
    VERSION_CODE=$(grep "version:" pubspec.yaml | cut -d'+' -f2)
    
    print_status "Building version $VERSION_NAME ($VERSION_CODE)"
    
    if flutter build ios --release --no-codesign; then
        print_success "iOS app built successfully"
    else
        print_error "iOS build failed"
        exit 1
    fi
}

# Archive iOS app (requires proper code signing)
archive_ios() {
    print_status "Archiving iOS app..."
    
    if [ ! -f "$WORKSPACE" ]; then
        print_error "Xcode workspace not found: $WORKSPACE"
        exit 1
    fi
    
    ARCHIVE_PATH="build/ios/archive/Runner.xcarchive"
    
    print_status "Creating archive..."
    if xcodebuild -workspace "$WORKSPACE" \
                  -scheme "$SCHEME" \
                  -configuration Release \
                  -archivePath "$ARCHIVE_PATH" \
                  archive; then
        print_success "Archive created successfully: $ARCHIVE_PATH"
    else
        print_error "Archive creation failed"
        print_warning "Make sure you have proper code signing certificates configured"
        exit 1
    fi
}

# Export IPA (requires proper provisioning profiles)
export_ipa() {
    print_status "Exporting IPA..."
    
    ARCHIVE_PATH="build/ios/archive/Runner.xcarchive"
    EXPORT_PATH="build/ios/ipa"
    
    if [ ! -d "$ARCHIVE_PATH" ]; then
        print_error "Archive not found: $ARCHIVE_PATH"
        exit 1
    fi
    
    # Create export options plist
    cat > ExportOptions.plist << EOF
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
    <key>method</key>
    <string>app-store</string>
    <key>uploadBitcode</key>
    <false/>
    <key>uploadSymbols</key>
    <true/>
    <key>compileBitcode</key>
    <false/>
</dict>
</plist>
EOF
    
    mkdir -p "$EXPORT_PATH"
    
    if xcodebuild -exportArchive \
                  -archivePath "$ARCHIVE_PATH" \
                  -exportPath "$EXPORT_PATH" \
                  -exportOptionsPlist ExportOptions.plist; then
        print_success "IPA exported successfully: $EXPORT_PATH"
        
        # Find and show IPA file
        IPA_FILE=$(find "$EXPORT_PATH" -name "*.ipa" | head -n1)
        if [ -f "$IPA_FILE" ]; then
            IPA_SIZE=$(du -h "$IPA_FILE" | cut -f1)
            print_success "IPA file: $IPA_FILE"
            print_success "IPA size: $IPA_SIZE"
        fi
    else
        print_error "IPA export failed"
        print_warning "Make sure you have proper provisioning profiles configured"
        exit 1
    fi
    
    # Clean up
    rm -f ExportOptions.plist
}

# Verify build
verify_build() {
    print_status "Verifying build..."
    
    # Check if iOS build exists
    IOS_BUILD_PATH="build/ios/Release-iphoneos/Runner.app"
    if [ -d "$IOS_BUILD_PATH" ]; then
        print_success "iOS build exists: $IOS_BUILD_PATH"
    else
        print_error "iOS build not found"
    fi
    
    # Check archive if it exists
    ARCHIVE_PATH="build/ios/archive/Runner.xcarchive"
    if [ -d "$ARCHIVE_PATH" ]; then
        print_success "Archive exists: $ARCHIVE_PATH"
    fi
    
    # Check IPA if it exists
    IPA_FILE=$(find build/ios/ipa -name "*.ipa" 2>/dev/null | head -n1)
    if [ -f "$IPA_FILE" ]; then
        print_success "IPA file exists: $IPA_FILE"
    fi
}

# Create deployment package
create_deployment_package() {
    print_status "Creating deployment package..."
    
    TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
    PACKAGE_DIR="deployment_ios_$TIMESTAMP"
    
    mkdir -p "$PACKAGE_DIR"
    
    # Copy build artifacts
    if [ -d "build/ios/archive/Runner.xcarchive" ]; then
        cp -r "build/ios/archive/Runner.xcarchive" "$PACKAGE_DIR/"
    fi
    
    IPA_FILE=$(find build/ios/ipa -name "*.ipa" 2>/dev/null | head -n1)
    if [ -f "$IPA_FILE" ]; then
        cp "$IPA_FILE" "$PACKAGE_DIR/"
    fi
    
    # Create deployment info
    VERSION_NAME=$(grep "version:" pubspec.yaml | cut -d' ' -f2 | cut -d'+' -f1)
    VERSION_CODE=$(grep "version:" pubspec.yaml | cut -d'+' -f2)
    
    cat > "$PACKAGE_DIR/deployment_info.txt" << EOF
Rural Healthcare Mobile App - iOS Deployment
============================================

Build Date: $(date)
Version: $VERSION_NAME ($VERSION_CODE)
Build Type: $BUILD_TYPE
Flutter Version: $(flutter --version | head -n1)
Xcode Version: $(xcodebuild -version | head -n1)

Files included:
- Runner.xcarchive (Xcode archive)
- *.ipa (App Store package, if available)

Deployment Instructions:
1. For App Store: Use Xcode Organizer or Application Loader to upload IPA
2. For TestFlight: Upload through App Store Connect
3. For Enterprise: Distribute IPA through enterprise distribution

Notes:
- Archive can be used to export different distribution types
- IPA is ready for App Store submission (if code signing was successful)
- Make sure all certificates and provisioning profiles are valid
EOF
    
    print_success "Deployment package created: $PACKAGE_DIR"
}

# Main deployment process
main() {
    echo "========================================"
    echo "  $APP_NAME - iOS Deployment"
    echo "========================================"
    echo
    
    # Pre-flight checks
    check_macos
    check_flutter
    check_xcode
    check_ios_setup
    
    # Build process
    clean_build
    run_tests
    check_code_quality
    
    # Build iOS app
    build_ios
    
    # Ask user if they want to create archive and IPA
    echo
    read -p "Do you want to create an archive and IPA? (requires code signing) (y/N): " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        archive_ios
        export_ipa
    else
        print_warning "Skipping archive and IPA creation"
        print_status "You can create these later using Xcode"
    fi
    
    # Post-build verification
    verify_build
    create_deployment_package
    
    echo
    print_success "🎉 iOS deployment completed successfully!"
    echo
    print_status "Next steps:"
    echo "1. Test the app on iOS Simulator or physical device"
    echo "2. If you have an archive, use Xcode Organizer to distribute"
    echo "3. Upload to App Store Connect for TestFlight or App Store review"
    echo "4. Fill in App Store listing information"
    echo
    print_status "Build artifacts location:"
    echo "- iOS build: build/ios/Release-iphoneos/Runner.app"
    if [ -d "build/ios/archive/Runner.xcarchive" ]; then
        echo "- Archive: build/ios/archive/Runner.xcarchive"
    fi
    IPA_FILE=$(find build/ios/ipa -name "*.ipa" 2>/dev/null | head -n1)
    if [ -f "$IPA_FILE" ]; then
        echo "- IPA: $IPA_FILE"
    fi
    echo
}

# Run main function
main "$@"