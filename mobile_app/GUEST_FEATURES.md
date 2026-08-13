# Guest Screen Features

The Guest Screen provides essential healthcare services for users who don't have accounts in the system. This is particularly important for rural areas where not everyone may be registered patients.

## Features

### 1. Emergency Services
- **Emergency Call Form**: Allows guests to report medical emergencies
- **Anonymous Calls**: Option to make anonymous emergency calls
- **Location Services**: Automatic GPS location capture
- **Direct Emergency Dialing**: Quick access to call 10177

### 2. Healthcare Services
- **Find Nearest Clinic**: Locate nearby healthcare facilities using GPS
- **Health Information**: Emergency procedures and first aid tips

### 3. Staff Access
- **Login Option**: Healthcare staff can sign in to access full features

## Emergency Call Form

The emergency form collects:
- Emergency type (medical, accident, fire, other)
- Priority level (critical, high, medium, low)
- Location (GPS coordinates + description)
- Description of the emergency
- Caller information (optional for anonymous calls)

## Nearest Clinics

Shows:
- Clinic name and address
- Distance from user's location
- Contact information
- Available services
- Directions via Google Maps

## Health Information

Provides guidance on:
- Emergency procedures
- First aid basics
- When to seek help
- Emergency contact numbers

## Technical Implementation

### Mobile App (Flutter)
- `GuestScreen`: Main guest interface
- `GuestEmergencyForm`: Emergency call form
- `NearestClinicsSheet`: Clinic finder
- `HealthInformationSheet`: Health information display

### Backend API
- `POST /api/emergency`: Create emergency calls (no auth required)
- `GET /api/clinics/nearest`: Find nearest clinics (no auth required)

### Key Features
- Works without authentication
- Offline support with cached data
- GPS location services
- Phone dialing integration
- Maps integration for directions

## Usage Flow

1. **App Launch**: Guest screen appears first
2. **Emergency**: User can immediately report emergencies
3. **Find Help**: Locate nearest healthcare facilities
4. **Get Information**: Access health and emergency information
5. **Staff Login**: Healthcare workers can sign in for full access

This ensures that essential healthcare services are accessible to everyone, even without an account.