# P07 - Aliyan - Mobile Phase C: real API on your phone + polish

You are working on ONE part of **SafeGo**, a 4-person university project: the mobile JOURNEY flow.
This prompt switches the journey screens from mock data to the real backend.

## Start only after
- Huzaifa's Phase 3 (timeline endpoint) is merged into `main`.
- You have pulled `main` and merged it into your branch.
- The backend is running on the laptop and the phone is on the same Wi-Fi.

## Context you must read first
- `ARCHITECTURE.md` - section 6.6 (paths, body fields, status codes 201, 202, 400, 404).
- `mobile/src/services/http.js` (API_URL, request).
- `mobile/src/services/journeyApi.js` (mock mode).

## Rules
- Work ONLY in the journey-flow files already listed, plus `mobile/.env` locally
  (never committed).
- Do not create any new file for this phase.
- Keep the mock code working: if `USE_MOCK` is set back to `true`, the app must still run.

## Task

### A) Switch to the real backend
- Set `USE_MOCK = false` in `mobile/src/services/journeyApi.js`.

### B) LAN setup (explain the steps in the chat, do not commit `.env`)
- Windows: run `ipconfig` and find the IPv4 address (e.g. `192.168.1.5`).
- Create `mobile/.env` with:
  `EXPO_PUBLIC_API_URL=http://192.168.1.5:5000`
- Phone and laptop must be on the same Wi-Fi. Android emulator uses `http://10.0.2.2:5000`.
- Allow port 5000 in Windows Firewall (PowerShell as admin):
  `New-NetFirewallRule -DisplayName "SafeGo API 5000" -Direction Inbound -LocalPort 5000 -Protocol TCP -Action Allow`

### C) Contract check
Check every call against `ARCHITECTURE.md` section 6.6 (paths, camelCase body fields, status codes
201 / 202 / 400 / 404). Fix mismatches in the app only, never in the backend.

### D) Error handling on a real network
- Friendly messages for "Server not reachable", "No route found", "Journey not found".
- A retry button.
- No crash when the backend stops in the middle of a journey: polling shows a small
  "Connection lost, retrying" banner.

### E) Polish
- Loading spinners, button press feedback, keyboard handling on login/start, safe-area spacing,
  readable text on small phones.
- Search the journey files for hard-coded colors and replace them with theme values.
- No console warnings.

## Definition of done
Run on a real phone and paste a manual test checklist with results:
- login,
- start Home -> Uni (expect Home, B, D, Uni and 11 min),
- I'm Safe,
- Next place until arrival,
- SOS,
- check the rows in Supabase `journey_events`.

Run `npx expo start` and make sure there are no errors/warnings.

## After Cursor finishes (run in terminal)
```
git add .
git commit -m "feat(mobile): phase C real api and polish"
git push origin feature/mobile-journey
```
Then update the Pull Request / open it if not open yet. Do not commit `mobile/.env` or
`node_modules`.
