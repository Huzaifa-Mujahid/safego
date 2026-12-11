import { request } from './http';
import {
  appendMockEvent,
  getMockEvents,
  getMockJourney,
  mockPlaces,
  startMockJourney,
} from '../mocks/journeyMocks';

// Flip to true to run the journey flow without a backend.
const USE_MOCK = false;
const MOCK_DELAY_MS = 300;

function wait(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function notFound(message) {
  const error = new Error(message);
  error.status = 404;
  return error;
}

/** GET /api/places -> string[] */
export async function getPlaces() {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    return mockPlaces.slice();
  }
  return request('GET', '/api/places');
}

/** POST /api/journeys -> journey */
export async function startJourney(userId, start, destination, from = null, to = null) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    // "Nowhere" and same start/destination let the error state be tested.
    if (!start || !destination || start === destination || destination === 'Nowhere') {
      throw notFound('No route found');
    }
    return startMockJourney(userId, start, destination);
  }

  const body = { userId, start, destination };

  // Real coordinates switch the backend to OpenStreetMap routing.
  if (from && to) {
    body.startLat = from.lat;
    body.startLng = from.lng;
    body.destLat = to.lat;
    body.destLng = to.lng;
  }

  return request('POST', '/api/journeys', body, { timeoutMs: 30000 });
}

/** GET /api/journeys/{id} -> journey */
export async function getJourney(id) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    return getMockJourney();
  }
  return request('GET', `/api/journeys/${encodeURIComponent(id)}`);
}

/** POST /api/journeys/{id}/events -> { accepted, priority } */
export async function sendEvent(journeyId, eventType, place = null, note = null, coords = null) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    return appendMockEvent(eventType, place, note);
  }

  // The backend ignores empty fields, so only send them when present.
  const body = { eventType };
  if (place) body.place = place;
  if (note) body.note = note;
  if (coords) {
    body.latitude = coords.lat;
    body.longitude = coords.lng;
  }

  return request('POST', `/api/journeys/${encodeURIComponent(journeyId)}/events`, body);
}

/** GET /api/journeys/{id}/timeline -> events in processing order */
export async function getTimeline(journeyId) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    return getMockEvents();
  }
  return request('GET', `/api/journeys/${encodeURIComponent(journeyId)}/timeline`);
}
