// Mock data in the exact shapes of the API contract (ARCHITECTURE.md section 6.6).
// USE_MOCK = true in journeyApi.js returns these after a short fake delay.

export const mockPlaces = ['Home', 'A', 'B', 'C', 'D', 'Uni'];

export const mockJourney = {
  id: 'J-101',
  userId: 'U-1',
  start: 'Home',
  destination: 'Uni',
  route: ['Home', 'B', 'D', 'Uni'],
  etaMinutes: 11,
  status: 'ACTIVE',
  createdAt: '2026-11-02T10:15:00Z',
};

// Seed timeline used when the demo journey is read before it is started.
export const mockTimeline = [
  { eventType: 'STARTED', priority: 3, place: 'Home', note: null, timestamp: '2026-11-02T10:15:00Z' },
  { eventType: 'LOCATION_UPDATE', priority: 3, place: 'B', note: null, timestamp: '2026-11-02T10:18:00Z' },
  { eventType: 'LOCATION_UPDATE', priority: 3, place: 'D', note: null, timestamp: '2026-11-02T10:22:00Z' },
  { eventType: 'IM_SAFE', priority: 3, place: 'D', note: 'Reached the bus stop', timestamp: '2026-11-02T10:23:00Z' },
  { eventType: 'ARRIVED', priority: 3, place: 'Uni', note: null, timestamp: '2026-11-02T10:26:00Z' },
];

export const mockEventResponse = { accepted: true, priority: 3 };

// ---- Live mock state (only touched when USE_MOCK = true in journeyApi.js) ----
// A module-level session lets sendEvent store events and getJourney reflect
// the new status (SOS / COMPLETED), exactly like the real backend.
let session = null;

function priorityFor(eventType) {
  if (eventType === 'SOS') return 1;
  if (eventType === 'SAFETY_CHECK' || eventType === 'DEVIATION') return 2;
  return 3;
}

function ensureSession() {
  if (!session) {
    session = {
      journey: { ...mockJourney, route: mockJourney.route.slice() },
      events: mockTimeline.map((event) => ({ ...event })),
    };
  }
  return session;
}

// Starts a fresh mock journey and clears the previous event log.
export function startMockJourney(userId, start, destination) {
  session = {
    journey: {
      ...mockJourney,
      userId: userId || mockJourney.userId,
      start,
      destination,
      route: mockJourney.route.slice(),
      status: 'ACTIVE',
      createdAt: new Date().toISOString(),
    },
    events: [],
  };
  return { ...session.journey, route: session.journey.route.slice() };
}

export function getMockJourney() {
  const { journey } = ensureSession();
  return { ...journey, route: journey.route.slice() };
}

export function appendMockEvent(eventType, place = null, note = null) {
  const current = ensureSession();
  const priority = priorityFor(eventType);

  current.events.push({
    eventType,
    priority,
    place: place || null,
    note: note || null,
    timestamp: new Date().toISOString(),
  });

  // Keep the mock journey status in sync with the events that were sent.
  if (eventType === 'SOS') current.journey.status = 'SOS';
  if (eventType === 'ARRIVED') current.journey.status = 'COMPLETED';

  return { accepted: true, priority };
}

export function getMockEvents() {
  return ensureSession().events.map((event) => ({ ...event }));
}
