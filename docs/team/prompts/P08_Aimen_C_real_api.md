# P09 - Aimen - Mobile Phase C: real API on your phone + polish

You are working on ONE part of **SafeGo**: the mobile HISTORY and DASHBOARD screens.
This prompt switches both screens from mock data to the real backend.

## Start only after
- Huzaifa's Phase 4 (history endpoint) is merged into `main`.
- Abdullah's Phase D (dashboard API) is merged and he has run `python run_analysis.py`, so the
  PNG files and `insights.json` exist in `backend/src/SafeGo.Api/wwwroot/charts/`.
- You have pulled `main` and merged it into your branch.
- The backend is running and the phone is on the same Wi-Fi.

## Context you must read first
- `ARCHITECTURE.md` - section 6.6 (history and dashboard contracts).
- `mobile/src/services/http.js` (`API_URL`, `request`, `chartUrl`).

## Rules
- Work ONLY in the history/dashboard files listed in P08, plus `mobile/.env` locally
  (never committed).
- Keep the mock code: if `USE_MOCK` is set back to `true`, the app must still run.
- Small files, short comments, no new libraries, no hard-coded colors.

## Task

### A) Switch to the real backend
- Set `USE_MOCK = false` in `mobile/src/services/historyApi.js` and `dashboardApi.js`.

### B) LAN setup (explain the steps in the chat, do not commit `.env`)
- Windows: run `ipconfig` and find the IPv4 address (e.g. `192.168.1.5`).
- Create `mobile/.env` with `EXPO_PUBLIC_API_URL=http://192.168.1.5:5000`.
- Phone and laptop on the same Wi-Fi. Android emulator uses `http://10.0.2.2:5000`.
- Allow port 5000 in Windows Firewall (PowerShell as admin):
  `New-NetFirewallRule -DisplayName "SafeGo API 5000" -Direction Inbound -LocalPort 5000 -Protocol TCP -Action Allow`

### C) Contract check
Check every call against `ARCHITECTURE.md` section 6.6 (paths, query names, status codes 200 / 400 /
404). Fix mismatches in the app only.
- A bad date must show the server message (400).
- Images must load from `API_URL + url` on a real phone.

### D) Polish
- Debounce works, no request storm while typing, keyboard handling, safe-area spacing, readable
  text on small phones.
- Search the history/dashboard files for hard-coded colors and replace them with theme values.
- No console warnings.

## Definition of done
Print a manual test checklist in the chat and record the results on a real phone:
- history shows the journeys created by Aliyan's flow,
- sort newest / oldest,
- date filter,
- place filter,
- detail timeline shows SOS before normal events processed after it,
- dashboard shows 8 charts and the insights.

Run `npx expo start`, no errors/warnings. Summarize what you tested.

## After Cursor finishes (run in terminal)
```
git add .
git commit -m "feat(mobile): phase C real history and dashboard"
git push origin feature/mobile-history-dashboard
```
Then update / open the Pull Request to `main`. Do not commit `mobile/.env` or `node_modules`.
