# P12 - Huzaifa - Phase 7: SignalR, latency log, scripts and final polish

You are the lead developer on **SafeGo** (4-person university project).
This prompt is the final integration after every other part is pushed to `main`.

## Start only after
- ALL other prompts are pushed to `main`: analysis, dashboard API, mobile journey flow,
  mobile history/dashboard and the CN report base.
- You have pulled `main` and the full test suite is green.

## Context you must read first
- `ARCHITECTURE.md` - sections 6.7 (alerts), 6.8 (config), 10 (networks) and 14 (phases).
- `EventProcessingWorker` (events are processed there).

## Rules
- Do not change the existing HTTP API contract.
- No new NuGet packages. No secrets in code. Short comments in simple English.
- Keep all existing tests passing.

## Your files
- `backend/src/SafeGo.Api/Hubs/AlertsHub.cs` (new)
- `backend/src/SafeGo.Api/Services/AlertService.cs`, `IAlertService.cs` (new)
- `backend/src/SafeGo.Api/Middleware/LatencyLoggingMiddleware.cs` (new)
- `backend/src/SafeGo.Api/Program.cs`
- `backend/src/SafeGo.Api/appsettings.json` (latency config only)
- `backend/tests/SafeGo.Tests/LatencyMiddlewareTests.cs`, `AlertServiceTests.cs` (new)
- `run_all.ps1`, `run_all.sh` (new, repo root)
- `README.md`, `ARCHITECTURE.md` (final polish + section 14 status)
- `.gitignore` (only if a new generated file must be ignored)

## Task

### A) SignalR live alert
- `Hubs/AlertsHub.cs` mapped at `/hubs/alerts`.
- `AlertService` (behind `IAlertService`) broadcasts an `"SosAlert"` message
  `{ journeyId, userId, place, timestamp }` to all clients when an SOS is processed.
- Keep the existing log line. Keep tests passing with a fake hub context.
- In `Program.cs`: `AddSignalR()`, `MapHub<AlertsHub>("/hubs/alerts")`, register the service.

### B) Latency middleware
- Measures every request and appends a line to `backend/logs/latency.csv`:
  columns `timestampUtc,method,path,status,durationMs` (create the folder and header if missing,
  thread-safe, ignore `/swagger` and `/charts`).
- Config `"Latency:Enabled"` (default `true`; tests disable it).
- Register it early in the pipeline.

### C) Scripts in the repo root
- `run_all.ps1` (Windows) and `run_all.sh`: start the backend and `npx expo start` in separate
  windows/terminals, and print the laptop LAN IP so the team can set `EXPO_PUBLIC_API_URL`.
- Do not start Python automatically; print the command for it instead.

### D) Final polish
- `README.md`: project description, screenshots placeholder, full setup from scratch, how to run
  each part, test commands, team/credits section.
- `ARCHITECTURE.md`: update section 14 (mark finished phases) and any contract changes.
- Remove dead code and unused usings; run `dotnet format` if available.
- Confirm `.gitignore` covers `backend/logs/`, chart PNGs, `insights.json`, `analysis/data/*.csv`,
  `mobile/.env`, `node_modules`, `bin`, `obj`, `__pycache__`, `.venv`.

### E) Tests
- Latency middleware: a line is written; the header is created only once; `/swagger` and `/charts`
  are skipped.
- AlertService: an SOS broadcasts once with the right payload (fake hub context).
- Run the full suite.

## Definition of done
Run and paste the results:
```
cd backend && dotnet test
cd analysis && pytest
cd mobile && npx expo start
```
Then run the full demo flow on a phone: start journey, SOS, timeline, history, dashboard.
Print the final folder tree and a short summary of what changed.

## After Cursor finishes (run in terminal)
```
git pull --rebase origin main
git add .
git commit -m "feat: phase 7 real-time alerts, latency log and polish"
git push origin main
```
Tell Aimen that `backend/logs/latency.csv` is ready so she can finish the CN report.
