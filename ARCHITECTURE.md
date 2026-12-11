# SafeGo: Complete Project Architecture

> This file is the **single source of truth** for the whole project.
> Any AI tool (Cursor) or team member must read it fully before writing code.
> If code and this file disagree, this file wins (or update this file first).

---

## 1. Project Overview

**SafeGo** is a safe-travel app.

1. A traveler picks a start place and a destination and starts a **journey**.
2. The app finds the **fastest route and ETA** (graph + Dijkstra).
3. During the journey the app sends **events** (location updates, "I'm Safe", safety checks, deviation, SOS).
4. **Normal events** are handled in arrival order (queue). **SOS / safety checks** jump the line (priority queue).
5. Every journey keeps a **timeline** of its events (linked list).
6. The **History** screen lists past journeys, sorted and searchable (merge sort + binary search).
7. All data is saved in **Supabase (PostgreSQL)**.
8. A **Python analysis** job reads the data and produces **chart images** (matplotlib / seaborn) that the mobile **Dashboard** screen shows.

### 1.1 Course coverage

| Subject | Where it is covered in SafeGo |
|---|---|
| **DSA (C#)** | `SafeGo.Core`: graph, Dijkstra, queue, priority queue, hash table, linked list, merge sort, binary search, Big-O |
| **Introduction to Data Science** | `analysis/`: collect (SQL), clean, EDA, visualize, insights |
| **Python (pandas, matplotlib, seaborn)** | `analysis/`: pandas cleaning and groupby, matplotlib and seaborn charts |
| **Computer Networks** | Client-server, REST/HTTP, ports, IP/LAN, DNS, TLS, CORS, real-time alerts, latency measurement (see section 10) |

### 1.2 Out of scope (do NOT build)
- Real SMS / phone calls / push notifications (SOS alerts are **simulated**: saved in DB, logged, optionally shown live).
- Real GPS maps. The road network is an **abstract graph** (places like Home, A, B, C, D, Uni), not real coordinates.
- Real authentication. A simple `userId` string identifies the user (optional API key header in the last phase).
- Machine learning (only if the course requires it, as an optional extra at the end).

---

## 2. Technology Stack

| Part | Technology | Notes |
|---|---|---|
| Mobile app | **React Native (Expo, JavaScript)** | Runs on phone with Expo Go |
| Navigation | React Navigation (native-stack + bottom-tabs) | |
| Route drawing | `react-native-svg` | Draws the abstract graph path |
| HTTP client | built-in `fetch` | No axios |
| Backend + DSA | **C# on .NET 8**, ASP.NET Core Web API (controllers) | |
| Real-time (late phase) | SignalR | Live SOS alert on dashboard |
| Database | **Supabase** (hosted PostgreSQL) | Accessed from C# with **Npgsql** |
| Analysis | **Python 3.10+**: pandas, matplotlib, seaborn, psycopg2-binary, python-dotenv | Produces PNG charts |
| C# tests | xUnit + Microsoft.AspNetCore.Mvc.Testing | |
| Python tests | pytest | |
| Tools | Cursor, Git + GitHub, Swagger, Postman | |

---

## 3. System Architecture

```
                         Same Wi-Fi / LAN (HTTP, port 5000)
┌─────────────────────┐ ─────────────────────────────────► ┌───────────────────────────────┐
│  React Native App   │        REST + JSON                 │  C# ASP.NET Core API          │
│  (Expo Go on phone) │ ◄───────────────────────────────── │                               │
│                     │                                    │  Controllers (HTTP only)      │
│  Screens, theme,    │      GET /charts/*.png             │        │                      │
│  api.js             │ ◄───────────────────────────────── │  Services (use-cases)         │
└─────────────────────┘      (static files)                │        │            │         │
                                                           │  SafeGo.Core      Persistence │
                                                           │  (pure DSA)       (Npgsql)    │
                                                           └──────────────────────┬────────┘
                                                                                  │ SQL over TLS
                                                                                  ▼
                                                                    ┌──────────────────────────┐
                                                                    │  Supabase (PostgreSQL)   │
                                                                    └──────────────┬───────────┘
                                                                                   │ SQL (read)
                                                                    ┌──────────────▼───────────┐
                                  PNG files written to              │  Python analysis         │
                  backend/src/SafeGo.Api/wwwroot/charts/  ◄──────── │  pandas + matplotlib     │
                                                                    │  + seaborn               │
                                                                    └──────────────────────────┘
```

**Key rules of this architecture**

1. The **mobile app never talks to Supabase or Python directly.** It only talks to the C# API.
2. **Python never calls the API.** It reads Supabase and writes PNG files into `wwwroot/charts/`. The C# API serves those files as static files.
3. The **C# Core project has no dependencies** (no NuGet, no ASP.NET). It is pure DSA and fully unit-testable.
4. **Supabase is the source of truth.** In-memory structures (dictionary, queues, linked lists) are fast working copies that are rebuilt from the database on startup.

---

## 4. Repository Structure

```
safego/
├── ARCHITECTURE.md
├── README.md
├── .gitignore
├── design/                          # UI designs given by the team (images/Figma exports). READ-ONLY.
├── docs/
│   ├── DESIGN_NOTES.md              # screens, colors, fonts extracted from /design (Prompt 1 creates it)
│   └── network_report.md            # Computer Networks report (Phase 7)
├── database/
│   ├── schema.sql                   # all tables
│   └── seed.sql                     # optional demo data
├── backend/
│   ├── SafeGo.sln
│   ├── src/
│   │   ├── SafeGo.Core/             # pure C#, NO NuGet packages
│   │   │   ├── Models/              # Journey, JourneyEvent, EventPriority, EventTypes
│   │   │   ├── Graph/               # RoadGraph
│   │   │   ├── Routing/             # RouteFinder, RouteResult
│   │   │   ├── Storage/             # JourneyStore (hash table)
│   │   │   ├── Events/              # EventProcessor (queue + priority queue)
│   │   │   └── History/             # EventHistory (linked list), HistoryService (sort/search)
│   │   └── SafeGo.Api/
│   │       ├── Controllers/         # JourneysController, EventsController, PlacesController,
│   │       │                        # DashboardController, HealthController
│   │       ├── Dtos/                # request/response models
│   │       ├── Services/            # JourneyService, EventService, EventProcessingWorker,
│   │       │                        # HistoryQueryService, AlertService
│   │       ├── Persistence/         # IJourneyRepository, SupabaseJourneyRepository,
│   │       │                        # InMemoryJourneyRepository (tests)
│   │       ├── Data/                # SampleGraph
│   │       ├── wwwroot/charts/      # PNG charts from Python (git-ignored except .gitkeep)
│   │       ├── Program.cs
│   │       └── appsettings.json
│   └── tests/SafeGo.Tests/          # xUnit
├── analysis/
│   ├── requirements.txt
│   ├── .env.example                 # DATABASE_URL=...
│   ├── config.py                    # paths, chart output folder, style
│   ├── db.py                        # read tables into pandas
│   ├── generate_data.py             # synthetic data -> Supabase
│   ├── cleaning.py                  # data cleaning functions
│   ├── eda.py                       # summary statistics
│   ├── charts.py                    # all chart functions
│   ├── run_analysis.py              # runs everything, writes PNGs + insights.json
│   ├── notebooks/safego_analysis.ipynb
│   └── tests/                       # pytest
└── mobile/
    ├── App.js
    ├── app.json
    ├── .env.example                 # EXPO_PUBLIC_API_URL=http://192.168.x.x:5000
    └── src/
        ├── navigation/              # AppNavigator.js
        ├── screens/                 # see section 5
        ├── components/              # reusable UI pieces
        ├── services/api.js          # ALL backend calls live here
        ├── context/                 # UserContext, JourneyContext
        ├── theme/                   # colors.js, typography.js, spacing.js (from /design)
        └── utils/
```

---

## 5. Frontend: React Native App (`mobile/`)

### 5.1 Responsibilities
- Show UI exactly as in the `/design` folder.
- Call the C# API through **one file only**: `src/services/api.js`.
- Keep **no business logic**. It never computes routes, sorts history or decides priorities. It only displays what the API returns.

### 5.2 Design folder rules
- `/design` contains the approved UI designs. Do not modify it.
- Before building screens, read every file in `/design`, then write `docs/DESIGN_NOTES.md` containing: list of screens, navigation flow, color palette (hex), fonts and sizes, spacing, reusable components (buttons, cards, inputs), icons used.
- Put colors, typography and spacing into `src/theme/` and use **only theme values** in components (no hard-coded colors).
- If the design is missing something (loading, error, empty states), design it consistently with the existing style.

### 5.3 Screens

| Screen | Purpose | API calls |
|---|---|---|
| `LoginScreen` | Enter name/user ID (simple, stored in `UserContext`) | none |
| `HomeScreen` | Entry point: Start journey, History, Dashboard | `GET /api/places` |
| `StartJourneyScreen` | Search real places (OpenStreetMap) and pick start + destination | `GET /api/geo/search`, `POST /api/journeys` |
| `RouteResultScreen` | Show the real road route on the map (Mapbox, else OpenStreetMap), ETA and distance, confirm start | (data from previous call) |
| `ActiveJourneyScreen` | Live journey: map with the live GPS dot, **I'm Safe**, **SOS**, event timeline | `POST /api/journeys/{id}/events`, `GET /api/journeys/{id}`, `GET /api/journeys/{id}/timeline` |
| `SafetyCheckModal` | "Are you okay?" prompt (Yes / No / SOS) | `POST /api/journeys/{id}/events` |
| `HistoryScreen` | Past journeys, sort, search by date and place | `GET /api/journeys?userId=...` |
| `JourneyDetailScreen` | One past journey with its timeline | `GET /api/journeys/{id}/timeline` |
| `DashboardScreen` | Chart images produced by Python, pull to refresh | `GET /api/dashboard/charts`, `GET /charts/*.png` |

> The final list and layout must follow `/design`. If the design has different screens, update this table.

### 5.4 State management
- React Context + hooks only (no Redux).
- `UserContext`: `userId`, `name`.
- `JourneyContext`: active journey (id, route, eta, status).
- The active journey screen **polls** `GET /api/journeys/{id}` every 5 seconds. (SignalR replaces polling in the last phase.)

### 5.5 `api.js` contract
- Base URL from `process.env.EXPO_PUBLIC_API_URL`.
- One exported function per endpoint (`getPlaces()`, `startJourney()`, `getJourney()`, `sendEvent()`, `getTimeline()`, `getHistory()`, `getCharts()`).
- Every function: sets a 10 second timeout, checks `response.ok`, and throws an `Error` with the server `message` on failure.
- Screens show friendly messages (e.g. "No route found", "Server not reachable, check Wi-Fi").

### 5.6 Route drawing
When a journey is planned on real coordinates, the route is drawn on a map
(`RealMap.web.js` = iframe, `RealMap.native.js` = WebView, page built by `mapHtml.js`).

- **Mapbox GL** draws the map when `EXPO_PUBLIC_MAPBOX_TOKEN` is set. It only receives a
  GeoJSON polyline; no Mapbox Directions API is called.
- If the token is missing, rejected, or WebGL/CDN is unavailable, the same page falls back to
  **Leaflet + OpenStreetMap** raster tiles (a small banner says so), so the map is never blank.
- The **path itself is still chosen by `RouteFinder` (Dijkstra)** over a graph built from the
  sampled road geometry. Mapbox is a renderer, not a router.

Journeys that use the built-in sample graph keep the original `react-native-svg`
node diagram (`RouteMap.js`), which is also the fallback if the map cannot load.

### 5.7 Networking in development
- A phone cannot use `localhost`. Use the laptop's **LAN IP** in `.env` (`EXPO_PUBLIC_API_URL=http://192.168.1.5:5000`). Phone and laptop must be on the **same Wi-Fi**.
- Android emulator uses `http://10.0.2.2:5000`.

---

## 6. Backend: C# (`backend/`)

### 6.1 Layers and dependency rule

```
Controllers  ->  Services  ->  SafeGo.Core (pure DSA)
                     \->  Persistence (IJourneyRepository -> Supabase)
```

- **`SafeGo.Core`**: pure DSA, only `System.*`. It must NOT reference ASP.NET, Npgsql or any NuGet package.
- **Controllers**: parse HTTP, validate DTOs, call one service method, return status code. **No logic.**
- **Services**: orchestrate Core + repository (use-cases).
- **Persistence**: all SQL lives here only, behind `IJourneyRepository`. Tests use `InMemoryJourneyRepository` and never touch Supabase.

### 6.2 DSA map (hand-written)

| Concept | Class | Used for | Time |
|---|---|---|---|
| Graph (adjacency list) | `RoadGraph` | Road network, weight = minutes | Space O(V+E) |
| Dijkstra + min-heap | `RouteFinder` | Fastest route + ETA | O((V+E) log V) |
| Hash table | `JourneyStore` (`Dictionary`) | Find journey by ID | O(1) average |
| Queue (FIFO) | `EventProcessor` (`Queue<T>`) | Normal events in arrival order | O(1) |
| Priority queue (min-heap) | `EventProcessor` (`PriorityQueue<,>`) | SOS and safety checks first | O(log n) |
| Linked list | `EventHistory` (own `Node` class) | Journey event timeline | Append O(1) |
| Merge sort | `HistoryService.MergeSort` (own code) | Sort journeys by date | O(n log n) |
| Binary search | `HistoryService.BinarySearch` (own code) | Find journeys from a date | O(log n) |
| Linear search | `HistoryService` | Search by place name | O(n) |

**Allowed in Core:** `Dictionary<,>`, `List<>`, `Queue<>`, `PriorityQueue<,>`.
**Forbidden:** `LinkedList<T>`, `List.Sort`, `Array.Sort`, LINQ `OrderBy` (for the history sort), any graph library.

### 6.3 Core rules
1. Graph is **weighted undirected**: `Dictionary<string, List<(string Neighbour, int Minutes)>>`. `AddRoad` adds both directions and rejects negative weights (`ArgumentException`).
2. Dijkstra: `PriorityQueue<string,int>`; there is no decrease-key, so push a new entry on each improvement and **skip outdated entries** (`if d > dist[u] continue`). Unreachable or unknown destination returns `null` (never throws, never crashes).
3. Priorities: `Sos = 1`, `SafetyCheck = 2`, `Normal = 3` (smaller = more urgent). `PriorityQueue` is **not stable**, so the heap element is a `(priority, arrivalCounter)` pair to keep arrival order for equal priorities.
4. `EventProcessor.NextEvent()` always empties the priority queue first, then the normal queue. It is thread-safe (one lock).
5. Linked list is a **singly linked list with head and tail pointers**; implements `IEnumerable<JourneyEvent>`.
6. History: `MergeSort` sorts journeys by `CreatedAt` **ascending** (stable). `LowerBound(date)` (binary search) finds the first journey on or after a date in the ascending list. The API returns newest first by reversing the result. Place search uses linear search.
7. Every public method has an XML doc comment with its purpose and time complexity.

### 6.4 Event processing flow (Phase 2 and 3)

```
POST /api/journeys/{id}/events
   -> EventService: journey exists? (JourneyStore dictionary lookup, O(1))
   -> create JourneyEvent with priority from event type
   -> EventProcessor.Submit(event)           (queue or priority queue)
   -> return 202 Accepted

EventProcessingWorker (BackgroundService, loops every ~200 ms)
   -> EventProcessor.NextEvent()             (urgent first, then normal)
   -> append event to the journey's EventHistory (linked list)
   -> save event in Supabase (journey_events)
   -> update journey status (SOS => "SOS", ARRIVED => "COMPLETED")
   -> if SOS: AlertService.NotifyContacts(journey)   (simulated, see 6.7)
```

### 6.5 Event types and priorities

| EventType | Priority | Meaning |
|---|---|---|
| `SOS` | 1 | Emergency |
| `SAFETY_CHECK` | 2 | App asks "Are you okay?" |
| `DEVIATION` | 2 | Traveler left the planned route |
| `STARTED` | 3 | Journey started |
| `LOCATION_UPDATE` | 3 | Reached/passed a place |
| `IM_SAFE` | 3 | Traveler confirmed safety |
| `ARRIVED` | 3 | Destination reached |

### 6.6 API contract (base: `http://<host>:5000`)

| Method | Path | Phase | Request | Success | Errors |
|---|---|---|---|---|---|
| GET | `/api/health` | 1 | none | `200 {status:"ok"}` | none |
| GET | `/api/places` | 1 | none | `200 ["Home","A","B","C","D","Uni"]` | none |
| GET | `/api/geo/search?q=&limit=&country=&local=` | 8 | query | `200 [{name,label,lat,lng}]` (empty `q` = featured list, `local=true` = built-in index only) | none |
| GET | `/api/geo/reverse?lat=&lng=` | 8 | query | `200 {name,label,lat,lng}` (readable name for a GPS point) | `400` bad range |
| POST | `/api/routes` | 8 | `{fromLat,fromLng,toLat,toLng}` | `200 {geometry[],distanceMeters,etaMinutes,nodes,edges,algorithmMs,source}` | `400` same point / bad range |
| POST | `/api/journeys` | 1 | `{userId,start,destination}` or `+ startLat,startLng,destLat,destLng` | `201 {id,route[],etaMinutes,status,geometry[],distanceMeters}` | `400` empty fields, `404 {message:"No route found"}` |
| GET | `/api/journeys/{id}` | 1 | none | `200 journey` | `404` |
| POST | `/api/journeys/{id}/events` | 2 | `{eventType, place?, note?, latitude?, longitude?}` | `202 {accepted:true}` | `400` bad type, `404` journey |
| GET | `/api/journeys/{id}/timeline` | 3 | none | `200 [events in time order]` | `404` |
| GET | `/api/journeys?userId=&sort=&date=&place=` | 4 | query | `200 [journeys]` (newest first) | `400` |
| GET | `/api/dashboard/charts` | 5 | none | `200 {generatedAt, charts:[{name,title,url}]}` | none |
| Static | `/charts/{file}.png` | 5 | none | PNG image | `404` |
| Hub | `/hubs/alerts` (SignalR) | 7 | none | live SOS messages | none |

**Journey JSON**
```json
{
  "id": "J-101",
  "userId": "U-1",
  "start": "Home",
  "destination": "Uni",
  "route": ["Home", "B", "D", "Uni"],
  "etaMinutes": 11,
  "status": "ACTIVE",
  "createdAt": "2026-11-02T10:15:00Z",
  "geometry": [{"lat": 33.66877, "lng": 72.99891}],
  "distanceMeters": 4845,
  "startPoint": {"lat": 33.66877, "lng": 72.99891},
  "destinationPoint": {"lat": 33.69590, "lng": 73.01247}
}
```

`geometry` is the real road polyline chosen by Dijkstra (empty for sample-graph journeys).

**Error JSON (all errors):** `{ "message": "No route found" }`

#### 6.6.1 Contract clarifications (fixed in Phase 0)

- **`GET /api/journeys/{id}/timeline`** -> `200` array of
  ```json
  { "eventType": "SOS", "priority": 1, "place": "D", "note": null, "timestamp": "2026-11-02T10:20:00Z" }
  ```
  in processing (time) order.
- **`GET /api/journeys?userId=&sort=&date=&place=`**
  - `userId` is required (`400` if empty).
  - `sort` = `newest` (default) | `oldest`.
  - `date` = `yyyy-MM-dd` returns journeys of THAT day only.
  - `place` matches start, destination or any place on the route (case-insensitive).
  - Items have the same shape as the Journey JSON (above).
  - Invalid `sort` or `date` returns `400 { "message": "..." }`.
- **`GET /api/dashboard/charts`** -> `200`
  ```json
  {
    "generatedAt": "2026-11-02T10:00:00Z",
    "insights": ["..."],
    "charts": [
      { "name": "sos_per_hour", "title": "SOS events per hour", "url": "/charts/sos_per_hour.png" }
    ]
  }
  ```
  `generatedAt` is `null` when there is no analysis yet. `url` is a **relative** path; the app
  adds `API_URL`. An empty folder returns `charts: []` and `insights: []`.
- **`POST /api/journeys/{id}/events`** accepts: `STARTED`, `LOCATION_UPDATE`, `IM_SAFE`,
  `SAFETY_CHECK`, `DEVIATION`, `SOS`, `ARRIVED`.
- **Latency log (Phase 7):** `backend/logs/latency.csv` with columns
  `timestampUtc,method,path,status,durationMs`.

### 6.7 Alerts (simulated)
The SignalR hub `AlertsHub` is mapped at `/hubs/alerts`. When the worker processes an `SOS` event,
`AlertService.NotifySosAsync` (behind `IAlertService`) writes the `alerts` log line and broadcasts
`"SosAlert"` with `{ journeyId, userId, place, timestamp }` to every connected client. The app does
not call any hub methods. No real SMS or calls.

### 6.8 Configuration and secrets
- Connection string key: `Supabase:ConnectionString` (use **Session pooler** string, SSL required).
- Stored with `dotnet user-secrets` or environment variables. **Never committed to git.**
- API listens on `http://0.0.0.0:5000` in development so a phone on the LAN can reach it.
- CORS: allow all origins **in Development only**.
- Swagger enabled in Development.
- `Latency:Enabled` (default `true`): `LatencyLoggingMiddleware` appends one line per request to
  `backend/logs/latency.csv`. Tests set their own `Latency:LogPath` or disable it.

### 6.9 Startup behavior
1. Build `RoadGraph` from `SampleGraph`.
2. Load existing journeys and their events from Supabase into `JourneyStore` and each journey's `EventHistory`.
3. Start `EventProcessingWorker`.

---

## 7. Database: Supabase / PostgreSQL (`database/schema.sql`)

### 7.1 Tables

```sql
-- Phase 1
create table if not exists journeys (
  id            text primary key,              -- "J-101"
  user_id       text not null,
  start_place   text not null,
  destination   text not null,
  route         jsonb not null,                -- ["Home","B","D","Uni"]
  eta_minutes   integer not null check (eta_minutes >= 0),
  status        text not null default 'ACTIVE' -- ACTIVE | SOS | COMPLETED | CANCELLED
                check (status in ('ACTIVE','SOS','COMPLETED','CANCELLED')),
  is_synthetic  boolean not null default false, -- true for generated analysis data
  created_at    timestamptz not null default now()
);
create index if not exists idx_journeys_user_created on journeys (user_id, created_at desc);

-- Phase 2
create table if not exists journey_events (
  id           bigint generated always as identity primary key,
  journey_id   text not null references journeys(id) on delete cascade,
  event_type   text not null
               check (event_type in ('STARTED','LOCATION_UPDATE','IM_SAFE','SAFETY_CHECK',
                                     'DEVIATION','SOS','ARRIVED')),
  priority     smallint not null check (priority between 1 and 3),
  place        text,
  note         text,
  is_synthetic boolean not null default false,
  created_at   timestamptz not null default now()
);
create index if not exists idx_events_journey_time on journey_events (journey_id, created_at);
create index if not exists idx_events_type_time on journey_events (event_type, created_at);

-- Optional (Phase 6/7)
create table if not exists trusted_contacts (
  id        bigint generated always as identity primary key,
  user_id   text not null,
  name      text not null,
  phone     text not null
);
```

### 7.2 Security
- Enable Row Level Security on every table (`alter table ... enable row level security;`) so the public Supabase API cannot read data. The C# backend connects with the database owner role, so it still works.
- Optional (Phase 5): create a read-only role `analysis_reader` (`GRANT SELECT`) plus a `FOR SELECT` policy for it, and use that role in Python's `DATABASE_URL`.

### 7.3 Who reads and writes what

| Component | Reads | Writes |
|---|---|---|
| C# backend | journeys, journey_events, trusted_contacts | journeys, journey_events |
| Python analysis | journeys, journey_events | synthetic rows only (`generate_data.py`, marked `is_synthetic = true`) |
| Mobile app | nothing directly | nothing directly |

---

## 8. Python Analysis (`analysis/`)

### 8.1 Purpose
Turn raw journey and event data into **insights and charts** for the dashboard (Introduction to Data Science).

### 8.2 Pipeline (`run_analysis.py` runs all steps)

| Step | File | What happens |
|---|---|---|
| 1. Collect | `db.py` | `pandas.read_sql` on `journeys` and `journey_events` |
| 2. Clean | `cleaning.py` | drop duplicates, handle missing values, fix dtypes (timestamps), remove impossible ETAs (outliers via IQR) |
| 3. Feature engineering | `cleaning.py` | `hour`, `weekday`, `date`, `is_night`, `events_per_journey`, `had_sos` |
| 4. EDA | `eda.py` | `describe()`, group counts, correlations, key numbers |
| 5. Visualize | `charts.py` | build all charts, save PNG |
| 6. Insights | `run_analysis.py` | write `insights.json` with 3-5 plain-English findings |

### 8.3 Synthetic data (`generate_data.py`)
There will not be real users at first, so generate realistic data: about 2000 journeys over 60 days; random start/destination from the graph; SOS probability **higher at night** and on specific routes; event counts depend on route length. All rows are marked `is_synthetic = true`. **The report must clearly say the data is synthetic.**

### 8.4 Charts

| File (in `wwwroot/charts/`) | Library | Shows |
|---|---|---|
| `sos_per_hour.png` | matplotlib bar | SOS count per hour of day |
| `journeys_per_day.png` | matplotlib line | Daily journey trend |
| `eta_distribution.png` | seaborn histogram | Distribution of ETA minutes |
| `event_types.png` | seaborn countplot | Count of each event type |
| `hour_weekday_heatmap.png` | seaborn heatmap | Events by weekday x hour |
| `eta_by_route.png` | seaborn boxplot | ETA spread per route |
| `risky_places.png` | matplotlib barh | Places with the most SOS events |
| `correlation.png` | seaborn heatmap | Correlation of numeric features |

Chart rules: readable at phone width (about 800x600 px, dpi 150), clear title, axis labels with units, consistent colors that match `/design`, `plt.close()` after saving.

### 8.5 Output and delivery
1. Charts are saved to `backend/src/SafeGo.Api/wwwroot/charts/`.
2. `insights.json` is saved in the same folder; `GET /api/dashboard/charts` reads the folder and `insights.json` and returns the chart list.
3. Python is run **manually** (`python run_analysis.py`) or on a schedule (Task Scheduler). It is never started by the mobile app.

### 8.6 Config
- `analysis/.env`: `DATABASE_URL=postgresql://...` (not committed; `.env.example` is committed).
- Output path comes from `config.py`, never hard-coded inside chart functions.

---

## 9. Main Data Flows

### 9.1 Start a journey
1. App: `GET /api/places` fills the pickers.
2. App: `POST /api/journeys {userId, start, destination}`.
3. API: `JourneyService` runs `RouteFinder` (Dijkstra) on `RoadGraph`.
4. No route: `404 {message:"No route found"}`.
5. Route found: create `Journey` (`J-101`, status `ACTIVE`), add to `JourneyStore` (dictionary), save to Supabase.
6. `201` returned; app shows route and ETA.

### 9.2 SOS press
1. App: `POST /api/journeys/J-101/events {eventType:"SOS"}`.
2. API validates the journey (dictionary lookup, O(1)) and puts the event into the **priority queue**; returns `202`.
3. Worker takes it **before** any waiting normal events, appends it to the journey's linked list, saves it, sets journey status to `SOS`, triggers `AlertService`.
4. App polling sees status `SOS` and shows the alert state.

### 9.3 History
1. App: `GET /api/journeys?userId=U-1&date=2026-03-05&place=Uni`.
2. Service loads the user's journeys, `MergeSort` ascending by `CreatedAt`, `LowerBound(date)` by binary search, place filter by linear search, reverse for newest first.

### 9.4 Dashboard
1. Developer/schedule runs `python run_analysis.py`.
2. PNGs and `insights.json` appear in `wwwroot/charts/`.
3. App: `GET /api/dashboard/charts`, then displays each `url` with `<Image>`.

---

## 10. Computer Networks Mapping

| CN concept | In SafeGo |
|---|---|
| Client-server model | React Native app (client) and C# API (server) |
| Application layer, HTTP, REST | Endpoints, methods (GET/POST), status codes (200, 201, 202, 400, 404), JSON |
| Transport layer, TCP, ports | HTTP over TCP; API 5000, Expo/Metro 8081, PostgreSQL 5432 (or pooler 6543/5432) |
| IP addressing, LAN | Phone reaches the laptop through its LAN IP (not `localhost`) |
| DNS | Supabase hostname resolves to an IP (`nslookup`) |
| TLS / HTTPS | Connection to Supabase is encrypted (`SSL Mode=Require`) |
| CORS | Browser/web access to the API in development |
| Real-time communication | SignalR (WebSocket) for live SOS alert (Phase 7) |
| Latency and throughput | Middleware logs response time per request; Python charts API latency (optional extra chart) |
| Network tools | Swagger, Postman, `ping`, `nslookup`, `netstat`, Wireshark capture of one `POST /api/journeys` |

`docs/network_report.md` (Phase 7) must contain: architecture diagram, ports table, Wireshark screenshot with explanation, and the latency results.

---

## 11. Security Notes
- No secrets in git (`.gitignore` covers `.env`, `appsettings.Development.json`, user-secrets).
- Only parameterized SQL (never string concatenation).
- Validate every request body (data annotations); never trust client input.
- Mobile never receives database credentials.
- RLS enabled on all Supabase tables.
- Development CORS is open; production would restrict origins.

---

## 12. Testing Strategy

| Level | Tool | What |
|---|---|---|
| Unit (Core) | xUnit | Graph, Dijkstra, store, queues, heap order, linked list, merge sort, binary search |
| Service | xUnit + `InMemoryJourneyRepository` | start journey, unreachable route, event processing |
| API | `WebApplicationFactory` | POST then GET journeys, error codes |
| Analysis | pytest | cleaning functions, chart files are created |
| Manual | Swagger + Expo Go | full flow on a phone |

**Always-required test:** `Home -> Uni` returns `[Home, B, D, Uni]` with `11` minutes.

---

## 13. How to Run Everything

Prerequisites: .NET 8 SDK, Node.js LTS, Python 3.10+, Expo Go on the phone, a Supabase project (schema applied).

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
cp .env.example .env        # set DATABASE_URL
python generate_data.py     # once, fills synthetic data
python run_analysis.py
```

Tests: `dotnet test` (in `backend`) and `pytest` (in `analysis`).
Windows may ask to allow port 5000 in the firewall: allow it for private networks.

---

## 14. Development Phases

All phases are implemented and pushed to `main`.

| Phase | Deliverable | Done when | Share | Status |
|---|---|---|---|---|
| **1** | Full skeleton + C# Graph, Dijkstra, JourneyStore, Supabase save, `places`, `health`, `POST/GET journeys` | `dotnet test` passes, Swagger creates a journey, row appears in Supabase | ~20% | ✅ Done |
| 2 | `EventProcessor` (queue + priority queue), events endpoint, worker, `journey_events` | SOS is processed before earlier normal events (test) | ~15% | ✅ Done |
| 3 | `EventHistory` linked list, timeline endpoint | timeline returns events in time order | ~10% | ✅ Done |
| 4 | Merge sort + binary search, history endpoint | sorted newest first, date and place filters work | ~10% | ✅ Done |
| 5 | Python: synthetic data, cleaning, EDA, all charts, charts endpoint | 8 PNGs generated and served | ~20% | ✅ Done |
| 6 | React Native screens from `/design`, wired to API, dashboard screen | full flow works on a phone | ~20% | ✅ Done |
| 7 | SignalR live alert, latency log, `run_all` scripts, network report, polish, README | demo-ready | ~5% | ✅ Done |

---

## 15. Coding Rules (for humans and Cursor)

1. Follow this file. Do not add libraries, folders or features that are not listed. If something is needed, say so and ask first.
2. Do **one phase at a time**. Do not implement later-phase classes early (leave them as stubs that throw `NotImplementedException`).
3. DSA code is **hand-written**; respect the allowed/forbidden list in 6.2.
4. Short comments in simple English. XML doc comments with complexity on public Core methods.
5. Small functions, meaningful names, no duplicate code.
6. No secrets in code or git.
7. Every feature has tests. A phase is finished only when **all tests pass**.
8. Never silently change an API contract; update section 6.6 first.
9. Mobile code uses only values from `src/theme/` and only calls the backend through `src/services/api.js`.