# Google Maps API Setup

The Rural Healthcare Platform integrates with Google Maps Places API to provide comprehensive healthcare facility search beyond the facilities stored in our database.

## Benefits of Google Maps Integration

- **Global Coverage**: Find healthcare facilities anywhere in the world
- **Real-time Data**: Access to current business hours, ratings, and contact information
- **Comprehensive Results**: Includes hospitals, clinics, pharmacies, dentists, and other healthcare providers
- **No Manual Data Entry**: Automatically discovers facilities without needing to manually add them to the database

## Setup Instructions

### 1. Get a Google Maps API Key

1. Go to the [Google Cloud Console](https://console.cloud.google.com/)
2. Create a new project or select an existing one
3. Enable the following APIs:
   - Places API
   - Maps JavaScript API (optional, for enhanced map features)
4. Create credentials (API Key)
5. Restrict the API key to your domain/IP for security

### 2. Configure the Application

Add your API key to `appsettings.json`:

```json
{
  "GoogleMaps": {
    "ApiKey": "YOUR_ACTUAL_API_KEY_HERE"
  }
}
```

### 3. API Key Restrictions (Recommended)

For security, restrict your API key:

1. **Application restrictions**: Restrict to your domain or IP addresses
2. **API restrictions**: Only allow Places API and Maps JavaScript API
3. **Usage limits**: Set daily quotas to control costs

### 4. Pricing Information

Google Places API pricing (as of 2024):
- **Nearby Search**: $32 per 1000 requests
- **Place Details**: $17 per 1000 requests
- **Free tier**: $200 monthly credit (covers ~6,250 nearby searches)

### 5. Testing Without API Key

The application will work without a Google Maps API key:
- Only system clinics (from database) will be shown
- No Google Places results will be displayed
- Users will see a message about limited results

## How It Works

### Search Process

1. **System Clinics**: First searches facilities in our database
2. **Google Places**: Then searches Google Maps for nearby healthcare facilities
3. **Combined Results**: Displays both sets of results with clear labeling
4. **Deduplication**: Removes duplicate facilities based on location proximity

### Healthcare Facility Types Searched

- Hospitals
- Doctors/Medical practices
- Pharmacies
- Physiotherapists
- Dentists
- Other healthcare providers

### Search Radius

- Configurable from 5km to 100km
- Google API searches in meters (converted automatically)
- Results filtered by actual distance to ensure accuracy

## Fallback Behavior

If Google Maps API is unavailable:
- Application continues to work with system clinics only
- No errors shown to users
- Graceful degradation of functionality
- OpenStreetMap integration (already implemented) provides additional coverage

## Development vs Production

### Development
- Use a development API key with localhost restrictions
- Monitor usage to avoid unexpected charges
- Test with various locations globally

### Production
- Use a production API key with proper domain restrictions
- Set up billing alerts in Google Cloud Console
- Monitor API usage and costs regularly
- Consider caching results to reduce API calls

## Security Best Practices

1. **Never commit API keys to version control**
2. **Use environment variables in production**
3. **Restrict API key to specific domains/IPs**
4. **Enable only required APIs**
5. **Set up usage quotas and billing alerts**
6. **Rotate API keys regularly**

## Environment Variables (Production)

Instead of appsettings.json, use environment variables:

```bash
export GoogleMaps__ApiKey="your_api_key_here"
```

Or in Docker:
```dockerfile
ENV GoogleMaps__ApiKey="your_api_key_here"
```

## Troubleshooting

### Common Issues

1. **No Google results showing**
   - Check if API key is configured
   - Verify API key has Places API enabled
   - Check browser console for API errors

2. **API quota exceeded**
   - Check Google Cloud Console usage
   - Increase quotas or implement caching
   - Consider reducing search frequency

3. **Invalid API key errors**
   - Verify API key is correct
   - Check API key restrictions
   - Ensure Places API is enabled

### Monitoring

Monitor these metrics:
- API request count
- API error rate
- Response times
- Cost per month
- User satisfaction with results

## Future Enhancements

Potential improvements:
- **Caching**: Cache Google Places results to reduce API calls
- **Favorites**: Allow users to save frequently accessed facilities
- **Reviews Integration**: Show Google reviews and ratings
- **Photos**: Display facility photos from Google Places
- **Real-time Updates**: Show current wait times or availability