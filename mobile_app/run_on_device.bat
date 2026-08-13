@echo off
echo ========================================
echo   Rural Healthcare Mobile App Runner
echo ========================================
echo.

echo Checking for connected devices...
flutter devices

echo.
echo Choose deployment option:
echo 1. Run on connected Android device (debug mode)
echo 2. Install APK on connected Android device
echo 3. Build and install APK
echo 4. Launch Android emulator and run
echo 5. Exit

set /p choice="Enter your choice (1-5): "

if "%choice%"=="1" goto run_debug
if "%choice%"=="2" goto install_apk
if "%choice%"=="3" goto build_and_install
if "%choice%"=="4" goto launch_emulator
if "%choice%"=="5" goto end

echo Invalid choice!
pause
exit /b 1

:run_debug
echo.
echo Running app in debug mode on connected device...
echo Make sure you have an Android device connected with USB debugging enabled.
echo.
flutter run
goto end

:install_apk
echo.
echo Installing APK on connected device...
call install_apk.bat
goto end

:build_and_install
echo.
echo Building APK and installing...
echo Step 1: Building APK...
flutter build apk --debug
if errorlevel 1 (
    echo Build failed!
    pause
    exit /b 1
)

echo Step 2: Installing APK...
adb install -r "build\app\outputs\flutter-apk\app-debug.apk"
if errorlevel 1 (
    echo Installation failed!
    echo Make sure USB debugging is enabled and device is connected.
    pause
    exit /b 1
)

echo.
echo ========================================
echo   App built and installed successfully!
echo ========================================
goto end

:launch_emulator
echo.
echo Launching Android emulator...
echo This may take a few minutes...

REM Try to start an emulator
flutter emulators --launch @Pixel_3a_API_30_x86
if errorlevel 1 (
    echo Failed to launch emulator. Trying alternative...
    flutter emulators --launch android
    if errorlevel 1 (
        echo No emulator available. Please create one in Android Studio.
        echo Go to Tools > AVD Manager > Create Virtual Device
        pause
        exit /b 1
    )
)

echo Waiting for emulator to start...
timeout /t 30 /nobreak

echo Running app on emulator...
flutter run
goto end

:end
echo.
echo Done!
pause