// Builds the HTML for the journey map.
//
// DISPLAY ONLY. The polyline drawn here is the geometry that our own
// RouteFinder (Dijkstra) chose on the backend. No Mapbox Directions call is
// made anywhere in the app, so the routing algorithm stays ours.
//
// Provider selection:
//   EXPO_PUBLIC_MAPBOX_TOKEN set  -> Mapbox GL (Mapbox cartography)
//   token empty or rejected       -> plain OpenStreetMap raster tiles
//
// The fallback is automatic: a missing, invalid or rate-limited token (or a
// device without WebGL) never leaves a blank box during a demo.

const MAPBOX_CSS = 'https://api.mapbox.com/mapbox-gl-js/v3.8.0/mapbox-gl.css';
const MAPBOX_JS = 'https://api.mapbox.com/mapbox-gl-js/v3.8.0/mapbox-gl.js';

const LEAFLET_CSS = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';
const LEAFLET_JS = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';

const DEFAULT_STYLE = 'mapbox://styles/mapbox/streets-v12';

// Same palette as the app (see src/theme/colors.js).
const ROUTE_COLOR = '#0B1F4B';
const START_COLOR = '#1F7A4D';
const END_COLOR = '#B3261E';

const ISLAMABAD = [73.0479, 33.6844];

export function buildMapHtml({ route = [], live = null }) {
  const points = route
    .filter((p) => p && typeof p.lat === 'number' && typeof p.lng === 'number')
    .map((p) => [p.lat, p.lng]);

  const token = String(process.env.EXPO_PUBLIC_MAPBOX_TOKEN ?? '').trim();
  const style = String(process.env.EXPO_PUBLIC_MAPBOX_STYLE ?? DEFAULT_STYLE).trim() || DEFAULT_STYLE;
  const provider = token ? 'mapbox' : 'osm';

  const data = JSON.stringify({ points, live });

  return provider === 'mapbox'
    ? mapboxOrOsmPage({ provider, token, style, data })
    : mapboxOrOsmPage({ provider, token: '', style, data });
}

/**
 * One page, two providers. Leaflet is loaded directly when no token exists;
 * when a token exists Mapbox GL boots first and hands over to Leaflet if it
 * cannot start, so the container is never empty.
 */
