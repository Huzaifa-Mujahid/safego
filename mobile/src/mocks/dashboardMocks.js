// Mock data in the exact shapes of the API contract (ARCHITECTURE.md section 6.6).
// Chart urls are absolute placeholder images; the real backend returns relative
// paths like "/charts/sos_per_hour.png" and the app builds the full url with chartUrl().

export const mockDashboard = {
  generatedAt: '2026-12-05T10:30:00Z',
  insights: [
    'SOS events peak between 22:00 and 23:00.',
    'Place C has the highest number of SOS events.',
    'The average ETA is about 14 minutes.',
  ],
  charts: [
    {
      name: 'sos_per_hour',
      title: 'SOS events per hour',
      url: 'https://picsum.photos/seed/safego-sos/800/600',
    },
    {
      name: 'journeys_per_day',
      title: 'Journeys per day',
      url: 'https://picsum.photos/seed/safego-journeys/800/600',
    },
    {
      name: 'risky_places',
      title: 'Riskiest places',
      url: 'https://picsum.photos/seed/safego-places/800/600',
    },
  ],
};
