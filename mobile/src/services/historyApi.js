import { request } from './http';
import { mockHistory, mockHistoryTimeline } from '../mocks/historyMocks';

const USE_MOCK = false;
const MOCK_DELAY_MS = 350;

function wait(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

function toDateOnly(value) {
  if (!value) return '';
  return String(value).slice(0, 10);
}

function matchesPlace(journey, place) {
  const needle = place.trim().toLowerCase();
  if (!needle) return true;
  const values = [journey.start, journey.destination, ...(journey.route || [])];
  return values.some((item) => String(item).toLowerCase().includes(needle));
}

function applyHistoryFilters(journeys, { sort = 'newest', date = '', place = '' } = {}) {
  let result = journeys.slice();

  if (date) {
    result = result.filter((journey) => toDateOnly(journey.createdAt) === date);
  }

  if (place) {
    result = result.filter((journey) => matchesPlace(journey, place));
  }

  result.sort((a, b) => {
    const diff = new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime();
    return sort === 'oldest' ? diff : -diff;
  });

  return result;
}

function buildHistoryPath({ userId, sort, date, place }) {
  const params = new URLSearchParams();
  if (userId) params.set('userId', userId);
  if (sort) params.set('sort', sort);
  if (date) params.set('date', date);
  if (place) params.set('place', place);
  const query = params.toString();
  return `/api/journeys${query ? `?${query}` : ''}`;
}

export async function getHistory({ userId, sort = 'newest', date = '', place = '' } = {}) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    const forUser = mockHistory.filter((journey) => !userId || journey.userId === userId);
    return applyHistoryFilters(forUser, { sort, date, place });
  }

  return request('GET', buildHistoryPath({ userId, sort, date, place }));
}

export async function getJourneyTimeline(journeyId) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    const journey = mockHistory.find((item) => item.id === journeyId);
    if (!journey) {
      const error = new Error('Journey not found');
      error.status = 404;
      throw error;
    }
    return mockHistoryTimeline.map((event) => ({ ...event }));
  }

  return request('GET', `/api/journeys/${encodeURIComponent(journeyId)}/timeline`);
}

export async function getJourneyById(journeyId) {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    const journey = mockHistory.find((item) => item.id === journeyId);
    if (!journey) {
      const error = new Error('Journey not found');
      error.status = 404;
      throw error;
    }
    return { ...journey };
  }

  return request('GET', `/api/journeys/${encodeURIComponent(journeyId)}`);
}
