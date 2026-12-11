// Builds the HTML for the OpenStreetMap view.
// Leaflet + tiles are loaded from public CDNs, so no API key is needed.
// The map is only a renderer: the route it draws was chosen by our Dijkstra.

const LEAFLET_CSS = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css';
const LEAFLET_JS = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.js';

export function buildMapHtml({ route = [], live = null }) {
  const points = route
    .filter((p) => p && typeof p.lat === 'number' && typeof p.lng === 'number')
    .map((p) => [p.lat, p.lng]);

  const data = JSON.stringify({ points, live });

  return `<!doctype html>
<html>
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1, maximum-scale=1" />
  <link rel="stylesheet" href="${LEAFLET_CSS}" />
  <style>
    html, body, #map { margin: 0; padding: 0; height: 100%; width: 100%; background: #E6F0FF; }
    .leaflet-control-attribution { font-size: 9px; }
  </style>
</head>
<body>
  <div id="map"></div>
  <script src="${LEAFLET_JS}"></script>
  <script>
    const data = ${data};

    const map = L.map('map', {
      zoomControl: false,
      attributionControl: true,
      dragging: true,
      scrollWheelZoom: false,
      doubleClickZoom: false,
      boxZoom: false,
      keyboard: false,
      tap: false,
    });

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; OpenStreetMap contributors',
    }).addTo(map);

    let liveMarker = null;

    function placeLive(point, recenter) {
      if (!point) return;
      const latLng = [point.lat, point.lng];

      if (!liveMarker) {
        liveMarker = L.circleMarker(latLng, {
          radius: 9,
          color: '#0B1F4B',
          weight: 3,
          fillColor: '#FFFFFF',
          fillOpacity: 1,
        }).addTo(map);
      } else {
        liveMarker.setLatLng(latLng);
      }

      if (recenter) map.setView(latLng, Math.max(map.getZoom(), 16));
    }

    if (data.points.length > 1) {
      const line = L.polyline(data.points, {
        color: '#0B1F4B',
        weight: 5,
        opacity: 0.9,
      }).addTo(map);

      L.circleMarker(data.points[0], {
        radius: 7, color: '#1F7A4D', weight: 3, fillColor: '#1F7A4D', fillOpacity: 1,
      }).addTo(map);

      L.circleMarker(data.points[data.points.length - 1], {
        radius: 7, color: '#B3261E', weight: 3, fillColor: '#B3261E', fillOpacity: 1,
      }).addTo(map);

      map.fitBounds(line.getBounds(), { padding: [22, 22] });
    } else if (data.points.length === 1) {
      map.setView(data.points[0], 16);
    } else {
      map.setView([33.6844, 73.0479], 12);
    }

    placeLive(data.live, false);

    // Live updates arrive as messages so the map never has to reload.
    window.addEventListener('message', (event) => {
      const message = event.data;
      if (!message || typeof message !== 'object') return;

      if (message.type === 'safego:live') {
        placeLive(message.point, false);
      }
      if (message.type === 'safego:recenter') {
        placeLive(message.point, true);
      }
    });
  </script>
</body>
</html>`;
}
