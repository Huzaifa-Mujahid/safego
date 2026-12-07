# Aliyan: Mobile App, Journey Flow (Phase A, B, C)

**Branch:** `feature/mobile-journey`
**Subjects:** React Native (JavaScript), REST/HTTP (Computer Networks side).
**Start after:** Huzaifa finishes Phase 0 and tells you to `git pull`.
**Order:** A -> B -> C. Give Cursor **one prompt at a time**, check on your phone (Expo Go), commit, then the next.

**Your files only (inside `mobile/src/`):**
- `screens/LoginScreen.js`, `HomeScreen.js`, `StartJourneyScreen.js`, `RouteResultScreen.js`, `ActiveJourneyScreen.js`
- `components/journey/*` (RouteMap, StatusBadge, TimelineList, SafetyCheckModal, SosButton ...)
- `context/UserContext.js`, `context/JourneyContext.js`
- `services/journeyApi.js` and `mocks/journeyMocks.js`

**Do NOT edit:** `theme/`, `navigation/`, `services/http.js`, `components/ui/`, other screens, ARCHITECTURE.md, README.md.
If you need a change in those, ask Huzaifa.

---

## Common header (paste at the top of EVERY prompt below)

````text
You are working on ONE part of the SafeGo project inside a 4-person team: the mobile JOURNEY flow (React Native, Expo, JavaScript).
1. Read ARCHITECTURE.md (sections 5 and 6.6 matter most), docs/DESIGN_NOTES.md, and look at the matching screens in the /design folder.
   The UI must match the design.
2. Phase 0 is already on main: theme, ui components, navigation, http.js, placeholder screens and mocks exist.
3. Work ONLY in the files listed under "YOUR FILES". If another file must change, STOP and tell me.
4. Use ONLY values from src/theme/ (no hard-coded colors or font sizes) and the generic components from src/components/ui/.
5. The app has NO business logic: it never computes routes, ETA or priorities; it only shows what the API returns.
6. Every backend call goes through src/services/journeyApi.js, which uses request() from src/services/http.js.
   journeyApi.js has ONE constant at the top: const USE_MOCK = true; when true it returns data from src/mocks/journeyMocks.js
   in the exact shape of the API contract (ARCHITECTURE.md section 6.6) after a short fake delay (300 ms).
7. Every screen handles three states: loading (LoadingView), error (ErrorView with a retry button) and empty (EmptyView) where it makes sense.
8. Functional components and hooks only, small files, short comments in simple English, no new libraries.
9. When done: run `npx expo start`, make sure there are no errors/warnings, and summarize the files changed and how I should test.
````

---

## PHASE A: Start-journey flow (works fully with mock data)

````text
[paste Common header here]

YOUR FILES: LoginScreen, HomeScreen, StartJourneyScreen, RouteResultScreen, components/journey/RouteMap.js,
context/UserContext.js, context/JourneyContext.js, services/journeyApi.js, mocks/journeyMocks.js.

TASK: PHASE A = login, home, start journey and route result.

A) context/UserContext.js: { userId, name, login(name), logout() } kept in memory (no AsyncStorage).
   userId is built from the name, e.g. "U-" + lowercase name without spaces.
   context/JourneyContext.js: { activeJourney, setActiveJourney, clearJourney }.
   Providers must wrap the app WITHOUT editing App.js or navigation: export a combined <JourneyProviders> component and tell me
   the single line Huzaifa must add in App.js.

B) services/journeyApi.js exports:
   getPlaces()                        GET  /api/places                    -> string[]
   startJourney(userId, start, destination)  POST /api/journeys           -> { id, route, etaMinutes, status, ... }
   getJourney(id)                     GET  /api/journeys/{id}
   sendEvent(journeyId, eventType, place?, note?)  POST /api/journeys/{id}/events -> { accepted, priority }
   getTimeline(journeyId)             GET  /api/journeys/{id}/timeline    -> [{ eventType, priority, place, note, timestamp }]
   In mock mode: startJourney returns the mock J-101 (route Home, B, D, Uni, 11 minutes); if start equals destination or
   destination is "Nowhere" throw Error("No route found") with status 404 to test the error state.

C) LoginScreen: name input + Continue button (disabled when empty), then go to Home.
D) HomeScreen: greeting with the name, big "Start journey" button, shortcuts to History and Dashboard (navigate by route names
   from navigation/routes.js), logout.
E) StartJourneyScreen: loads places with getPlaces(); two pickers (From, To) following the design; swap button;
   "Find route" is disabled until both are chosen and different; on press call startJourney, show loading,
   show the server message on error (for example "No route found"), on success navigate to RouteResult with { journey }.
F) components/journey/RouteMap.js (react-native-svg): draws the route places as nodes on a clean path (horizontal for up to 4 places,
   wrapping/zig-zag for more), highlights the start and the destination, labels each node. Props: route (string[]),
   currentIndex (number, optional) to highlight the current place. The API has no per-segment minutes, so show only the places.
G) RouteResultScreen: shows RouteMap, total ETA ("11 min"), start and destination, and a "Start journey" button.
   On press: setActiveJourney(journey), call sendEvent(journey.id, "STARTED"), then navigate to ActiveJourney with { journeyId }.
   Also a "Back" option.

