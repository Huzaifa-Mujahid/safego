import { request } from './http';

// Real routes call OpenStreetMap (OSRM) on the server, so allow more time.
const ROUTE_TIMEOUT_MS = 30000;

/**
 * GET /api/geo/search?q=... -> [{ name, label, lat, lng }]
 * An empty query returns the server's curated list.
 */
export async function searchPlaces(query, limit = 6) {
  const q = encodeURIComponent(query || '');
  return request('GET', `/api/geo/search?q=${q}&limit=${limit}`);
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
