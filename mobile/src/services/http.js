// One place for every HTTP call. API files (journeyApi, historyApi, dashboardApi)
// must use request() and chartUrl() from here instead of calling fetch directly.

export const API_URL = process.env.EXPO_PUBLIC_API_URL ?? 'http://localhost:5000';

// Note: a real phone cannot use localhost. Put your laptop LAN IP in mobile/.env.
// Android emulator uses http://10.0.2.2:5000.

const REQUEST_TIMEOUT_MS = 10000;
const NETWORK_ERROR_MESSAGE = 'Server not reachable. Check Wi-Fi and the API address.';

/**
 * Sends an HTTP request and returns the parsed JSON body (null for 204).
 * Throws an Error with .status when the server returns a non-2xx response.
 * options.timeoutMs overrides the default timeout (real-map routes need longer).
 */
export async function request(method, path, body, options = {}) {
  const timeoutMs = options.timeoutMs ?? REQUEST_TIMEOUT_MS;
  const controller = new AbortController();
  const timer = setTimeout(() => controller.abort(), timeoutMs);

  try {
    const response = await fetch(`${API_URL}${path}`, {
      method,
      headers: { 'Content-Type': 'application/json' },
      body: body === undefined ? undefined : JSON.stringify(body),
      signal: controller.signal,
    });

    if (response.status === 204) return null;

    const raw = await response.text();
    let data = null;
    if (raw) {
      try {
        data = JSON.parse(raw);
      } catch {
        data = null;
      }
    }

    if (!response.ok) {
      const message = data && data.message ? data.message : `Request failed (${response.status})`;
      const error = new Error(message);
      error.status = response.status;
      throw error;
    }

    return data;
  } catch (error) {
    // Server errors already carry a status and a friendly message.
    if (error && error.status) throw error;
    throw new Error(NETWORK_ERROR_MESSAGE);
  } finally {
    clearTimeout(timer);
  }
}

/**
 * Builds a full image URL from a relative chart path returned by the API.
 * Absolute http(s) URLs are returned unchanged.
 */
export function chartUrl(relativePath) {
  if (!relativePath) return '';
  if (/^https?:\/\//i.test(relativePath)) return relativePath;
  return `${API_URL}${relativePath.startsWith('/') ? '' : '/'}${relativePath}`;
}
