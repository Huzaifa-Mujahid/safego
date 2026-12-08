# P08 - Aimen - Mobile Phase A + B: history, journey detail, dashboard (mock)

You are working on ONE part of **SafeGo**, a 4-person university project: the mobile HISTORY and
DASHBOARD screens (React Native, Expo, JavaScript).

> This prompt has **two parts**. Do Part 1 fully (test + commit), then Part 2 fully (test + commit).
> Do not paste both into Cursor at the same time.

## Context you must read first
- `ARCHITECTURE.md` - sections 5, 6.6 and 10.
- `docs/DESIGN_NOTES.md` and `Design/9.png`, `12.png` for History and Journey Details.
- Phase 0 is already on `main`: theme, UI components, navigation, `http.js`, placeholder screens
  and mocks exist.

## Rules
- Use ONLY values from `mobile/src/theme/` and the generic components from
  `mobile/src/components/ui/`. No hard-coded colors or font sizes.
- The app has NO business logic: sorting, searching and filtering are done by the backend. The app
  only sends query parameters and shows the result.
- Every screen handles three states: loading (`LoadingView`), error (`ErrorView` with retry) and
  empty (`EmptyView`).
- Functional components and hooks only, small files, short comments, no new libraries.

## Your files
- `mobile/src/screens/HistoryScreen.js`, `JourneyDetailScreen.js`, `DashboardScreen.js`
- `mobile/src/components/history/*`
- `mobile/src/components/dashboard/*`
- `mobile/src/services/historyApi.js`, `dashboardApi.js`
- `mobile/src/mocks/historyMocks.js`, `dashboardMocks.js`
- Do NOT edit `theme/`, `navigation/`, `services/http.js`, `components/ui/`, other screens,
  `ARCHITECTURE.md`, `README.md`. If you need a change there, STOP and tell me.

---

# PART 1 - History and Journey Detail (mock)

### A) services/historyApi.js
`const USE_MOCK = true;` at the top. Exports:
- `getHistory({ userId, sort, date, place })` -> `GET /api/journeys?userId=&sort=&date=&place=` -> `Journey[]`
  (`sort` = `"newest"` | `"oldest"`, `date` = `yyyy-MM-dd`; omit empty parameters;
  URL-encode every value)
- `getJourneyTimeline(journeyId)` -> `GET /api/journeys/{id}/timeline`
- `getJourneyById(journeyId)` -> `GET /api/journeys/{id}`

Mock mode: 12 journeys over several days (different routes, statuses ACTIVE/COMPLETED/SOS).
The mock must really apply sort, date and place so the screen can be tested (this is only a MOCK of
what the backend does).

### B) HistoryScreen
- `userId` comes from `UserContext` (`import { useUser } from "../context/UserContext"`).
  If that file does not exist yet on `main`, use a temporary constant `"U-1"` and tell me.
- Journey list (`FlatList`): each card shows route text (Home > B > D > Uni), start/destination,
  date and time, ETA, and a status badge (ACTIVE, COMPLETED, SOS with different colors).
  Tap opens JourneyDetail with `{ journeyId }`.
- Controls: sort toggle (Newest / Oldest), date filter (text input `yyyy-MM-dd` with validation and
  a clear button), place search input (debounce 400 ms). Filters re-query the API (never filter in
  the app).
- Pull to refresh, loading, error with retry, and an empty state
  ("No journeys found for these filters").

### C) components/history/
`JourneyCard.js`, `StatusBadge.js` (own copy for history), `FilterBar.js`.

### D) JourneyDetailScreen (params: `{ journeyId }`)
- Journey summary (route, ETA, status, date) and the event timeline loaded with
  `getJourneyTimeline` (icon/color per `eventType`, event name, place, time `HH:mm`, SOS rows
  visually strong).
- Loading / error / empty states, pull to refresh.

### Part 1 done when
`USE_MOCK = true`: sort, date filter (valid and invalid), place search, empty result, open a detail.

### Commit Part 1
```
git pull --rebase origin main
git add .
git commit -m "feat(mobile): phase A history and journey detail"
git push origin main
```

---

# PART 2 - Dashboard (mock)

### A) services/dashboardApi.js
`const USE_MOCK = true;` at the top. Exports `getDashboard()` -> `GET /api/dashboard/charts` ->
`{ generatedAt: string | null, insights: string[], charts: [{ name, title, url }] }`.
`url` is a RELATIVE path like `"/charts/sos_per_hour.png"`; build the full image address with
`chartUrl(url)` from `http.js`.
Mock mode: 3 charts whose url points to a public placeholder image (any https image), 3 insights,
`generatedAt = now`.

### B) DashboardScreen
- Title + "Last updated" text from `generatedAt` (format `"5 Dec 2026, 10:30"`; if null show
  `"No analysis yet"`).
- "Key insights" card listing the insight strings.
- A scrollable list of chart cards: title above, image below (`resizeMode="contain"`,
  width = screen width minus padding, aspect ratio 4:3 because charts are 800x600).
  Show a spinner while an image loads and a small error text if it fails.
- Tap a chart to open it full screen in a `Modal` (pinch/zoom optional) with a close button.
- Pull to refresh, loading, error with retry, and an empty state:
  `"No charts yet. Ask the team to run the analysis."`

### C) components/dashboard/
`ChartCard.js`, `InsightsCard.js`, `ChartModal.js`.

### Part 2 done when
`USE_MOCK = true`: normal, empty (charts = [] and insights = []), image error (bad url).

### Commit Part 2
```
git pull --rebase origin main
git add .
git commit -m "feat(mobile): phase B dashboard"
git push origin main
```

---

## Final definition of done
Run `npx expo start`, make sure there are no errors/warnings, and summarize every file changed and
how I should test both parts. Then tell the lead that `main` is updated.

Do not commit `mobile/.env` or `node_modules`.
