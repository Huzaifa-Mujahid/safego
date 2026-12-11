import { useEffect, useMemo, useRef } from 'react';
import { WebView } from 'react-native-webview';
import { buildMapHtml } from './mapHtml';

/**
 * OpenStreetMap view for iOS/Android.
 * Same Leaflet page as the web build, rendered inside a WebView.
 * Live GPS updates are injected as JavaScript calls, so no reload is needed.
 */
export function RealMap({ route = [], live = null, height = 240 }) {
  const webRef = useRef(null);

  const routeKey = JSON.stringify(route || []);
  const html = useMemo(() => buildMapHtml({ route }), [routeKey]);

  useEffect(() => {
    if (!live || !webRef.current) return;
    webRef.current.injectJavaScript(
      `placeLive({ lat: ${live.lat}, lng: ${live.lng} }, false); true;`
    );
  }, [live]);

  return (
    <WebView
      ref={webRef}
      originWhitelist={['*']}
      source={{ html }}
      style={{ height, borderRadius: 12, overflow: 'hidden' }}
      javaScriptEnabled
      domStorageEnabled
      scrollEnabled={false}
    />
  );
}
