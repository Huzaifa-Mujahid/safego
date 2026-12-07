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

// Events in processing (time) order.
export const mockTimeline = [
  { eventType: 'STARTED', priority: 3, place: 'Home', note: null, timestamp: '2026-11-02T10:15:00Z' },
  { eventType: 'LOCATION_UPDATE', priority: 3, place: 'B', note: null, timestamp: '2026-11-02T10:18:00Z' },
  { eventType: 'LOCATION_UPDATE', priority: 3, place: 'D', note: null, timestamp: '2026-11-02T10:22:00Z' },
  { eventType: 'IM_SAFE', priority: 3, place: 'D', note: 'Reached the bus stop', timestamp: '2026-11-02T10:23:00Z' },
  { eventType: 'ARRIVED', priority: 3, place: 'Uni', note: null, timestamp: '2026-11-02T10:26:00Z' },
];

export const mockEventResponse = { accepted: true, priority: 3 };
