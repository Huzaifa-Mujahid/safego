# P06 - Aliyan - Mobile Phase B: active journey, SOS, safety check, timeline (mock)

You are working on ONE part of **SafeGo**, a 4-person university project: the mobile JOURNEY flow.
This prompt continues after Phase A works with mock data.

## Context you must read first
- `ARCHITECTURE.md` - sections 5.3, 5.4, 6.5 and 6.6.
- `docs/DESIGN_NOTES.md` and `Design/5.png`, `6.png`, `7.png`, `8.png`.
- Phase A is already on `main`: contexts, `journeyApi.js`, mocks and the route flow work with
  `USE_MOCK = true`. Do not change unrelated files.

## Rules
- Use ONLY theme values and `components/ui/` components.
- No new libraries. Small files, short comments in simple English.
- Every call goes through `mobile/src/services/journeyApi.js`.

## Your files
- `mobile/src/screens/ActiveJourneyScreen.js`
- `mobile/src/components/journey/StatusBadge.js`, `TimelineList.js`, `SosButton.js`,
  `SafetyCheckModal.js`
- `mobile/src/services/journeyApi.js` (small additions only)
- `mobile/src/mocks/journeyMocks.js` (store mock events)
- Phase A files only if a small fix is needed

## Task

### A) ActiveJourneyScreen (params: `{ journeyId }`)
Following the design:
- Header: route (`RouteMap` with the current place highlighted), ETA text, status badge
  (ACTIVE green, SOS red, COMPLETED grey/blue).
- Poll `getJourney(journeyId)` every 5 seconds; clean up the interval on unmount; update the badge
  when the status changes.
- Buttons:
  - "I'm Safe" -> `sendEvent(id, "IM_SAFE")`
  - "SOS" -> big red button; ask for confirmation first (Alert or hold for 2 seconds), then
    `sendEvent(id, "SOS")`; after it the screen shows the red SOS state.
  - "Next place" (demo of movement) -> moves `currentIndex` forward along the route and sends
    `LOCATION_UPDATE` with the place. When the destination is reached it sends `ARRIVED` and shows
    the completed state with a summary and a "Done" button.
- Disable buttons while a request is running; show a small non-blocking error message if a request
  fails.
- Timeline: loads `getTimeline(journeyId)` on mount, after every sent event and every 5 seconds.
  Each row: icon/color by `eventType`, event name, place, time `HH:mm`.
  Newest at the bottom, auto scroll. SOS rows are visually strong. Empty state: "No events yet".

### B) components/journey/SafetyCheckModal.js
- "Are you okay?" with Yes, No and a visible 20 second countdown.
- Yes -> `IM_SAFE`; No -> `SOS`; countdown reaches 0 with no answer -> `SOS`.
- When it opens, first send `SAFETY_CHECK`.
- Opened by a timer (`const SAFETY_CHECK_INTERVAL_MS = 60000` at the top of the file) and by a small
  "Test safety check" button shown only when `const SHOW_DEV_TOOLS = true`.
- Stop all timers when the journey is COMPLETED or SOS.

### C) Mocks
- Mock `sendEvent` stores events in a module-level array.
- Mock `getTimeline` returns that array in order.
- Mock `getJourney` returns status `"SOS"` after an SOS was sent and `"COMPLETED"` after `ARRIVED`.

### D) No timer leaks
Leaving the screen must not leave timers running (no warnings about state updates on unmounted
components).

## Definition of done
With `USE_MOCK = true`, test on your phone: I'm Safe, Next place until arrival, SOS flow,
safety check yes / no / timeout. Run `npx expo start`, no errors/warnings. Summarize the files
changed and how to test.

## After Cursor finishes (run in terminal)
```
git pull --rebase origin main
git add .
git commit -m "feat(mobile): phase B active journey and sos"
git push origin main
```
Then tell the lead that `main` is updated. Do not commit `mobile/.env` or `node_modules`.
