# Email Configuration Guide

## Quick Setup for Real Email Delivery

The Rural Healthcare Platform is now running with SQLite database and ready for email configuration.

### Current Status:
✅ Application running on: http://localhost:5000
✅ Database: SQLite (ruralhealthcare.db) - Single database solution
✅ Default admin account created
✅ Sample data seeded

### Why SQLite?
- **Simple**: No separate database server to install or manage
- **Portable**: Database file can be easily backed up and moved
- **Reliable**: Perfect for small to medium healthcare facilities
- **Zero Configuration**: Works out of the box

### Email Configuration Steps:

1. **Create a Gmail Account for the System** (recommended):
   - Create a new Gmail account: `ruralhealthcare.notifications@gmail.com`
   - Or use your existing Gmail account

2. **Enable 2-Factor Authentication**:
   - Go to Google Account settings
   - Enable 2-factor authentication

3. **Generate App Password**:
   - Go to: https://myaccount.google.com/apppasswords
   - Select "Mail" and generate a 16-character app password
   - Copy this password

4. **Update Configuration**:
   - Open: `src/RuralHealthcare.Web/appsettings.json`
   - Replace `CONFIGURE_YOUR_GMAIL_APP_PASSWORD_HERE` with your app password
   - Update the email address if using a different Gmail account

5. **Restart Application**:
   ```bash
   # Stop current application (Ctrl+C)
   dotnet run --project src/RuralHealthcare.Web
   ```

### Test Email Delivery:

1. **Login as Admin**:
   - URL: http://localhost:5000/login
   - Email: `admin@ruralhealthcare.org.za`
   - Password: `Admin@123`

2. **Create Test User**:
   - Go to Admin → Users → Create User
   - Enter Sbusiso's details:
     - Email: `Madikizela21517799@gmail.com`
     - First Name: `Sbusiso`
     - Last Name: `Madikizela`
     - Role: `System Admin`
   - Click Create User

3. **Check Email**:
   - The system will send a welcome email with login credentials
   - Check Sbusiso's Gmail inbox

### Alternative Email Providers:

If you prefer not to use Gmail, you can configure other SMTP providers:

**SendGrid**:
```json
{
  "SmtpHost": "smtp.sendgrid.net",
  "SmtpPort": "587",
  "SmtpUsername": "apikey",
  "SmtpPassword": "your_sendgrid_api_key"
}
```

**Outlook/Hotmail**:
```json
{
  "SmtpHost": "smtp-mail.outlook.com",
  "SmtpPort": "587",
  "SmtpUsername": "your_email@outlook.com",
  "SmtpPassword": "your_password"
}
```

### Troubleshooting:

- **Email not sending**: Check app password is correct
- **Authentication failed**: Ensure 2FA is enabled and app password is used
- **Connection timeout**: Check firewall/antivirus settings

### Production Deployment:

SQLite is suitable for production use in small to medium healthcare facilities. For larger deployments:
- **Backup**: Regular backups of ruralhealthcare.db file
- **Performance**: SQLite handles thousands of patients efficiently
- **Scaling**: If you need multiple servers, consider PostgreSQL later

### Current Configuration:
- **Database**: SQLite (production-ready)
- **Email**: Gmail SMTP (configure app password)
- **Application**: http://localhost:5000