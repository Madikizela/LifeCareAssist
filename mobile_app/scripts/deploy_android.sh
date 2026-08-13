#!/bin/bash

# Rural Healthcare Mobile App - Android Deployment Script
# This script automates the Android build and deployment process

set -e  # Exit on any error

echo "🚀 Starting Android deployment for Rural Healthcare Mobile App..."

# Colors for output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Configuration
APP_NAME="Rural Healthcare Mobile"
BUILD_TYPE="release"
OUTPUT_DIR="build/app/outputs"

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

# Check if Android SDK is configured
check_android_sdk() {
    print_status "Checking Android SDK..."
    if [ -z "$ANDROID_HOME" ]; then
        print_warning "ANDROID_HOME is not set"
    fi
    
    flutter doctor --android-licenses > /dev/null 2>&1 || true
    print_success "Android SDK check completed"
}

# Clean previous builds
clean_build() {
    print_status "Cleaning previous builds..."
    flutter clean
    flutter pub get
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

# Build APK
build_apk() {
    print_status "Building APK..."
    
    # Get version info
    VERSION_NAME=$(grep "version:" pubspec.yaml | cut -d' ' -f2 | cut -d'+' -f1)
    VERSION_CODE=$(grep "version:" pubspec.yaml | cut -d'+' -f2)
    
    print_status "Building version $VERSION_NAME ($VERSION_CODE)"
    
    if flutter build apk --release; then
        print_success "APK built successfully"
        
        # Show APK info
        APK_PATH="$OUTPUT_DIR/flutter-apk/app-release.apk"
        if [ -f "$APK_PATH" ]; then
            APK_SIZE=$(du -h "$APK_PATH" | cut -f1)
            print_success "APK location: $APK_PATH"
            print_success "APK size: $APK_SIZE"
        fi
    else
        print_error "APK build failed"
        exit 1
    fi
}

# Build App Bundle
build_bundle() {
    print_status "Building App Bundle..."
    
    if flutter build appbundle --release; then
        print_success "App Bundle built successfully"
        
        # Show bundle info
        BUNDLE_PATH="$OUTPUT_DIR/bundle/release/app-release.aab"
        if [ -f "$BUNDLE_PATH" ]; then
            BUNDLE_SIZE=$(du -h "$BUNDLE_PATH" | cut -f1)
            print_success "Bundle location: $BUNDLE_PATH"
            print_success "Bundle size: $BUNDLE_SIZE"
        fi
    else
        print_error "App Bundle build failed"
        exit 1
    fi
}

# Verify build
verify_build() {
    print_status "Verifying build..."
    
    APK_PATH="$OUTPUT_DIR/flutter-apk/app-release.apk"
    BUNDLE_PATH="$OUTPUT_DIR/bundle/release/app-release.aab"
    
    # Check if files exist
    if [ -f "$APK_PATH" ]; then
        print_success "APK file exists: $APK_PATH"
    else
        print_error "APK file not found"
    fi
    
    if [ -f "$BUNDLE_PATH" ]; then
        print_success "Bundle file exists: $BUNDLE_PATH"
    else
        print_error "Bundle file not found"
    fi
    
    # Verify APK signature (if jarsigner is available)
    if command -v jarsigner &> /dev/null && [ -f "$APK_PATH" ]; then
        print_status "Verifying APK signature..."
        if jarsigner -verify "$APK_PATH" > /dev/null 2>&1; then
            print_success "APK signature is valid"
        else
            print_warning "APK signature verification failed"
        fi
    fi
}

# Create deployment package
create_deployment_package() {
    print_status "Creating deployment package..."
    
    TIMESTAMP=$(date +"%Y%m%d_%H%M%S")
    PACKAGE_DIR="deployment_$TIMESTAMP"
    
    mkdir -p "$PACKAGE_DIR"
    
    # Copy build artifacts
    if [ -f "$OUTPUT_DIR/flutter-apk/app-release.apk" ]; then
        cp "$OUTPUT_DIR/flutter-apk/app-release.apk" "$PACKAGE_DIR/"
    fi
    
    if [ -f "$OUTPUT_DIR/bundle/release/app-release.aab" ]; then
        cp "$OUTPUT_DIR/bundle/release/app-release.aab" "$PACKAGE_DIR/"
    fi
    
    # Create deployment info
    cat > "$PACKAGE_DIR/deployment_info.txt" << EOF
Rural Healthcare Mobile App - Android Deployment
================================================

Build Date: $(date)
Version: $VERSION_NAME ($VERSION_CODE)
Build Type: $BUILD_TYPE
Flutter Version: $(flutter --version | head -n1)

Files included:
- app-release.apk (for direct installation)
- app-release.aab (for Google Play Store)

Installation Instructions:
1. For direct installation: Install app-release.apk on Android device
2. For Play Store: Upload app-release.aab to Google Play Console

Notes:
- Ensure device has "Install from unknown sources" enabled for APK
- App Bundle is recommended for Play Store distribution
EOF
    
    print_success "Deployment package created: $PACKAGE_DIR"
}

# Main deployment process
main() {
    echo "========================================"
    echo "  $APP_NAME - Android Deployment"
    echo "========================================"
    echo
    
    # Pre-flight checks
    check_flutter
    check_android_sdk
    
    # Build process
    clean_build
    run_tests
    check_code_quality
    
    # Build artifacts
    build_apk
    build_bundle
    
    # Post-build verification
    verify_build
    create_deployment_package
    
    echo
    print_success "🎉 Android deployment completed successfully!"
    echo
    print_status "Next steps:"
    echo "1. Test the APK on a physical Android device"
    echo "2. Upload the App Bundle (.aab) to Google Play Console"
    echo "3. Fill in store listing information"
    echo "4. Submit for review"
    echo
    print_status "Build artifacts location:"
    echo "- APK: $OUTPUT_DIR/flutter-apk/app-release.apk"
    echo "- Bundle: $OUTPUT_DIR/bundle/release/app-release.aab"
    echo
}

# Run main function
main "$@"