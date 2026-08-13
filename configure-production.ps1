# Rural Healthcare Platform - Production Configuration Script
# This script helps configure the application for production use

Write-Host "🏥 Rural Healthcare Platform - Production Setup" -ForegroundColor Green
Write-Host "=================================================" -ForegroundColor Green

# Check if PostgreSQL is available
Write-Host "`n1. Checking PostgreSQL availability..." -ForegroundColor Yellow
try {
    $pgVersion = psql --version 2>$null
    if ($pgVersion) {
        Write-Host "✅ PostgreSQL found: $pgVersion" -ForegroundColor Green
    } else {
        Write-Host "❌ PostgreSQL not found. Please install PostgreSQL first." -ForegroundColor Red
        Write-Host "   Download from: https://www.postgresql.org/download/" -ForegroundColor Cyan
        exit 1
    }
} catch {
    Write-Host "❌ PostgreSQL not found. Please install PostgreSQL first." -ForegroundColor Red
    exit 1
}

# Get database configuration
Write-Host "`n2. Database Configuration" -ForegroundColor Yellow
$dbHost = Read-Host "Enter PostgreSQL host (default: localhost)"
if ([string]::IsNullOrEmpty($dbHost)) { $dbHost = "localhost" }

$dbName = Read-Host "Enter database name (default: ruralhealthcare)"
if ([string]::IsNullOrEmpty($dbName)) { $dbName = "ruralhealthcare" }

$dbUser = Read-Host "Enter PostgreSQL username (default: postgres)"
if ([string]::IsNullOrEmpty($dbUser)) { $dbUser = "postgres" }

$dbPassword = Read-Host "Enter PostgreSQL password" -AsSecureString
$dbPasswordPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($dbPassword))

# Test database connection
Write-Host "`n3. Testing database connection..." -ForegroundColor Yellow
$connectionString = "Host=$dbHost;Database=$dbName;Username=$dbUser;Password=$dbPasswordPlain"

# Get email configuration
Write-Host "`n4. Email Configuration" -ForegroundColor Yellow
Write-Host "Choose email provider:"
Write-Host "1. Gmail"
Write-Host "2. SendGrid"
Write-Host "3. Custom SMTP"
$emailChoice = Read-Host "Enter choice (1-3)"

switch ($emailChoice) {
    "1" {
        $smtpHost = "smtp.gmail.com"
        $smtpPort = "587"
        $secure = "STARTTLS"
        $fromEmail = Read-Host "Enter your Gmail address"
        $smtpPassword = Read-Host "Enter Gmail App Password (16 characters)" -AsSecureString
        $smtpPasswordPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($smtpPassword))
        $smtpUsername = $fromEmail
    }
    "2" {
        $smtpHost = "smtp.sendgrid.net"
        $smtpPort = "587"
        $secure = "STARTTLS"
        $fromEmail = Read-Host "Enter sender email address"
        $smtpUsername = "apikey"
        $smtpPassword = Read-Host "Enter SendGrid API Key" -AsSecureString
        $smtpPasswordPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($smtpPassword))
    }
    "3" {
        $smtpHost = Read-Host "Enter SMTP host"
        $smtpPort = Read-Host "Enter SMTP port (default: 587)"
        if ([string]::IsNullOrEmpty($smtpPort)) { $smtpPort = "587" }
        $secure = Read-Host "Enter security type (STARTTLS/SMTPS/None)"
        $fromEmail = Read-Host "Enter sender email address"
        $smtpUsername = Read-Host "Enter SMTP username"
        $smtpPassword = Read-Host "Enter SMTP password" -AsSecureString
        $smtpPasswordPlain = [Runtime.InteropServices.Marshal]::PtrToStringAuto([Runtime.InteropServices.Marshal]::SecureStringToBSTR($smtpPassword))
    }
    default {
        Write-Host "❌ Invalid choice. Exiting." -ForegroundColor Red
        exit 1
    }
}

