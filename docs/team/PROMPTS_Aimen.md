# Aimen: Mobile App (History + Dashboard) and Computer Networks Report (Phase A, B, C, D)

**Branch:** `feature/mobile-history-dashboard`
**Subjects:** React Native (JavaScript), Computer Networks (report), REST/HTTP.
**Start after:** Huzaifa finishes Phase 0 and tells you to `git pull`.
**Order:** A -> B -> C -> D. Give Cursor **one prompt at a time**, check on your phone (Expo Go), commit, then the next.

**Your files only:**
- `mobile/src/screens/HistoryScreen.js`, `JourneyDetailScreen.js`, `DashboardScreen.js`
- `mobile/src/components/history/*` and `mobile/src/components/dashboard/*`
- `mobile/src/services/historyApi.js`, `dashboardApi.js`
- `mobile/src/mocks/historyMocks.js`, `dashboardMocks.js`
- `docs/network_report.md`, `docs/network_screenshots/`, `docs/tools/latency_summary.py`

**Do NOT edit:** `theme/`, `navigation/`, `services/http.js`, `components/ui/`, other screens, ARCHITECTURE.md, README.md.
If you need a change in those, ask Huzaifa.

---

## Common header (paste at the top of EVERY prompt below)

````text
You are working on ONE part of the SafeGo project inside a 4-person team: the mobile HISTORY and DASHBOARD screens (React Native, Expo, JavaScript) and the Computer Networks report.
1. Read ARCHITECTURE.md (sections 5, 6.6 and 10 matter most), docs/DESIGN_NOTES.md, and look at the matching screens in the /design folder.
   The UI must match the design.
2. Phase 0 is already on main: theme, ui components, navigation, http.js, placeholder screens and mocks exist.
3. Work ONLY in the files listed under "YOUR FILES". If another file must change, STOP and tell me.
4. Use ONLY values from src/theme/ (no hard-coded colors or font sizes) and the generic components from src/components/ui/.
5. The app has NO business logic: sorting, searching and filtering are done by the backend; the app only sends query parameters and shows the result.
6. Every backend call goes through your own api files (historyApi.js, dashboardApi.js), which use request() and chartUrl() from src/services/http.js.
   Each api file has ONE constant at the top: const USE_MOCK = true; when true it returns data from your mock file in the exact shape of
   the API contract (ARCHITECTURE.md section 6.6) after a short fake delay (300 ms).
7. Every screen handles three states: loading (LoadingView), error (ErrorView with a retry button) and empty (EmptyView).
8. Functional components and hooks only, small files, short comments in simple English, no new libraries.
9. When done: run `npx expo start`, make sure there are no errors/warnings, and summarize the files changed and how I should test.
````

---

## PHASE A: History screen and journey detail (mock data)

````text
[paste Common header here]

