@echo off
echo ========================================
echo   Rural Healthcare Mobile App Deployment
echo ========================================
echo.

cd /d "%~dp0"

echo Checking Flutter installation...
flutter --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: Flutter is not installed or not in PATH
    pause
    exit /b 1
)

echo Flutter is installed!
echo.

echo Choose deployment option:
echo 1. Android APK (for testing)
echo 2. Android App Bundle (for Play Store)
echo 3. Both Android builds
echo 4. Run app in debug mode
echo 5. Clean and rebuild
echo.

set /p choice="Enter your choice (1-5): "

if "%choice%"=="1" goto build_apk
if "%choice%"=="2" goto build_bundle
if "%choice%"=="3" goto build_both
if "%choice%"=="4" goto run_debug
if "%choice%"=="5" goto clean_rebuild

echo Invalid choice!
pause
exit /b 1

:build_apk
echo.
echo Building Android APK...
flutter build apk --release
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)
echo.
echo APK built successfully!
echo Location: build\app\outputs\flutter-apk\app-release.apk
goto end

:build_bundle
echo.
echo Building Android App Bundle...
flutter build appbundle --release
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)
echo.
echo App Bundle built successfully!
echo Location: build\app\outputs\bundle\release\app-release.aab
goto end

:build_both
echo.
echo Building Android APK...
flutter build apk --release
if errorlevel 1 (
    echo APK build failed!
    pause
    exit /b 1
)

echo.
echo Building Android App Bundle...
flutter build appbundle --release
if errorlevel 1 (
    echo App Bundle build failed!
    pause
    exit /b 1
)

echo.
echo Both builds completed successfully!
echo APK Location: build\app\outputs\flutter-apk\app-release.apk
echo Bundle Location: build\app\outputs\bundle\release\app-release.aab
goto end

:run_debug
echo.
echo Running app in debug mode...
echo Make sure you have a device connected or emulator running.
flutter run
goto end

:clean_rebuild
echo.
echo Cleaning previous builds...
flutter clean
flutter pub get

echo.
echo Choose what to build after cleaning:
echo 1. APK
echo 2. App Bundle
echo 3. Both
set /p rebuild_choice="Enter your choice (1-3): "

if "%rebuild_choice%"=="1" goto build_apk
if "%rebuild_choice%"=="2" goto build_bundle
if "%rebuild_choice%"=="3" goto build_both

echo Invalid choice!
pause
exit /b 1

:end
echo.
echo ========================================
echo   Deployment completed!
echo ========================================
echo.
echo Next steps:
echo - For APK: Install on Android device for testing
echo - For App Bundle: Upload to Google Play Console
echo.
pause