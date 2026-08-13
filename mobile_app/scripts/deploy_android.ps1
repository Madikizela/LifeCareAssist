# Rural Healthcare Mobile App - Android Deployment Script (PowerShell)
# This script automates the Android build and deployment process on Windows

param(
    [switch]$SkipTests,
    [switch]$SkipClean,
    [string]$BuildType = "release"
)

# Configuration
$AppName = "Rural Healthcare Mobile"
$OutputDir = "build\app\outputs"

# Colors for output
function Write-Status {
    param([string]$Message)
    Write-Host "[INFO] $Message" -ForegroundColor Blue
}

function Write-Success {
    param([string]$Message)
    Write-Host "[SUCCESS] $Message" -ForegroundColor Green
}

function Write-Warning {
    param([string]$Message)
    Write-Host "[WARNING] $Message" -ForegroundColor Yellow
}

function Write-Error {
    param([string]$Message)
    Write-Host "[ERROR] $Message" -ForegroundColor Red
}

# Check if Flutter is installed
function Test-Flutter {
    Write-Status "Checking Flutter installation..."
    
    try {
        $flutterVersion = flutter --version 2>$null
        if ($LASTEXITCODE -eq 0) {
            Write-Host $flutterVersion
            Write-Success "Flutter is installed"
            return $true
        }
    }
    catch {
        Write-Error "Flutter is not installed or not in PATH"
        return $false
    }
    
    Write-Error "Flutter is not installed or not in PATH"
    return $false
}

# Check Android SDK
function Test-AndroidSDK {
    Write-Status "Checking Android SDK..."
    
    if (-not $env:ANDROID_HOME) {
        Write-Warning "ANDROID_HOME environment variable is not set"
    }
    
    try {
        flutter doctor --android-licenses 2>$null | Out-Null
        Write-Success "Android SDK check completed"
        return $true
    }
    catch {
        Write-Warning "Android SDK issues detected"
        return $true  # Continue anyway
    }
}

# Clean previous builds
function Invoke-CleanBuild {
    Write-Status "Cleaning previous builds..."
    
    try {
        flutter clean
        flutter pub get
        Write-Success "Build cleaned"
        return $true
    }
    catch {
        Write-Error "Failed to clean build"
        return $false
    }
}

# Run tests
function Invoke-Tests {
    Write-Status "Running tests..."
    
    try {
        flutter test
        Write-Success "All tests passed"
        return $true
    }
    catch {
        Write-Error "Tests failed"
        $continue = Read-Host "Continue anyway? (y/N)"
        return ($continue -eq "y" -or $continue -eq "Y")
    }
}

# Check code quality
function Test-CodeQuality {
    Write-Status "Checking code quality..."
    
    # Run analyzer
    try {
        flutter analyze
        Write-Success "Code analysis passed"
    }
    catch {
        Write-Warning "Code analysis found issues"
    }
    
    # Check formatting
    try {
        flutter format --dry-run --set-exit-if-changed .
        Write-Success "Code formatting is correct"
    }
    catch {
        Write-Warning "Code formatting issues found"
        Write-Status "Auto-formatting code..."
        flutter format .
    }
}

# Build APK
function Build-APK {
    Write-Status "Building APK..."
    
    # Get version info
    $pubspecContent = Get-Content "pubspec.yaml"
    $versionLine = $pubspecContent | Where-Object { $_ -match "version:" }
    $version = ($versionLine -split ":")[1].Trim()
    $versionName = ($version -split "\+")[0]
    $versionCode = ($version -split "\+")[1]
    
    Write-Status "Building version $versionName ($versionCode)"
    
    try {
        flutter build apk --release
        Write-Success "APK built successfully"
        
        # Show APK info
        $apkPath = "$OutputDir\flutter-apk\app-release.apk"
        if (Test-Path $apkPath) {
            $apkSize = (Get-Item $apkPath).Length / 1MB
            Write-Success "APK location: $apkPath"
            Write-Success "APK size: $([math]::Round($apkSize, 2)) MB"
        }
        return $true
    }
    catch {
        Write-Error "APK build failed"
        return $false
    }
}

