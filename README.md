# SafeGo

SafeGo is a safe-travel app built as a 4-person course project.

A traveller picks a start place and a destination and starts a journey. The backend finds the
fastest route and ETA (graph + Dijkstra), handles events (queue for normal events, priority queue
for SOS), keeps a journey timeline (linked list) and serves a sorted, searchable history
(merge sort + binary search). Python analyses the journey data and writes chart images, and the
mobile Dashboard shows those charts.

**Stack:** React Native (Expo, JavaScript) · C# / ASP.NET Core (.NET 8) · Supabase (PostgreSQL) ·
Python (pandas, matplotlib, seaborn)

`ARCHITECTURE.md` is the single source of truth for the design, API contract and DSA rules.

---

## Screenshots

> **Placeholder:** add the demo screenshots here before submitting.
>
> | Screen | File |
> |---|---|
> | Login | `docs/screenshots/login.png` |
> | Home | `docs/screenshots/home.png` |
> | New journey | `docs/screenshots/new-journey.png` |
> | Live journey + SOS | `docs/screenshots/live-journey.png` |
> | Safety check | `docs/screenshots/safety-check.png` |
> | Journey history | `docs/screenshots/history.png` |
> | Dashboard | `docs/screenshots/dashboard.png` |

---

## Repository layout

| Folder | Contents |
|---|---|
| `backend/` | C# solution: `SafeGo.Core` (pure DSA, no NuGet) and `SafeGo.Api` (controllers, services, persistence) + xUnit tests |
| `mobile/` | Expo app: theme, reusable UI components, navigation, screens, API services, mocks |
| `analysis/` | Python pipeline: synthetic data, cleaning, EDA, charts and insights |
| `database/` | `schema.sql` (tables + RLS) and `seed.sql` |
| `Design/` | Approved UI designs (read-only) |
| `docs/` | `DESIGN_NOTES.md`, `network_report.md`, and the 12 work-package prompts in `docs/team/prompts/` |

---

## Team and folder ownership

| Member | Role | Owns | Branch |
|---|---|---|---|
| **Huzaifa** | Team lead, backend DSA, integration | `backend/` Core + API, `ARCHITECTURE.md`, `README.md`, `Program.cs`, `mobile/src/theme/`, `navigation/`, `services/http.js`, `components/ui/`, `run_all` scripts, `.gitignore`, `database/schema.sql` | `main` (Phase 0, 7) / `feature/backend-history` (Phase 3, 4) |
| **Abdullah** | Data science, dashboard API | `analysis/`, `DashboardController.cs`, `DashboardResponse.cs`, `ChartCatalogService.cs`, dashboard tests | `feature/analysis` |
| **Aliyan** | Mobile journey flow | `mobile/src/screens/` Login, Home, StartJourney, RouteResult, ActiveJourney; `components/journey/`; `context/`; `services/journeyApi.js`, `mocks/journeyMocks.js` | `feature/mobile-journey` |
| **Aimen** | Mobile history + dashboard, CN report | `mobile/src/screens/` History, JourneyDetail, Dashboard; `components/history/`, `components/dashboard/`; `services/historyApi.js`, `dashboardApi.js` and their mocks; `docs/network_report.md`, `docs/network_screenshots/`, `docs/tools/latency_summary.py` | `feature/mobile-history-dashboard` |

Each person works **only in their own files**. If a shared file must change, ask Huzaifa.

---

## Team workflow

This course project is small, so the team commits **directly to `main`** (no branches, no PRs).

1. **Clone once.** After that, only `git pull --rebase origin main`.
2. Work only in **your own files** (see the table above). If a shared file must change, ask Huzaifa.
3. Run the tests before every commit (`dotnet test`, `pytest`).
4. `git add` your files, commit with a short message and `git push origin main`.
5. Tell the group so the others can pull.

**Never commit secrets**: `.env`, the Supabase connection string, `node_modules`, generated chart
PNGs, analysis data or `backend/logs/`.

### One time setup (per person)

```bash
git clone https://github.com/Huzaifa-Mujahid/safego.git
cd safego
git config user.name "Your Name"
git config user.email "your-github-email"
```

