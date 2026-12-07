# Huzaifa: Lead + Backend (Phase 0, 3, 4, 7)

**Branch:** `main` for Phase 0 and 7, `feature/backend-history` for Phase 3 and 4.
**Order:** Phase 0 first (before everyone else starts) -> Phase 3 -> Phase 4 -> (wait for all merges) -> Phase 7.
**Rule:** Give each prompt to Cursor **one at a time**. Run the checks, fix, commit, then the next prompt.

---

## Common header (paste at the top of EVERY prompt below)

````text
You are the lead developer of the SafeGo project (a 4-person team). Context: ARCHITECTURE.md and the /design folder.
1. Read ARCHITECTURE.md fully. It is the single source of truth, including the API contract (section 6.6).
2. Phases 1 and 2 are finished and their tests pass. Never break them.
3. Hand-written DSA only (allowed in Core: Dictionary, List, Queue, PriorityQueue). Forbidden: LinkedList<T>, List.Sort, Array.Sort, LINQ OrderBy for the history sort.
4. No new NuGet packages unless the prompt says so. No secrets in code.
5. Short comments in simple English. XML doc comments with time complexity on public Core methods.
6. When done: run `dotnet test`, fix every failure, then summarize files changed and the commands you used to verify.
````

---

## PHASE 0: Prepare the repo for the team (do this FIRST)

````text
[paste Common header here]

TASK: PHASE 0 = prepare the repository so 4 people can work in parallel without touching each other's files.
Do NOT implement any feature logic. Read EVERY file in the /design folder first.

A) DESIGN NOTES
   Write docs/DESIGN_NOTES.md: list of screens (names + purpose), navigation flow,
   color palette (hex), fonts and sizes, spacing scale, reusable components
   (buttons, cards, inputs, badges), icons used, and any states shown in the design.
   If the design has different screens than ARCHITECTURE.md section 5.3, list the
   differences at the end of the file (do NOT edit ARCHITECTURE.md for this).

B) MOBILE SKELETON (/mobile, Expo blank JavaScript template if it does not exist)
   - Install with `npx expo install`: @react-navigation/native, @react-navigation/native-stack,
     @react-navigation/bottom-tabs, react-native-screens, react-native-safe-area-context, react-native-svg
   - src/theme/colors.js, typography.js, spacing.js taken from the design.
   - src/components/ui/: Button, Card, ScreenContainer, LoadingView, ErrorView, EmptyView
     (generic, themed, no business logic).
   - src/services/http.js exporting:
       API_URL (= process.env.EXPO_PUBLIC_API_URL ?? "http://localhost:5000")
       request(method, path, body?) -> parsed JSON (null for 204)
         * 10 second timeout (AbortController), JSON headers
         * if !response.ok: read { message } from the body and throw Error(message) with .status set
         * network failure: throw Error("Server not reachable. Check Wi-Fi and the API address.")
       chartUrl(relativePath) -> API_URL + relativePath
   - src/navigation/routes.js: constants for route names and a comment listing the params:
       RouteResult { journey }, ActiveJourney { journeyId }, JourneyDetail { journeyId }
   - src/navigation/AppNavigator.js: stack + bottom tabs following the design.
   - ONE placeholder file per screen (LoginScreen, HomeScreen, StartJourneyScreen,
     RouteResultScreen, ActiveJourneyScreen, HistoryScreen, JourneyDetailScreen,
     DashboardScreen) that only shows its own name inside ScreenContainer.
   - src/mocks/journeyMocks.js, historyMocks.js, dashboardMocks.js: sample data in
     EXACTLY the shapes of the API contract (see F below). Dashboard mock uses 3 chart entries.
   - mobile/.env.example with EXPO_PUBLIC_API_URL=http://192.168.1.5:5000
   - App.js renders AppNavigator.
   Each teammate will later edit ONLY their own screens/api/mock file, so keep files small and separate.

C) BACKEND GAP CHECK (add only what is missing, do not break tests)
   - GET /api/health -> 200 { "status": "ok" }
   - GET /api/places -> 200 JSON array of place names from the RoadGraph
   - app.UseStaticFiles() enabled; folder backend/src/SafeGo.Api/wwwroot/charts/ exists with a .gitkeep
   - Kestrel listens on http://0.0.0.0:5000 in Development (launchSettings.json)
   - Config key "Charts:Folder" (default: wwwroot/charts under the content root)
   - CORS open in Development only
   - Add xUnit API tests for health and places if missing.

D) ANALYSIS SKELETON (/analysis, no logic)
   requirements.txt (pandas, numpy, matplotlib, seaborn, psycopg2-binary, python-dotenv, pytest),
   .env.example (DATABASE_URL=..., DATA_SOURCE=csv), empty modules with a one-line docstring:
   config.py, db.py, generate_data.py, cleaning.py, eda.py, charts.py, run_analysis.py,
   tests/__init__.py, data/.gitkeep, notebooks/.gitkeep