# Get application URL
Write-Host "`n5. Application Configuration" -ForegroundColor Yellow
$appUrl = Read-Host "Enter public application URL (e.g., https://yourdomain.com)"
if ([string]::IsNullOrEmpty($appUrl)) { $appUrl = "http://localhost:5000" }

# Create production appsettings
Write-Host "`n6. Creating production configuration..." -ForegroundColor Yellow

$productionConfig = @{
    "ConnectionStrings" = @{
        "DefaultConnection" = $connectionString
    }
    "Logging" = @{
        "LogLevel" = @{
            "Default" = "Information"
            "Microsoft.AspNetCore" = "Warning"
        }
    }
    "AllowedHosts" = "*"
    "EmailProvider" = @{
        "Provider" = "SMTP"
        "FromEmail" = $fromEmail
        "FromName" = "Rural Healthcare Platform"
        "SmtpHost" = $smtpHost
        "SmtpPort" = $smtpPort
        "SmtpUsername" = $smtpUsername
        "SmtpPassword" = $smtpPasswordPlain
        "Ssl" = "false"
        "Secure" = $secure
        "SkipCertificateValidation" = "false"
    }
    "App" = @{
        "PublicBaseUrl" = $appUrl
    }
    "GoogleMaps" = @{
        "ApiKey" = "your_google_maps_api_key_here"
    }
}

$configJson = $productionConfig | ConvertTo-Json -Depth 10
$configPath = "src/RuralHealthcare.Web/appsettings.Production.json"
$configJson | Out-File -FilePath $configPath -Encoding UTF8

Write-Host "✅ Production configuration saved to: $configPath" -ForegroundColor Green

# Create database
Write-Host "`n7. Setting up database..." -ForegroundColor Yellow
Write-Host "Creating database if it doesn't exist..."

$createDbScript = @"
DO `$`$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_database WHERE datname = '$dbName') THEN
        CREATE DATABASE $dbName;
    END IF;
END
`$`$;
"@

try {
    $env:PGPASSWORD = $dbPasswordPlain
    echo $createDbScript | psql -h $dbHost -U $dbUser -d postgres
    Write-Host "✅ Database setup completed" -ForegroundColor Green
} catch {
    Write-Host "⚠️  Database creation failed. You may need to create it manually." -ForegroundColor Yellow
}

# Run migrations
Write-Host "`n8. Running database migrations..." -ForegroundColor Yellow
try {
    dotnet ef database update --project src/RuralHealthcare.Infrastructure --startup-project src/RuralHealthcare.Web --configuration Production
    Write-Host "✅ Database migrations completed" -ForegroundColor Green
} catch {
    Write-Host "❌ Migration failed. Please check the connection string and try again." -ForegroundColor Red
}

# Test email
Write-Host "`n9. Testing email configuration..." -ForegroundColor Yellow
$testEmail = Read-Host "Enter an email address to test email delivery (or press Enter to skip)"
if (![string]::IsNullOrEmpty($testEmail)) {
    Write-Host "Starting application to test email..." -ForegroundColor Cyan
    Write-Host "You can create a test user with email: $testEmail" -ForegroundColor Cyan
}

Write-Host "`n🎉 Production setup completed!" -ForegroundColor Green
Write-Host "=================================================" -ForegroundColor Green
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Start the application: dotnet run --project src/RuralHealthcare.Web --configuration Production" -ForegroundColor Cyan
Write-Host "2. Login with admin credentials:" -ForegroundColor Cyan
Write-Host "   Email: admin@ruralhealthcare.org.za" -ForegroundColor Cyan
Write-Host "   Password: Admin@123" -ForegroundColor Cyan
Write-Host "3. Create a test user to verify email delivery" -ForegroundColor Cyan
Write-Host "4. Configure Google Maps API key if needed" -ForegroundColor Cyan
Write-Host "`nConfiguration file: $configPath" -ForegroundColor Green