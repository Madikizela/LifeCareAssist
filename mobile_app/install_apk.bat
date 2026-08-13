@echo off
echo ========================================
echo   Rural Healthcare Mobile App Installer
echo ========================================
echo.

echo Checking for connected Android devices...
adb devices

echo.
echo Available APK files:
if exist "build\app\outputs\flutter-apk\app-debug.apk" (
    echo 1. Debug APK: build\app\outputs\flutter-apk\app-debug.apk
    set debug_available=1
) else (
    set debug_available=0
)

if exist "build\app\outputs\flutter-apk\app-release.apk" (
    echo 2. Release APK: build\app\outputs\flutter-apk\app-release.apk
    set release_available=1
) else (
    set release_available=0
)

if exist "deployment_*\app-release.apk" (
    for %%f in (deployment_*\app-release.apk) do (
        echo 3. Deployment APK: %%f
        set deployment_apk=%%f
        set deployment_available=1
    )
) else (
    set deployment_available=0
)

echo.
if %debug_available%==0 if %release_available%==0 if %deployment_available%==0 (
    echo ERROR: No APK files found!
    echo Please build the app first using: flutter build apk
    pause
    exit /b 1
)

echo Choose which APK to install:
if %debug_available%==1 echo 1. Debug APK (for development)
if %release_available%==1 echo 2. Release APK (optimized)
if %deployment_available%==1 echo 3. Deployment APK (from deployment package)
echo 4. Exit

set /p choice="Enter your choice: "

if "%choice%"=="1" if %debug_available%==1 goto install_debug
if "%choice%"=="2" if %release_available%==1 goto install_release
if "%choice%"=="3" if %deployment_available%==1 goto install_deployment
if "%choice%"=="4" goto end

echo Invalid choice!
pause
exit /b 1

:install_debug
echo.
echo Installing Debug APK...
adb install -r "build\app\outputs\flutter-apk\app-debug.apk"
goto check_result

:install_release
echo.
echo Installing Release APK...
adb install -r "build\app\outputs\flutter-apk\app-release.apk"
goto check_result

:install_deployment
echo.
echo Installing Deployment APK...
adb install -r "%deployment_apk%"
goto check_result

:check_result
if errorlevel 1 (
    echo.
    echo Installation failed!
    echo.
    echo Possible solutions:
    echo 1. Make sure USB debugging is enabled on your device
    echo 2. Check if the device is properly connected
    echo 3. Try running: adb devices
    echo 4. Enable "Install from unknown sources" on your device
    echo.
) else (
    echo.
    echo ========================================
    echo   Installation completed successfully!
    echo ========================================
    echo.
    echo The Rural Healthcare Mobile App has been installed on your device.
    echo You can now find it in your app drawer.
    echo.
    echo To launch the app:
    echo - Look for "Rural Healthcare" in your apps
    echo - Or run: adb shell am start -n com.ruralhealthcare.rural_healthcare_mobile/.MainActivity
    echo.
)

:end
pause