E) .gitignore: add wwwroot charts *.png and insights.json (keep .gitkeep), analysis/data/*.csv,
   analysis/.env, mobile/.env, node_modules, bin, obj, .vs, __pycache__, .venv, backend/logs/

F) CONTRACT CLARIFICATIONS: update ARCHITECTURE.md section 6.6 (you may edit it) with exactly this:
   - GET /api/journeys/{id}/timeline -> 200 array of
       { "eventType": "SOS", "priority": 1, "place": "D", "note": null, "timestamp": "2026-11-02T10:20:00Z" }
     in processing (time) order.
   - GET /api/journeys?userId=&sort=&date=&place=
       userId required (400 if empty); sort = newest (default) | oldest;
       date = yyyy-MM-dd returns journeys of THAT day only; place = matches start, destination
       or any place on the route (case-insensitive). Items have the same shape as the Journey JSON.
   - GET /api/dashboard/charts -> 200
       { "generatedAt": "2026-11-02T10:00:00Z" | null, "insights": ["..."],
         "charts": [ { "name": "sos_per_hour", "title": "SOS events per hour", "url": "/charts/sos_per_hour.png" } ] }
     url is a RELATIVE path; the app adds API_URL. Empty folder returns charts: [] and insights: [].
   - POST /api/journeys/{id}/events accepts: STARTED, LOCATION_UPDATE, IM_SAFE, SAFETY_CHECK, DEVIATION, SOS, ARRIVED.
   - Latency log (Phase 7) format: backend/logs/latency.csv with columns timestampUtc,method,path,status,durationMs

G) README.md: add a "Team workflow" section (branches, pull before work, PR rules, who owns which folder
   as in the team plan) and the run commands from ARCHITECTURE.md section 13.

When finished: run `dotnet test` and `npx expo start` (it must start without errors) and print the folder tree.
````

**After Phase 0:** commit to `main`, push, then create 4 branches and tell the team to `git pull`.

---

## PHASE 3: Linked List (event timeline)

````text
[paste Common header here]

TASK: implement PHASE 3 only (timeline with a hand-written linked list). Do not touch HistoryService (Phase 4).

A) SafeGo.Core/History/EventHistory.cs (hand-written singly linked list, NOT LinkedList<T>)
   - private/internal class Node { JourneyEvent Event; Node? Next; }
   - head and tail pointers, Count
   - Append(JourneyEvent e): O(1) using the tail pointer
   - implements IEnumerable<JourneyEvent> (yield from head to tail)
   - ToList() -> List<JourneyEvent>, IsEmpty, First / Last (JourneyEvent?)
   - XML docs with complexity (Append O(1), enumeration O(n))

B) SafeGo.Core/History/JourneyTimelines.cs
   - Dictionary<string, EventHistory>: journeyId -> timeline
   - GetOrCreate(journeyId), TryGet(journeyId, out EventHistory?), thread-safe with one lock
   - Append(journeyId, JourneyEvent)

C) Wire it in (SafeGo.Api)
   - EventProcessingService (Phase 2): after saving an event, also JourneyTimelines.Append(journeyId, event).
   - Startup: after loading journeys, load their events from the repository (GetEventsAsync) and append
     them to the timelines IN ORDER. Register JourneyTimelines as a singleton.
   - Services/TimelineService.cs: GetTimelineAsync(journeyId) -> list of events
       * journey must exist (JourneyStore) else JourneyNotFoundException
       * use the in-memory linked list; if the journey has no timeline in memory, load from the repository
   - Dtos/TimelineEventDto.cs: { eventType, priority, place, note, timestamp }
   - GET /api/journeys/{id}/timeline in JourneysController (controller only calls the service):
       200 array in time order, 404 { message: "Journey not found" }

D) xUnit TESTS
   EventHistoryTests: empty list; append 1; append 5 keeps order; Count; First and Last;
     enumeration twice gives the same result; 10000 appends stay in order.
   JourneyTimelinesTests: separate journeys have separate timelines; 100 parallel appends are all kept.
   TimelineServiceTests: processed events appear in PROCESSING order (3 normal + 1 SOS -> SOS first);
     unknown journey throws JourneyNotFoundException.
   API tests: POST 2 events, process them (worker disabled, call ProcessAllPendingAsync), GET timeline
     returns them in order; unknown journey returns 404.

E) README: add a short "Phase 3 demo": create journey, send LOCATION_UPDATE x2 then SOS, wait,
   open /api/journeys/{id}/timeline and show SOS before the normal events.
````

**Checks:** `dotnet test` green, Swagger timeline shows SOS first, PR to `main`.

---

## PHASE 4: Merge Sort + Binary Search (History endpoint)

````text
[paste Common header here]

TASK: implement PHASE 4 only (history sorting and searching).

A) SafeGo.Core/History/HistoryService.cs (hand-written, no built-in sorting or searching)
   - MergeSort(IReadOnlyList<Journey> items) -> List<Journey>
       * sorts by CreatedAt ASCENDING, STABLE (equal dates keep their original order)
       * classic top-down merge sort with a Merge(left, right) helper; returns a NEW list
       * O(n log n) time, O(n) extra space
   - LowerBound(IReadOnlyList<Journey> sortedAscending, DateTime date) -> int
       * binary search: index of the first journey with CreatedAt >= date (list length if none)
       * O(log n)
   - FilterByDay(sortedAscending, DateTime day) -> List<Journey>
       * uses TWO binary searches: LowerBound(day start) and LowerBound(next day start), returns that slice
   - FilterByPlaceLinear(items, string place) -> List<Journey>
       * LINEAR search, case-insensitive: matches Start, Destination or any place in Route
       * O(n) (document why binary search cannot be used here: text is not sorted)
   - XML docs with complexity and a comment explaining why the list is sorted ascending first.

B) SafeGo.Api
   - Services/HistoryQueryService.cs: Query(userId, sort, date?, place?) -> List<Journey>
       1. take the user's journeys from JourneyStore.All() (filter by userId)
       2. MergeSort ascending
       3. if date given: FilterByDay (binary search)
       4. if place given: FilterByPlaceLinear
       5. sort = "newest" (default) -> reverse the list; "oldest" -> keep
       invalid sort value or invalid date format -> ArgumentException
   - GET /api/journeys?userId=&sort=&date=&place= in JourneysController (do not break POST and GET {id}):
       400 { message } if userId is empty or the date or sort is invalid; 200 list (empty list is OK)
   - Register HistoryQueryService.

C) xUnit TESTS
   HistoryServiceTests (use built-in sorting ONLY inside the test to build the expected result):
     - MergeSort: empty, single, already sorted, reverse sorted, random 500 items match the expected order,
       duplicates are STABLE, the original list is not modified
     - LowerBound: found first/middle/last, date before all (0), date after all (Count),
       duplicates return the FIRST matching index
     - FilterByDay returns only that day, empty day returns empty
     - FilterByPlaceLinear: match on start, destination and a middle place, case-insensitive, no match
   HistoryQueryServiceTests: sort newest and oldest, day filter, place filter, both filters together, other users excluded.
   API tests: 200 with data, 400 without userId, 400 with a bad date.

D) README: add "Phase 4 demo" (create 3 journeys, call history with sort=newest, date and place filters).
````

**Checks:** `dotnet test` green, Swagger history works, PR to `main`. Tell **Aimen** that the endpoint is ready.

---

## PHASE 7: Integration and polish (after everyone merged)

````text
[paste Common header here]

TASK: implement PHASE 7 (real-time alert, latency log, scripts, final polish). All other phases are merged.

A) SignalR live alert (SafeGo.Api)
   - Hubs/AlertsHub.cs mapped at /hubs/alerts
   - AlertService (IAlertService) broadcasts an "SosAlert" message
     { journeyId, userId, place, timestamp } to all clients when SOS is processed
     (keep the log line; keep tests passing with a fake hub context)
   - Do not change the HTTP API contract.

B) Latency middleware
   - Middleware that measures every request and appends a line to backend/logs/latency.csv:
     columns timestampUtc,method,path,status,durationMs (create folder and header if missing,
     thread-safe, ignore /swagger and /charts)
   - Config "Latency:Enabled" (default true; tests disable it).

C) Scripts in the repo root
   - run_all.ps1 (Windows) and run_all.sh: start the backend and `npx expo start` in separate windows/terminals,
     and print the laptop LAN IP so the team can set EXPO_PUBLIC_API_URL.
   - Do not start Python automatically; print the command for it.

D) Final polish
   - README.md: project description, screenshots placeholder, full setup from scratch, how to run each part,
     test commands, team/credits section.
   - ARCHITECTURE.md: update section 14 (mark finished phases) and any contract changes.
   - Remove dead code and unused usings; run `dotnet format` if available.

E) Add tests for the latency middleware (line written, header created once) and run the full suite.
````

**Final checklist (aap):** `dotnet test`, `pytest`, `npx expo start` on a real phone, the full demo flow (start journey, SOS, timeline, history, dashboard).

---

## Git steps (short)

```bash
git checkout main && git pull origin main
git checkout -b feature/backend-history
# ... work, test ...
git add . && git commit -m "feat(history): linked list timeline"
git push origin feature/backend-history   # then open a PR to main
```

## Viva notes (you must be able to explain)
- Why a linked list with a tail pointer (O(1) append) and what its drawback is (no random access).
- Why merge sort (stable, always O(n log n)) and why the list must be sorted before binary search.
- Why linear search is used for place names.
- Why `PriorityQueue` needs an arrival counter.
