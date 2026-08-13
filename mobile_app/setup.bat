@echo off
echo ========================================
echo   Rural Healthcare Mobile App Setup
echo ========================================
echo.

cd /d "%~dp0"

echo Checking Flutter installation...
flutter --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: Flutter is not installed!
    echo Please install Flutter from https://flutter.dev/docs/get-started/install
    pause
    exit /b 1
)

echo Flutter is installed!
echo.

echo Running Flutter Doctor...
flutter doctor

echo.
echo Installing dependencies...
flutter pub get

echo.
echo Checking for connected devices...
flutter devices

echo.
echo Running tests...
flutter test

echo.
echo Analyzing code...
flutter analyze

echo.
echo ========================================
echo   Setup completed!
echo ========================================
echo.
echo Your development environment is ready!
echo.
echo Next steps:
echo 1. Connect an Android device or start an emulator
echo 2. Run 'flutter run' to start development
echo 3. Use 'deploy.bat' when ready to build for production
echo.
pause