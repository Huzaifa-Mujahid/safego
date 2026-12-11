import * as Location from 'expo-location';

/**
 * Position tracking.
 *
 * Uses the device GPS (expo-location). On the web build Expo forwards these
 * calls to the browser Geolocation API, so the same code works in the browser,
 * in Expo Go and in a native build.
 */

/** Asks for permission once and returns the current position. */
export async function getCurrentPosition() {
  const permission = await Location.requestForegroundPermissionsAsync();
  if (permission.status !== 'granted') {
    throw new Error('Location permission was denied.');
  }

  const position = await Location.getCurrentPositionAsync({
    accuracy: Location.Accuracy.Balanced,
  });

  return toPoint(position);
}

/**
 * Watches the position. Returns a subscription with .remove(), or null when
 * permission is denied. Called again every few seconds / metres.
 */
export async function watchPosition(onChange, onError) {
  const permission = await Location.requestForegroundPermissionsAsync();
  if (permission.status !== 'granted') {
    onError?.(new Error('Location permission was denied.'));
    return null;
  }

  return Location.watchPositionAsync(
    {
      accuracy: Location.Accuracy.Balanced,
      timeInterval: 5000,
      distanceInterval: 10,
    },
    (position) => onChange(toPoint(position))
  );
}

/** Haversine distance in metres between two { lat, lng } points. */
export function distanceMeters(a, b) {
  if (!a || !b) return 0;

  const earthRadius = 6371000;
  const toRad = (deg) => (deg * Math.PI) / 180;

  const dLat = toRad(b.lat - a.lat);
  const dLng = toRad(b.lng - a.lng);

  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(toRad(a.lat)) * Math.cos(toRad(b.lat)) * Math.sin(dLng / 2) ** 2;

  return 2 * earthRadius * Math.asin(Math.min(1, Math.sqrt(h)));
}

function toPoint(position) {
  return {
    lat: position.coords.latitude,
    lng: position.coords.longitude,
    accuracy: position.coords.accuracy,
  };
}