### Every working session

```bash
git pull --rebase origin main
# ... write code and run the tests ...
git add <your files>
git commit -m "feat: what you built"
git push origin main
```

---

## How to run everything

Prerequisites: .NET 8 SDK, Node.js LTS, Python 3.10+, Expo Go on the phone, and a Supabase project
with `database/schema.sql` applied.

### Quick start (Windows / macOS / Linux)

```powershell
# Windows: opens the backend and Expo in two new windows and prints the LAN IP
.\run_all.ps1
```

```bash
# macOS / Linux: starts both and prints the LAN IP
./run_all.sh
```

The scripts print `EXPO_PUBLIC_API_URL=http://<laptop-ip>:5000`; put that line in `mobile/.env`.
They do **not** start Python; run the analysis command separately when you need fresh charts.

### Manual start

```bash
# Terminal 1: backend (DSA + API) -> Swagger at http://localhost:5000/swagger
cd backend
dotnet user-secrets set "Supabase:ConnectionString" "<session pooler string>" --project src/SafeGo.Api
dotnet run --project src/SafeGo.Api

# Terminal 2: mobile app (scan the QR code with Expo Go)
cd mobile
cp .env.example .env        # set EXPO_PUBLIC_API_URL to your laptop LAN IP
npm install
npx expo start

# Terminal 3: analysis (creates chart images for the dashboard)
cd analysis
pip install -r requirements.txt
cp .env.example .env        # set DATABASE_URL (and DATA_SOURCE=csv or db)
python generate_data.py     # once, fills synthetic data
python run_analysis.py
```

- A phone cannot use `localhost`: put the laptop **LAN IP** in `mobile/.env`
  (`EXPO_PUBLIC_API_URL=http://192.168.1.5:5000`) and keep phone and laptop on the same Wi-Fi.
- Android emulator uses `http://10.0.2.2:5000`.
- Windows may ask to allow port `5000` in the firewall: allow it for private networks.
- **Test on the laptop instead of a phone:** use `EXPO_PUBLIC_API_URL=http://localhost:5000`
  and run `npx expo start --web` (opens the same app at `http://localhost:8081`).

### Map, place search and routing

Three separate jobs, three separate tools:

| Concern | Service | Why |
|---|---|---|
| Map display | Mapbox GL (`EXPO_PUBLIC_MAPBOX_TOKEN`) | the polished look; falls back to OpenStreetMap tiles if the token is missing or rejected |
| Place search / reverse geocoding | OpenStreetMap: Nominatim + Photon, called by the backend | free, no key, real coordinates |
| **Route choice (the DSA part)** | **our `RouteFinder` (Dijkstra) over the road graph** | the algorithm we are graded on |

Mapbox is only ever asked to *draw* the polyline the backend sends. The app never calls Mapbox
Directions, so the path is chosen by our own Dijkstra shortest-path search, not by a vendor API.

Enable the Mapbox map:

```bash
# mobile/.env
EXPO_PUBLIC_MAPBOX_TOKEN=pk.your_public_token
EXPO_PUBLIC_MAPBOX_STYLE=mapbox://styles/mapbox/streets-v12   # optional
```

then restart with `npx expo start -c` (Expo inlines `EXPO_PUBLIC_*` at bundle time). Leave the
token empty to keep the plain OpenStreetMap map. Restrict the token to your own URLs in the
Mapbox dashboard; a public `pk.` token is designed to ship inside an app.

Place search details:

| Concern | Service | Fallback |
|---|---|---|
| Typeahead | built-in index, 34 verified landmarks in 7 cities (`LocalPlaces`) | — |
| Search | Nominatim (1 request/second, 10 min cache) | Photon, then the built-in index |
| GPS point -> name | Nominatim reverse geocoding | nearest built-in landmark |
| Road geometry | OSRM | straight line between the two points |

Nominatim and Photon run at the same time; the first useful answer wins, so one slow public
server cannot empty the picker. If OSRM is unreachable the API falls back to a straight line, so
a demo never breaks completely — and if Mapbox is unreachable the map falls back to OSM tiles.