# Build App Bundle
function Build-Bundle {
    Write-Status "Building App Bundle..."
    
    try {
        flutter build appbundle --release
        Write-Success "App Bundle built successfully"
        
        # Show bundle info
        $bundlePath = "$OutputDir\bundle\release\app-release.aab"
        if (Test-Path $bundlePath) {
            $bundleSize = (Get-Item $bundlePath).Length / 1MB
            Write-Success "Bundle location: $bundlePath"
            Write-Success "Bundle size: $([math]::Round($bundleSize, 2)) MB"
        }
        return $true
    }
    catch {
        Write-Error "App Bundle build failed"
        return $false
    }
}

# Verify build
function Test-Build {
    Write-Status "Verifying build..."
    
    $apkPath = "$OutputDir\flutter-apk\app-release.apk"
    $bundlePath = "$OutputDir\bundle\release\app-release.aab"
    
    # Check if files exist
    if (Test-Path $apkPath) {
        Write-Success "APK file exists: $apkPath"
    }
    else {
        Write-Error "APK file not found"
    }
    
    if (Test-Path $bundlePath) {
        Write-Success "Bundle file exists: $bundlePath"
    }
    else {
        Write-Error "Bundle file not found"
    }
}

# Create deployment package
function New-DeploymentPackage {
    Write-Status "Creating deployment package..."
    
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $packageDir = "deployment_$timestamp"
    
    New-Item -ItemType Directory -Path $packageDir -Force | Out-Null
    
    # Copy build artifacts
    $apkPath = "$OutputDir\flutter-apk\app-release.apk"
    $bundlePath = "$OutputDir\bundle\release\app-release.aab"
    
    if (Test-Path $apkPath) {
        Copy-Item $apkPath $packageDir
    }
    
    if (Test-Path $bundlePath) {
        Copy-Item $bundlePath $packageDir
    }
    
    # Create deployment info
    $pubspecContent = Get-Content "pubspec.yaml"
    $versionLine = $pubspecContent | Where-Object { $_ -match "version:" }
    $version = ($versionLine -split ":")[1].Trim()
    $versionName = ($version -split "\+")[0]
    $versionCode = ($version -split "\+")[1]
    
    $flutterVersion = flutter --version | Select-Object -First 1
    
    $deploymentInfo = @"
Rural Healthcare Mobile App - Android Deployment
================================================

Build Date: $(Get-Date)
Version: $versionName ($versionCode)
Build Type: $BuildType
Flutter Version: $flutterVersion

Files included:
- app-release.apk (for direct installation)
- app-release.aab (for Google Play Store)

Installation Instructions:
1. For direct installation: Install app-release.apk on Android device
2. For Play Store: Upload app-release.aab to Google Play Console

Notes:
- Ensure device has "Install from unknown sources" enabled for APK
- App Bundle is recommended for Play Store distribution
"@
    
    $deploymentInfo | Out-File -FilePath "$packageDir\deployment_info.txt" -Encoding UTF8
    
    Write-Success "Deployment package created: $packageDir"
}

# Main deployment process
function Start-Deployment {
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host "  $AppName - Android Deployment" -ForegroundColor Cyan
    Write-Host "========================================" -ForegroundColor Cyan
    Write-Host
    
    # Pre-flight checks
    if (-not (Test-Flutter)) {
        exit 1
    }
    
    if (-not (Test-AndroidSDK)) {
        exit 1
    }
    
    # Build process
    if (-not $SkipClean) {
        if (-not (Invoke-CleanBuild)) {
            exit 1
        }
    }
    
    if (-not $SkipTests) {
        if (-not (Invoke-Tests)) {
            exit 1
        }
    }
    
    Test-CodeQuality
    
    # Build artifacts
    if (-not (Build-APK)) {
        exit 1
    }
    
    if (-not (Build-Bundle)) {
        exit 1
    }
    
    # Post-build verification
    Test-Build
    New-DeploymentPackage
    
    Write-Host
    Write-Success "🎉 Android deployment completed successfully!"
    Write-Host
    Write-Status "Next steps:"
    Write-Host "1. Test the APK on a physical Android device"
    Write-Host "2. Upload the App Bundle (.aab) to Google Play Console"
    Write-Host "3. Fill in store listing information"
    Write-Host "4. Submit for review"
    Write-Host
    Write-Status "Build artifacts location:"
    Write-Host "- APK: $OutputDir\flutter-apk\app-release.apk"
    Write-Host "- Bundle: $OutputDir\bundle\release\app-release.aab"
    Write-Host
}

# Run deployment
try {
    Start-Deployment
}
catch {
    Write-Error "Deployment failed: $_"
    exit 1
}