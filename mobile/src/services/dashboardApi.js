import { request } from './http';
import { mockDashboard } from '../mocks/dashboardMocks';

const USE_MOCK = false;
const MOCK_DELAY_MS = 350;

function wait(ms) {
  return new Promise((resolve) => setTimeout(resolve, ms));
}

// Keep the screen safe from a missing/partial payload.
function normalizeDashboard(data) {
  return {
    generatedAt: data?.generatedAt ?? null,
    insights: Array.isArray(data?.insights) ? data.insights : [],
    charts: Array.isArray(data?.charts) ? data.charts : [],
  };
}

/**
 * Loads the dashboard payload:
 * { generatedAt: string | null, insights: string[], charts: [{ name, title, url }] }
 * `chart.url` is relative; build the full image address with chartUrl() from http.js.
 */
export async function getDashboard() {
  if (USE_MOCK) {
    await wait(MOCK_DELAY_MS);
    return normalizeDashboard({ ...mockDashboard, generatedAt: new Date().toISOString() });
  }

  const data = await request('GET', '/api/dashboard/charts');
  return normalizeDashboard(data);
}
