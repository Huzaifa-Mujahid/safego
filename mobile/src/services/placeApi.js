import { request } from './http';

// The server may wait for a public geocoder, so allow more time.
const SEARCH_TIMEOUT_MS = 20000;
const ROUTE_TIMEOUT_MS = 30000;

/**
 * GET /api/geo/search?q=... -> [{ name, label, lat, lng }]
 *
 * local = true answers from the server's built-in index without any network
 * call to OpenStreetMap. Use it on every keystroke, then call again without it
 * to merge in real geocoder results.
 */
export async function searchPlaces(query, limit = 8, options = {}) {
  const q = encodeURIComponent(query || '');
  const local = options.local ? '&local=true' : '';
  return request('GET', `/api/geo/search?q=${q}&limit=${limit}${local}`, undefined, {
    timeoutMs: SEARCH_TIMEOUT_MS,
  });
}

/** GET /api/geo/reverse -> { name, label, lat, lng } for a GPS point. */
export async function reverseGeocode(lat, lng) {
  return request('GET', `/api/geo/reverse?lat=${lat}&lng=${lng}`, undefined, {
    timeoutMs: SEARCH_TIMEOUT_MS,
  });
}

/** POST /api/routes -> { geometry, distanceMeters, etaMinutes, nodes, edges, algorithmMs } */
export async function planRoute(from, to) {
  return request(
    'POST',
    '/api/routes',
    {
      fromLat: from.lat,
      fromLng: from.lng,
      toLat: to.lat,
      toLng: to.lng,
    },
    { timeoutMs: ROUTE_TIMEOUT_MS }
  );
}