YOUR FILES: HistoryScreen, JourneyDetailScreen, components/history/*, services/historyApi.js, mocks/historyMocks.js.

TASK: PHASE A = history list and journey detail. USE_MOCK = true.

A) services/historyApi.js exports:
   getHistory({ userId, sort, date, place })   GET /api/journeys?userId=&sort=&date=&place=   -> Journey[]
        (sort = "newest" | "oldest"; date = "yyyy-MM-dd"; omit empty parameters; URL-encode every value)
   getJourneyTimeline(journeyId)               GET /api/journeys/{id}/timeline -> [{ eventType, priority, place, note, timestamp }]
   getJourneyById(journeyId)                   GET /api/journeys/{id}
   Mock mode: 12 journeys over several days (different routes, statuses ACTIVE/COMPLETED/SOS). The mock must really apply
   sort, date and place so the screen can be tested (this is only a MOCK of what the backend does).

B) HistoryScreen (follow the design):
   - userId comes from UserContext (import { useUser } from "../context/UserContext"). If that file does not exist yet on main,
     use a temporary constant "U-1" and tell me.
   - Journey list (FlatList): each card shows route text (Home > B > D > Uni), start/destination, date and time, ETA, and a status badge
     (ACTIVE, COMPLETED, SOS with different colors). Tap opens JourneyDetail with { journeyId }.
   - Controls: sort toggle (Newest / Oldest), date filter (text input yyyy-MM-dd with validation and a clear button),
     place search input (debounce 400 ms). Filters re-query the API (never filter in the app).
   - Pull to refresh, loading, error with retry, and an empty state ("No journeys found for these filters").
C) components/history/: JourneyCard.js, StatusBadge.js (own copy for history), FilterBar.js.
D) JourneyDetailScreen (params: { journeyId }): shows the journey summary (route, ETA, status, date) and the event timeline loaded with
   getJourneyTimeline (icon/color per eventType, event name, place, time HH:mm, SOS rows visually strong).
   Loading/error/empty states, pull to refresh.

Test with USE_MOCK = true: sort, date filter (valid and invalid), place search, empty result, open a detail.
````

---

## PHASE B: Dashboard screen (mock data)

````text
[paste Common header here]

YOUR FILES: DashboardScreen, components/dashboard/*, services/dashboardApi.js, mocks/dashboardMocks.js.

TASK: PHASE B = dashboard that shows the chart images made by Python. USE_MOCK = true.

A) services/dashboardApi.js exports getDashboard() -> GET /api/dashboard/charts ->
   { generatedAt: string | null, insights: string[], charts: [{ name, title, url }] }
   url is a RELATIVE path like "/charts/sos_per_hour.png"; build the full image address with chartUrl(url) from http.js.
   Mock mode: 3 charts whose url points to a public placeholder image (any https image), 3 insights, generatedAt = now.
B) DashboardScreen (follow the design):
   - Title + "Last updated" text from generatedAt (format "5 Dec 2026, 10:30"; if null show "No analysis yet").
   - "Key insights" card listing the insights strings.
   - A scrollable list of chart cards: title above, image below (resizeMode contain, width = screen width minus padding,
     aspect ratio 4:3 because charts are 800x600). Show a spinner while an image loads and a small error text if it fails.
   - Tap a chart to open it full screen in a Modal (pinch/zoom is optional) with a close button.
   - Pull to refresh, loading, error with retry, and an empty state: "No charts yet. Ask the team to run the analysis."
C) components/dashboard/: ChartCard.js, InsightsCard.js, ChartModal.js.

Test with USE_MOCK = true: normal, empty (charts = [] and insights = []), image error (bad url).
````

---

## PHASE C: Real API on your phone + polish

**Needs:** Huzaifa's Phase 4 (history) and Abdullah's Phase D (dashboard endpoint) merged into `main`.
Run `git pull origin main` first, start the backend, and ask Abdullah to run `python run_analysis.py`.

````text
[paste Common header here]

YOUR FILES: only the history/dashboard files listed above (and mobile/.env locally, never committed).

TASK: PHASE C = switch to the real backend and polish.

A) Set USE_MOCK = false in historyApi.js and dashboardApi.js. Keep the mock code (it must still work if I set the flag back to true).
B) Explain how to set EXPO_PUBLIC_API_URL in mobile/.env with my laptop LAN IP (phone and laptop on the same Wi-Fi;
   Android emulator uses http://10.0.2.2:5000) and how to allow port 5000 in Windows Firewall.
C) Check every call against ARCHITECTURE.md section 6.6 (paths, query names, status codes 200/400/404). Fix mismatches in the app only.
   Check that 400 for a bad date shows the server message, and that images load from API_URL + url on a real phone.
D) Polish: debounce works, no request storm while typing, keyboard handling, safe-area spacing, readable text on small phones,
   no hard-coded colors left (search the files), no console warnings.
E) Print a manual test checklist in the chat: history shows the journeys created by Aliyan's flow, sort newest/oldest,
   date filter, place filter, detail timeline shows SOS before normal events processed after it, dashboard shows 8 charts and insights.
````

---

## PHASE D: Computer Networks report

**Needs:** Huzaifa's Phase 7 (latency log) for the latency table. You can do the rest earlier.

````text
[paste Common header here, but your files are now ONLY: docs/network_report.md, docs/network_screenshots/.gitkeep, docs/tools/latency_summary.py]

TASK: PHASE D = Computer Networks report for SafeGo. Read ARCHITECTURE.md section 10 first.

A) docs/network_report.md with these sections (write real explanations in simple English, 1-3 short paragraphs each, adapted to SafeGo;
   leave clearly marked "[SCREENSHOT: ...]" and "[RESULT: ...]" placeholders only for things I must capture myself):
   1. Overview and the system diagram (ASCII, from ARCHITECTURE.md section 3)
   2. Client-server model: who is the client and who is the server (mobile app, C# API, Supabase, Python)
   3. Application layer: HTTP and REST, a table of ALL endpoints with method, path, request, status codes, JSON examples
   4. Transport layer: TCP, ports table (API 5000, Expo/Metro 8081, PostgreSQL 5432 and the Supabase pooler port), why HTTP uses TCP
   5. IP addressing and LAN: why a phone cannot use localhost, LAN IP, same Wi-Fi, 10.0.2.2 for the Android emulator,
      steps to find the IP (ipconfig) and how the app uses it
   6. DNS: how the Supabase hostname becomes an IP (command: nslookup <host>; [RESULT] placeholder)
   7. Security: TLS/HTTPS to Supabase (SSL Mode=Require), why secrets are not in git, Row Level Security, CORS explained
   8. Real-time communication: polling every 5 seconds vs SignalR/WebSocket (Phase 7), pros and cons
   9. Performance: latency and throughput, how backend/logs/latency.csv is produced, a table to fill with the output of
      latency_summary.py ([RESULT] placeholder)
   10. Packet capture with Wireshark: step by step (choose the Wi-Fi interface, filter: http && tcp.port == 5000,
       send POST /api/journeys from the app or Swagger, find the TCP 3-way handshake SYN / SYN-ACK / ACK, the HTTP request and the
       HTTP 201 response), what each part shows, and [SCREENSHOT] placeholders with a caption for each
   11. Tools and commands used: ping, nslookup, netstat -ano | findstr 5000, curl examples, Postman/Swagger
   12. Conclusion
B) docs/tools/latency_summary.py (standard library only: csv, statistics, argparse):
   reads backend/logs/latency.csv (columns: timestampUtc,method,path,status,durationMs; default path relative to the repo root, --file to override),
   normalizes paths (journey IDs like J-101 -> {id}), and prints a table per "METHOD path": count, average, median, min, max, 95th percentile (ms).
   Clear message if the file is missing or empty. Include a small pytest-free self check: `python latency_summary.py --self-test`.
C) docs/network_screenshots/.gitkeep and a short README line inside the report explaining where screenshots go.

Do not invent measurements or screenshots. Placeholders only. At the end list exactly what I must capture manually.
````

---

## Git steps (short)
```bash
git checkout main && git pull origin main
git checkout -b feature/mobile-history-dashboard
# ... work, test on the phone ...
git add . && git commit -m "feat(mobile): history and dashboard screens"
git push origin feature/mobile-history-dashboard     # then open a PR to main
```
Pull `main` into your branch every day. Never commit `mobile/.env` or `node_modules`.

## Viva notes (you must be able to explain)
- The app never sorts or searches history itself: the backend does it with merge sort and binary search.
- How the dashboard gets images: Python makes PNG files, C# serves them as static files, the app loads them by URL.
- Every Computer Networks concept in your report and where it appears in SafeGo (client-server, HTTP methods and status codes,
  TCP/ports, LAN IP, DNS, TLS, CORS, polling vs WebSocket, latency).
- What the TCP 3-way handshake looks like in your Wireshark screenshot.
