class ApiConfig {
  // Google Places API Configuration
  // To get your API key:
  // 1. Go to Google Cloud Console (https://console.cloud.google.com/)
  // 2. Create a new project or select existing one
  // 3. Enable Places API
  // 4. Create credentials (API Key)
  // 5. Restrict the key to Places API for security
  // 6. Replace the placeholder below with your actual API key
  
  static const String googlePlacesApiKey = 'YOUR_GOOGLE_PLACES_API_KEY_HERE';
  
  // For development/testing, you can use a demo mode that returns mock data
  static const bool useDemoMode = true; // Set to false when you have a real API key
}