function mapboxOrOsmPage({ provider, token, style, data }) {
  const isMapbox = provider === 'mapbox';

  const providerCss = isMapbox
    ? `<link rel="stylesheet" href="${MAPBOX_CSS}" />`
    : `<link rel="stylesheet" href="${LEAFLET_CSS}" />`;

  const providerScript = isMapbox
    ? `<script src="${MAPBOX_JS}"></script>`
    : `<script src="${LEAFLET_JS}"></script>`;

  return `<!doctype html>
<html>
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1" />
  ${providerCss}
  <style>
    html, body, #map { margin: 0; padding: 0; height: 100%; width: 100%; background: #E6F0FF; }
    .leaflet-control-attribution, .mapboxgl-ctrl-attrib { font-size: 9px; }
    #banner {
      position: absolute; left: 8px; bottom: 22px; z-index: 5;
      max-width: 70%;
      background: rgba(11, 31, 75, 0.86); color: #FFFFFF;
      font: 10px/1.45 -apple-system, "Segoe UI", Roboto, sans-serif;
      padding: 4px 8px; border-radius: 6px;
      pointer-events: none;
    }
  </style>
</head>
<body>
  <div id="map"></div>
  <div id="banner" hidden></div>
  ${providerScript}
  <script>
    var data = ${data};
    var provider = ${JSON.stringify(provider)};
    var token = ${JSON.stringify(token)};
    var styleUrl = ${JSON.stringify(style)};

    var map = null;          // Mapbox GL map
    var mapReady = false;
    var fallbackStarted = false;
    var pendingLive = data.live || null;

    var osmMap = null;       // Leaflet map, used when Mapbox is unavailable
    var osmLiveMarker = null;

    function banner(text) {
      var el = document.getElementById('banner');
      if (!el) return;
      el.textContent = text;
      el.hidden = false;
    }

    // ---------------------------------------------------------------
    // Shared drawing data (GeoJSON: longitude first, then latitude)
    // ---------------------------------------------------------------
    function featureCollection(live) {
      var list = [];
      var p = data.points;

      if (p.length > 1) {
        list.push({
          type: 'Feature',
          properties: { kind: 'route' },
          geometry: {
            type: 'LineString',
            coordinates: p.map(function (x) { return [x[1], x[0]]; })
          }
        });
      }

      if (p.length > 0) {
        list.push({
          type: 'Feature',
          properties: { kind: 'start' },
          geometry: { type: 'Point', coordinates: [p[0][1], p[0][0]] }
        });
      }

      if (p.length > 1) {
        list.push({
          type: 'Feature',
          properties: { kind: 'end' },
          geometry: { type: 'Point', coordinates: [p[p.length - 1][1], p[p.length - 1][0]] }
        });
      }

      if (live) {
        list.push({
          type: 'Feature',
          properties: { kind: 'live' },
          geometry: { type: 'Point', coordinates: [live.lng, live.lat] }
        });
      }

      return { type: 'FeatureCollection', features: list };
    }

    // ---------------------------------------------------------------
    // Mapbox GL
    // ---------------------------------------------------------------
    function startMapbox() {
      if (typeof mapboxgl === 'undefined' || !token) {
        useOsm('Map library could not load');
        return;
      }

      mapboxgl.accessToken = token;

      try {
        map = new mapboxgl.Map({
          container: 'map',
          style: styleUrl,
          center: ${JSON.stringify(ISLAMABAD)},
          zoom: 11.5,
          attributionControl: true,
          dragRotate: false,
          pitchWithRotate: false,
          touchPitch: false
        });
      } catch (err) {
        map = null;
        useOsm('This device cannot draw the Mapbox map');
        return;
      }

      // Any error before the first successful load means the token or the
      // network is unusable, so switch to OpenStreetMap tiles.
      map.on('error', function () {
        if (!mapReady) useOsm('Mapbox is not available');
      });

      map.on('load', function () {
        mapReady = true;
        addMapboxLayers();
        fitMapbox();
        if (pendingLive) placeLive(pendingLive, false);
      });
    }

    function addMapboxLayers() {
      map.addSource('safego', { type: 'geojson', data: featureCollection(pendingLive) });

      map.addLayer({
        id: 'route-casing',
        type: 'line',
        source: 'safego',
        filter: ['==', ['get', 'kind'], 'route'],
        layout: { 'line-cap': 'round', 'line-join': 'round' },
        paint: { 'line-color': '#FFFFFF', 'line-width': 9, 'line-opacity': 0.9 }
      });

      map.addLayer({
        id: 'route-line',
        type: 'line',
        source: 'safego',
        filter: ['==', ['get', 'kind'], 'route'],
        layout: { 'line-cap': 'round', 'line-join': 'round' },
        paint: { 'line-color': ${JSON.stringify(ROUTE_COLOR)}, 'line-width': 5, 'line-opacity': 0.95 }
      });

      map.addLayer({
        id: 'start-dot',
        type: 'circle',
        source: 'safego',
        filter: ['==', ['get', 'kind'], 'start'],
        paint: {
          'circle-radius': 7,
          'circle-color': ${JSON.stringify(START_COLOR)},
          'circle-stroke-width': 2,
          'circle-stroke-color': '#FFFFFF'
        }
      });

      map.addLayer({
        id: 'end-dot',
        type: 'circle',
        source: 'safego',
        filter: ['==', ['get', 'kind'], 'end'],
        paint: {
          'circle-radius': 7,
          'circle-color': ${JSON.stringify(END_COLOR)},
          'circle-stroke-width': 2,
          'circle-stroke-color': '#FFFFFF'
        }
      });

      map.addLayer({
        id: 'live-dot',
        type: 'circle',
        source: 'safego',
        filter: ['==', ['get', 'kind'], 'live'],
        paint: {
          'circle-radius': 8,
          'circle-color': '#FFFFFF',
          'circle-stroke-width': 3,
          'circle-stroke-color': ${JSON.stringify(ROUTE_COLOR)}
        }
      });
    }

    function fitMapbox() {
      var p = data.points;

      if (p.length > 1) {
        var bounds = new mapboxgl.LngLatBounds();
        p.forEach(function (x) { bounds.extend([x[1], x[0]]); });
        map.fitBounds(bounds, { padding: 28, animate: false, maxZoom: 16 });
      } else if (p.length === 1) {
        map.jumpTo({ center: [p[0][1], p[0][0]], zoom: 15.5 });
      }
    }

    // ---------------------------------------------------------------
    // OpenStreetMap fallback (Leaflet)
    // ---------------------------------------------------------------
    function useOsm(reason) {
      if (fallbackStarted) return;
      fallbackStarted = true;

      try {
        if (map) map.remove();
      } catch (err) {}

      map = null;
      mapReady = false;

      var host = document.getElementById('map');
      if (host) host.innerHTML = '';
      if (reason) banner(reason + ' - showing OpenStreetMap');

      if (window.L) {
        renderOsm();
        return;
      }

      var link = document.createElement('link');
      link.rel = 'stylesheet';
      link.href = ${JSON.stringify(LEAFLET_CSS)};
      document.head.appendChild(link);

      var script = document.createElement('script');
      script.src = ${JSON.stringify(LEAFLET_JS)};
      script.onload = function () {
        if (window.L) renderOsm();
      };
      document.head.appendChild(script);
    }

    function renderOsm() {
      osmMap = L.map('map', {
        zoomControl: false,
        attributionControl: true,
        dragging: true,
        scrollWheelZoom: false,
        doubleClickZoom: false,
        boxZoom: false,
        keyboard: false
      });

      L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; OpenStreetMap contributors'
      }).addTo(osmMap);

      var p = data.points;

      if (p.length > 1) {
        var line = L.polyline(p, {
          color: ${JSON.stringify(ROUTE_COLOR)},
          weight: 5,
          opacity: 0.9
        }).addTo(osmMap);

        L.circleMarker(p[0], {
          radius: 7, color: ${JSON.stringify(START_COLOR)}, weight: 3,
          fillColor: ${JSON.stringify(START_COLOR)}, fillOpacity: 1
        }).addTo(osmMap);

        L.circleMarker(p[p.length - 1], {
          radius: 7, color: ${JSON.stringify(END_COLOR)}, weight: 3,
          fillColor: ${JSON.stringify(END_COLOR)}, fillOpacity: 1
        }).addTo(osmMap);

        osmMap.fitBounds(line.getBounds(), { padding: [22, 22] });
      } else if (p.length === 1) {
        osmMap.setView(p[0], 16);
      } else {
        osmMap.setView([${ISLAMABAD[1]}, ${ISLAMABAD[0]}], 12);
      }

      osmPlaceLive(pendingLive, false);
    }

    function osmPlaceLive(point, recenter) {
      if (!osmMap || !point) return;
      var latLng = [point.lat, point.lng];

      if (!osmLiveMarker) {
        osmLiveMarker = L.circleMarker(latLng, {
          radius: 9,
          color: ${JSON.stringify(ROUTE_COLOR)},
          weight: 3,
          fillColor: '#FFFFFF',
          fillOpacity: 1
        }).addTo(osmMap);
      } else {
        osmLiveMarker.setLatLng(latLng);
      }

      if (recenter) osmMap.setView(latLng, Math.max(osmMap.getZoom(), 16));
    }

    // ---------------------------------------------------------------
    // Live position (called by the app through postMessage / inject)
    // ---------------------------------------------------------------
    function placeLive(point, recenter) {
      if (!point) return;
      pendingLive = point;

      if (mapReady && map) {
        var source = map.getSource('safego');
        if (source) source.setData(featureCollection(point));

        if (recenter) {
          map.easeTo({
            center: [point.lng, point.lat],
            zoom: Math.max(map.getZoom(), 16),
            duration: 500
          });
        }
        return;
      }

      osmPlaceLive(point, recenter);
    }

    if (provider === 'mapbox') {
      startMapbox();

      // CDN blocked or very slow: fall back instead of showing an empty box.
      setTimeout(function () {
        if (!mapReady && !fallbackStarted) useOsm('Mapbox did not load in time');
      }, 12000);
    } else {
      renderOsm();
    }

    window.addEventListener('message', function (event) {
      var message = event.data;
      if (!message || typeof message !== 'object') return;

      if (message.type === 'safego:live') placeLive(message.point, false);
      if (message.type === 'safego:recenter') placeLive(message.point, true);
    });
  </script>
</body>
</html>`;
}
