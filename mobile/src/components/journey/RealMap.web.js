import { createElement, useCallback, useEffect, useMemo, useRef } from 'react';
import { buildMapHtml } from './mapHtml';

/**
 * Journey map for the web build.
 * The page inside the iframe draws with Mapbox when EXPO_PUBLIC_MAPBOX_TOKEN is
 * set (and with OpenStreetMap otherwise). It is only a renderer: the route is
 * the geometry our Dijkstra chose on the backend.
 * Live GPS updates are posted as messages instead of rebuilding the map, which
 * would make it flicker.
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
