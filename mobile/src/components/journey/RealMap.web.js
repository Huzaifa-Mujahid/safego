import { createElement, useCallback, useEffect, useMemo, useRef } from 'react';
import { buildMapHtml } from './mapHtml';

/**
 * OpenStreetMap view for the web build.
 * Leaflet runs inside an iframe, so live GPS updates are posted as messages
 * instead of rebuilding the map (which would make it flicker).
 */
export function RealMap({ route = [], live = null, height = 240 }) {
  const frameRef = useRef(null);

  // Re-render the iframe only when the route itself changes, not on every tick.
  const routeKey = JSON.stringify(route || []);
  const html = useMemo(() => buildMapHtml({ route }), [routeKey]);

  const post = useCallback((type, point) => {
    const frame = frameRef.current;
    if (!frame || !frame.contentWindow) return;
    frame.contentWindow.postMessage({ type, point }, '*');
  }, []);

  useEffect(() => {
    if (live) post('safego:live', live);
  }, [live, post]);

  return createElement('iframe', {
    ref: frameRef,
    title: 'Route map',
    srcDoc: html,
    onLoad: () => {
      if (live) post('safego:live', live);
    },
    style: {
      width: '100%',
      height,
      border: '0',
      borderRadius: 12,
      display: 'block',
      overflow: 'hidden',
    },
  });
}