Test with USE_MOCK = true. Show me how to test: normal route, same start/destination, "Nowhere" error.
````

---

## PHASE B: Active journey (I'm Safe, SOS, safety check, timeline)

````text
[paste Common header here]

YOUR FILES: ActiveJourneyScreen, components/journey/* (StatusBadge, TimelineList, SosButton, SafetyCheckModal),
services/journeyApi.js, mocks/journeyMocks.js (and Phase A files if a small fix is needed).

TASK: PHASE B = the live journey screen. Still with USE_MOCK = true.

A) ActiveJourneyScreen (params: { journeyId }), following the design:
   - Header: route (RouteMap with the current place highlighted), ETA text, status badge (ACTIVE green, SOS red, COMPLETED grey/blue)
   - Poll getJourney(journeyId) every 5 seconds (clean up the interval on unmount); update the badge when the status changes.
   - Buttons:
       "I'm Safe"   -> sendEvent(id, "IM_SAFE")
       "SOS"        -> big red button; asks for confirmation first (Alert or hold for 2 seconds), then sendEvent(id, "SOS"); after it the screen shows the red SOS state
       "Next place" (demo of movement) -> moves currentIndex forward along the route and sends LOCATION_UPDATE with place;
                     when the destination is reached it sends ARRIVED and shows the completed state with a summary and a "Done" button
   - Disable buttons while a request is running; show a small non-blocking error message if a request fails.
   - Timeline (TimelineList): loads getTimeline(journeyId) on mount, after every sent event and every 5 seconds.
     Each row: icon/color by eventType, event name, place, time (HH:mm). Newest at the bottom, auto scroll.
     SOS rows are visually strong. Empty state: "No events yet".
B) components/journey/SafetyCheckModal.js: "Are you okay?" with Yes, No and a visible 20 second countdown.
   Yes -> IM_SAFE; No -> SOS; countdown reaches 0 with no answer -> SOS. When it opens, first send SAFETY_CHECK.
   Opened by a timer (constant SAFETY_CHECK_INTERVAL_MS = 60000 at the top of the file) and by a small
   "Test safety check" button shown only when a constant SHOW_DEV_TOOLS = true.
   Stop all timers when the journey is COMPLETED or SOS.
C) Mocks: mock sendEvent stores events in a module-level array; mock getTimeline returns that array in order;
   mock getJourney returns status "SOS" after an SOS was sent and "COMPLETED" after ARRIVED.
D) Make sure leaving the screen does not leave timers running (no warnings about state updates on unmounted components).

Test with USE_MOCK = true: I'm Safe, Next place until arrival, SOS flow, safety check yes/no/timeout.
````

---

## PHASE C: Real API on your phone + polish

**Needs:** Huzaifa's Phase 3 (timeline) merged into `main`. Run `git pull origin main` first, start the backend.

````text
[paste Common header here]

YOUR FILES: only the journey-flow files already listed (and mobile/.env locally, never committed).

TASK: PHASE C = switch to the real backend and polish.

A) Set USE_MOCK = false in services/journeyApi.js. Keep the mock code (it must still work if I set the flag back to true).
B) Explain exactly how to find my laptop LAN IP and set EXPO_PUBLIC_API_URL in mobile/.env (Windows: ipconfig; phone and laptop on the same Wi-Fi;
   Android emulator uses http://10.0.2.2:5000), and how to allow port 5000 in Windows Firewall.
C) Check every call matches ARCHITECTURE.md section 6.6 (paths, body field names in camelCase, status codes: 201, 202, 400, 404).
   Fix any mismatch in the app (not in the backend).
D) Error handling on a real network: friendly messages for "Server not reachable", "No route found", "Journey not found";
   a retry button; no crash when the backend stops in the middle of a journey (polling shows a small "Connection lost, retrying" banner).
E) Polish: loading skeletons or spinners, button press feedback, keyboard handling on the login and start screens,
   safe-area spacing, text sizes readable on small phones, no hard-coded colors left (search the files).
F) Do not create any new file for this. Print a manual test checklist in the chat:
   login, start Home->Uni (expect Home,B,D,Uni and 11 min), I'm Safe, next place until arrival, SOS, check the rows in Supabase journey_events.

Verify on a real phone and summarize what you tested.
````

---

## Git steps (short)
```bash
git checkout main && git pull origin main
git checkout -b feature/mobile-journey
# ... work, test on the phone ...
git add . && git commit -m "feat(mobile): start journey flow"
git push origin feature/mobile-journey     # then open a PR to main
```
Pull `main` into your branch every day. Never commit `mobile/.env` or `node_modules`.

## Viva notes (you must be able to explain)
- The mobile app only talks to the C# API (never to Supabase or Python).
- What each event type means and which priority the backend gives it (SOS 1, safety check 2, normal 3).
- Why the app polls every 5 seconds and what could replace it (SignalR).
- What happens when the user does not answer the safety check (SOS) and why.
- Why the app uses a LAN IP and not `localhost` on a phone (Computer Networks).
