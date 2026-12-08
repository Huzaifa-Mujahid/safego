# P05 - Aliyan - Mobile Phase A: login, home, start journey, route result (mock)

You are working on ONE part of **SafeGo**, a 4-person university project: the mobile JOURNEY flow
(React Native, Expo, JavaScript).

## Context you must read first
- `ARCHITECTURE.md` - sections 5 and 6.6 matter most.
- `docs/DESIGN_NOTES.md` and the matching screens in `Design/` (1, 2, 4, 5). The UI must match.
- Phase 0 is already on `main`: theme, UI components, navigation, `http.js`, placeholder screens
  and mocks exist. Do not change them unless this prompt says so.

## Rules
- Use ONLY values from `mobile/src/theme/` (no hard-coded colors or font sizes) and the generic
  components from `mobile/src/components/ui/`.
- The app has NO business logic: it never computes routes, ETA or priorities. It only shows what
  the API returns.
- Functional components and hooks only, small files, short comments in simple English, no new
  libraries.
- Every backend call goes through `mobile/src/services/journeyApi.js`, which uses `request()` from
  `mobile/src/services/http.js`.

## Your files
- `mobile/src/screens/LoginScreen.js`, `HomeScreen.js`, `StartJourneyScreen.js`, `RouteResultScreen.js`
- `mobile/src/components/journey/RouteMap.js`
- `mobile/src/context/UserContext.js`, `JourneyContext.js`, `JourneyProviders.js`
- `mobile/src/services/journeyApi.js`
- `mobile/src/mocks/journeyMocks.js`
- `mobile/App.js` - ONLY add the `<JourneyProviders>` wrapper (one change, mention it in the commit message)

## Task

### A) Contexts
- `UserContext.js`: `{ userId, name, login(name), logout() }` kept in memory (no AsyncStorage).
  `userId` is built from the name, e.g. `"U-" + name.toLowerCase().replace(/\s+/g, "")`.
- `JourneyContext.js`: `{ activeJourney, setActiveJourney, clearJourney }`.
- `JourneyProviders.js`: combines both providers and exports `<JourneyProviders>`.
- In `App.js`, wrap `<AppNavigator />` with `<JourneyProviders>` inside `NavigationContainer`.

### B) services/journeyApi.js
One constant at the top: `const USE_MOCK = true;`
When true, return data from `mocks/journeyMocks.js` after a fake delay of 300 ms in the exact shape
of the API contract (ARCHITECTURE.md 6.6). Exports:
- `getPlaces()` -> `GET /api/places` -> `string[]`
- `startJourney(userId, start, destination)` -> `POST /api/journeys`
- `getJourney(id)` -> `GET /api/journeys/{id}`
- `sendEvent(journeyId, eventType, place?, note?)` -> `POST /api/journeys/{id}/events`
- `getTimeline(journeyId)` -> `GET /api/journeys/{id}/timeline`

Mock rules:
- `startJourney` returns mock `J-101` (route Home, B, D, Uni, 11 minutes).
- If start equals destination OR destination is `"Nowhere"`, throw
  `Error("No route found")` with `.status = 404` so the error state can be tested.

### C) LoginScreen
- Name input + Continue button (disabled when empty).
- On press: `login(name)` then `navigation.replace(ROUTES.Main)`.

### D) HomeScreen
- Greeting with the name.
- Big "Start journey" button -> `navigation.navigate(ROUTES.StartJourney)`.
- Shortcuts to History and Dashboard (route names from `navigation/routes.js`).
- Logout (clears user, returns to Login).

### E) StartJourneyScreen
- Load places with `getPlaces()`; show loading / error with retry.
- Two pickers (From, To) following the design. No new library: use a Pressable field that opens a
  Modal with the place list.
- Swap button.
- "Find route" disabled until both are chosen and different.
- On press: call `startJourney`, show loading, show the server message on error
  (for example "No route found"), on success `navigation.navigate(ROUTES.RouteResult, { journey })`.

### F) components/journey/RouteMap.js (react-native-svg)
- Draws the route places as nodes on a clean path (horizontal for up to 4 places, wrapping/zig-zag
  for more), highlights the start and destination, labels each node.
- Props: `route` (string[]), `currentIndex` (number, optional) to highlight the current place.
- The API has no per-segment minutes, so show only the places.

### G) RouteResultScreen
- Shows `RouteMap`, total ETA ("11 min"), start and destination.
- "Start journey" button: `setActiveJourney(journey)`, call `sendEvent(journey.id, "STARTED")`,
  then `navigation.navigate(ROUTES.ActiveJourney, { journeyId: journey.id })`.
- Also a "Back" option.

## Definition of done
With `USE_MOCK = true`, test on your phone (Expo Go) and show:
- normal route,
- same start and destination (button disabled or error),
- `"Nowhere"` -> "No route found" error.
Run `npx expo start` and make sure there are no errors/warnings. Summarize the files changed.

## After Cursor finishes (run in terminal)
```
git pull --rebase origin main
git add .
git commit -m "feat(mobile): phase A start journey flow"
git push origin main
```
Do not commit `mobile/.env` or `node_modules`.