### Tests

```bash
cd backend && dotnet test
cd analysis && pytest
```

### Phase 2/3 demo (events + timeline)

```bash
# 1. create a journey (the response gives the id, e.g. J-101)
curl -s -X POST http://localhost:5000/api/journeys \
  -H "Content-Type: application/json" \
  -d '{"userId":"U-1","start":"Home","destination":"Uni"}'

# 2. two normal events, then an SOS
curl -s -X POST http://localhost:5000/api/journeys/J-101/events \
  -H "Content-Type: application/json" -d '{"eventType":"LOCATION_UPDATE","place":"B"}'
curl -s -X POST http://localhost:5000/api/journeys/J-101/events \
  -H "Content-Type: application/json" -d '{"eventType":"IM_SAFE","place":"B"}'
curl -s -X POST http://localhost:5000/api/journeys/J-101/events \
  -H "Content-Type: application/json" -d '{"eventType":"SOS","place":"D","note":"need help"}'

# 3. wait about half a second for the worker, then read the timeline
curl -s http://localhost:5000/api/journeys/J-101/timeline
```

The SOS row appears **first** even though it was sent last: the priority queue is always
emptied before the normal queue. Each POST returns `202 {accepted,priority}`.

### Phase 4 demo (history)

```bash
# newest first (default)
curl -s "http://localhost:5000/api/journeys?userId=U-1&sort=newest"

# only one day
curl -s "http://localhost:5000/api/journeys?userId=U-1&date=2026-11-02"

# any place on the route (case-insensitive, partial text works)
curl -s "http://localhost:5000/api/journeys?userId=U-1&place=Uni"

# both filters, oldest first
curl -s "http://localhost:5000/api/journeys?userId=U-1&sort=oldest&date=2026-11-02&place=B"
```

An empty `userId`, an unknown `sort` or a malformed `date` returns
`400 { "message": "..." }`. The list is merge-sorted by `createdAt` (ascending, stable),
the day filter uses two binary searches and the place filter is a linear scan.

### Phase 7 demo (live SOS alert + latency log)

1. Start the backend (`run_all` script or `dotnet run`).
2. Connect a SignalR client to `http://localhost:5000/hubs/alerts` and listen for `SosAlert`.
3. Send the `SOS` event from the Phase 2/3 demo. The worker saves it, sets the status to `SOS`,
   writes the SOS log line and broadcasts to every connected client:

   ```json
   {
     "journeyId": "J-101",
     "userId": "U-1",
     "place": "D",
     "timestamp": "2026-11-02T10:30:00Z"
   }
   ```

4. Every request also appends one line to `backend/logs/latency.csv`:

   ```
   timestampUtc,method,path,status,durationMs
   2026-11-02T10:15:00.1234567Z,POST,/api/journeys,201,12.34
   ```

   `/swagger` and `/charts` are skipped on purpose. The file is git-ignored and is used by the
   Computer Networks report (`docs/network_report.md`).

---

## Development phases

All phases are implemented and pushed to `main`.

| Phase | Deliverable | Status |
|---|---|---|
| 0 | Repo prep: design notes, mobile skeleton, theme, `http.js`, mocks, analysis skeleton, backend gaps | ✅ Done |
| 1 | Graph + Dijkstra, journey endpoints, Supabase save | ✅ Done |
| 2 | Queue + priority queue events, worker, `journey_events` | ✅ Done |
| 3 | Linked-list event timeline + timeline endpoint | ✅ Done |
| 4 | Merge sort + binary search history endpoint | ✅ Done |
| 5 | Python synthetic data, cleaning, EDA, 8 charts, dashboard API | ✅ Done |
| 6 | Mobile journey flow, history + dashboard on the real API | ✅ Done |
| 7 | SignalR live alert, latency log, `run_all` scripts, final polish | ✅ Done |
| 8 | Real places + OpenStreetMap routes (Dijkstra on road graph), live GPS dot | ✅ Done |

---

## Credits

Built by Huzaifa Mujahid, Abdullah, Aliyan and Aimen for the DSA, Introduction to Data Science,
Python and Computer Networks courses.
