export const environment = {
  production: false,
  apiUrl: 'http://localhost:5000/api',
  hubUrl: 'http://localhost:5000/hubs/garage',
  // Used to build a Google Maps "universal" directions link that opens the app
  // on mobile or the web UI on desktop - this is the honest fallback per spec
  // section 12 since browsers can't drive turn-by-turn navigation directly.
  googleMapsDirectionsBase: 'https://www.google.com/maps/dir/?api=1'
};
