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

1. **Clone once.** After that, only `git pull`.
2. Work on **your own branch** and only in **your own files**.
3. Push to your own branch and open a **Pull Request** to `main`. Only Huzaifa merges.
4. After every merge Huzaifa writes in the group: *"main updated, everyone pull"*.
5. **Never commit secrets**: `.env`, the Supabase connection string, `node_modules`, generated
   chart PNGs or analysis data.

### One time setup (per person)

```bash
git clone https://github.com/Huzaifa-Mujahid/safego.git
cd safego
git config user.name "Your Name"
git config user.email "your-github-email"
```

### Every working session

```bash
# 1. get the latest work from others
git checkout main
git pull origin main
git checkout feature/your-branch
git merge main

# 2. after the code is written and tested
git add .
git commit -m "feat: what you built"
git push origin feature/your-branch

# 3. open a Pull Request on GitHub (base: main)
```

---

## How to run everything

Prerequisites: .NET 8 SDK, Node.js LTS, Python 3.10+, Expo Go on the phone, and a Supabase project
with `database/schema.sql` applied.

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

---

## Development phases

| Phase | Deliverable | Done when |
|---|---|---|
| 0 | Repo prep: design notes, mobile skeleton, theme, `http.js`, mocks, analysis skeleton, backend gaps | `dotnet test` green, `npx expo start` runs |
| 3 | Linked-list event timeline + timeline endpoint | timeline returns events in processing order |
| 4 | Merge sort + binary search history endpoint | newest first, date and place filters work |
| A–D | Python synthetic data, cleaning, EDA, 8 charts, dashboard API | 8 PNGs generated and served by `/api/dashboard/charts` |
| A–C | Mobile journey flow, then real API on a phone | full journey works on a phone |
| A–D | Mobile history + dashboard, Computer Networks report | screens on the real API, report placeholders filled |
| 7 | SignalR live alert, latency log, `run_all` scripts, final polish | demo-ready |

---

## Credits

Built by Huzaifa Mujahid, Abdullah, Aliyan and Aimen for the DSA, Introduction to Data Science,
Python and Computer Networks courses.
