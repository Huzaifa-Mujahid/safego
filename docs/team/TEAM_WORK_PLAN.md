# SafeGo — Team Work Plan

> Converted from `SafeGo_Team_Work_Plan.pdf` (original PDF kept in this folder).
> Who does what, in which order, and when everyone must run `git pull`.

SafeGo is a safe-travel app. A traveller starts a journey, the app finds the fastest route
(graph + Dijkstra), handles events (queue for normal events, priority queue for SOS), keeps a
timeline (linked list), and shows a sorted, searchable history (merge sort + binary search).
Data lives in Supabase. Python analyses the data and produces charts that the mobile Dashboard
shows.

**Stack:** React Native (mobile), C# / ASP.NET Core (backend + DSA), Supabase (PostgreSQL),
Python (pandas, matplotlib, seaborn).

---

## The team

| Member | Role | Branch | Phases | Prompt file |
|---|---|---|---|---|
| **Huzaifa** | Team lead, backend DSA, integration, final merge | `main` (Phase 0, 7), `feature/backend-history` (Phase 3, 4) | 0, 3, 4, 7 | `PROMPTS_Huzaifa.md` |
| **Abdullah** | Data science in Python + dashboard API in C# | `feature/analysis` | A, B, C, D | `PROMPTS_Abdullah.md` |
| **Aliyan** | Mobile app: journey flow (login to SOS) | `feature/mobile-journey` | A, B, C | `PROMPTS_Aliyan.md` |
| **Aimen** | Mobile app: history + dashboard, Computer Networks report | `feature/mobile-history-dashboard` | A, B, C, D | `PROMPTS_Aimen.md` |

### Five golden rules

1. Clone once. After that you only use `git pull`. Nothing on your laptop updates by itself.
2. Work only on your own branch and only in your own files (the lists are on each person's page).
   This avoids merge conflicts.
3. The author pushes to their own branch and opens a Pull Request. Only Huzaifa merges into `main`.
4. After every merge Huzaifa writes in the group: "main updated, everyone pull". Then every person
   runs the pull commands.
5. Never commit secrets (`.env`, the Supabase connection string). Everyone must be able to explain
   their own part in the viva.

---

## Master timeline: who works when

Read left to right. A new round starts only after the previous round's key pull requests are merged
into `main`. Dashed green lines are `git pull` checkpoints. Black and coloured arrows show the three
real dependencies.

### ROUND 0: Foundation

**Huzaifa** — Phase 0: Repo prep.
Design notes, mobile skeleton, theme, `http.js`, mock data, analysis skeleton, backend gaps.
Create Supabase tables. **PUSH to main.**

**Abdullah / Aliyan / Aimen** — Setup only.
`git clone`, set git name and email, read your prompt file. Wait for the group message.

### ROUND 1: Parallel build

**ALL:** `git pull origin main`, then create your own branch.

- **Huzaifa** — Phase 3: Linked List. `EventHistory` + timeline endpoint. Branch
  `feature/backend-history`. Open PR, merge to `main`.
- **Huzaifa** — Phase 4: Sort + Search. Merge Sort, Binary Search, history endpoint. PR + merge.
  Review teammates' PRs.
- **Abdullah** — Phases A, B, C. Synthetic data, cleaning, EDA, 8 charts, insights
  (CSV mode, no Supabase needed). Branch `feature/analysis`.
- **Abdullah** — Phase D: Dashboard API. C# endpoint `/api/dashboard/charts` + tests. Send the one
  DI line to Huzaifa. Open PR.
- **Aliyan** — Phases A, B (mock). Login, Home, Start Journey, Route Result, Active Journey
  (I'm Safe, SOS, timeline). `USE_MOCK = true`.
- **Aimen** — Phases A, B (mock). History, Journey Detail and Dashboard screens with mock data.
  `USE_MOCK = true`.
- **Aimen** — CN report (part 1). Phase D part 1: write the network report sections that need no
  backend data.

### ROUND 2: Connect

After merges: **ALL** `git pull origin main`, then merge `main`.

- **Huzaifa** — Integration. Merge PRs in order, fix conflicts, add Abdullah's DI line.
  Then announce: "main updated, everyone pull".
- **Abdullah** — DB mode. Get Supabase string privately. `generate_data --to db`, then
  `run_analysis --source db`.
- **Aliyan** — Phase C: Real API. Needs Huzaifa's Phase 3 merged. Set LAN IP, `USE_MOCK = false`,
  test on a real phone. PR.
- **Aimen** — Phase C: Real API. Needs Phase 4 AND Abdullah's Phase D merged. `USE_MOCK = false`,
  test on phone. PR.

### ROUND 3: Real API

After merges: **ALL** `git pull origin main`, then merge `main`.

- **Aliyan** — Test + fix. Run the full journey on a phone against the real backend. Fix bugs and
  polish.
- **Aimen** — CN report (finish). Latency table + Wireshark screenshots after Phase 7.

### ROUND 4: Finish

After ALL PRs are merged: **ALL** `git pull origin main`.

- **Huzaifa** — Phase 7: Final. SignalR alert, latency log, `run_all` script, README. Needs ALL
  other PRs merged.
- **Abdullah** — Final analysis run. Re-run on final data so charts are ready for the demo. Be ready
  to explain the pipeline.
- **Aliyan** — Demo prep. Final polish. Practise the demo flow and prepare viva notes.
- **Aimen** — Then the final demo.

---

## How one person's code reaches everyone (push, merge, pull)

**AUTHOR'S LAPTOP (e.g. Aimen) → GITHUB (online repository) → TEAMMATES' LAPTOPS (everyone else)**

1. **Cursor writes the code.** Files change only on this laptop. Nobody else can see them yet.
2. **`git add .` and `git commit`** — `git add .` then `git commit -m "feat: history screen"`.
   Saved on this laptop only.
3. **`git push origin <your-branch>`** — Uploads your branch to GitHub. It is still NOT in `main`.
4–5. **Pull Request, review, MERGE** — Author opens the PR. Huzaifa checks the files and tests, then
   clicks Merge.
6. **Huzaifa announces** — Message in the group chat: main is updated, everyone please pull.
7. **`git checkout main` then `git pull origin main`** — Downloads the new code from GitHub onto your
   laptop.
8. **`git checkout <your-branch>` then `git merge main`** — Brings the new code into your own branch.
   Then continue working.

> Nothing updates automatically. The author **PUSHES**. Everyone else **PULLS**.
> Push goes to YOUR OWN branch. Only Huzaifa merges into `main` (through a Pull Request).
> After every merge, Huzaifa tells the group, and each person runs `git pull` on their own laptop.

---

## Who waits for whom

| When THIS is merged into main | THEN this person can start | Why |
|---|---|---|
| Huzaifa: Phase 0 | Abdullah (A), Aliyan (A), Aimen (A), and Huzaifa's own Phase 3 | Skeleton, theme, `http.js`, mock data and the analysis folder come from Phase 0 |
| Abdullah: Phase C | Abdullah: Phase D | The charts must exist before the API can serve them |
| Huzaifa: Phase 3 (timeline) | Aliyan: Phase C (real API). Aimen: real timeline in Journey Detail | Needs the `GET /api/journeys/{id}/timeline` endpoint |
| Huzaifa: Phase 4 (history) | Aimen: Phase C (History screen on the real API) | Needs the `GET /api/journeys?userId=...` endpoint |
| Abdullah: Phase D + analysis run | Aimen: Phase C (Dashboard screen on the real API) | Needs `/api/dashboard/charts` and the PNG files |
| ALL other pull requests | Huzaifa: Phase 7 | Final integration: SignalR, latency log, `run_all`, README |
| Huzaifa: Phase 7 | Aimen: latency table, then the final demo | Needs `backend/logs/latency.csv` |
| Supabase string shared privately by Huzaifa | Abdullah: DB mode. Everyone: running the real backend | The backend and Python need the database connection |

### When must you run git pull?

| Moment | Who | What to run |
|---|---|---|
| Start of every work day | Everyone | `git checkout main` / `git pull origin main` / `git checkout <your-branch>` / `git merge main` |
| After Huzaifa says "main updated, everyone pull" | Everyone | Same four commands as above |
| Before you start a new phase | Everyone | Same four commands, then start the next prompt |
| Before you open a Pull Request | The author | `git merge main` into your branch, run your tests, then `git push origin <your-branch>` |
| Start of Round 1 (after Phase 0 is on main) | Abdullah, Aliyan, Aimen | `git pull origin main`, then create your branch: `git checkout -b <your-branch>` |

---

## Huzaifa — Team lead, backend DSA, integration

**Branch:** `main` (Phase 0, 7) and `feature/backend-history` (Phase 3, 4) · **Prompt file:** `PROMPTS_Huzaifa.md`
**Subjects:** Data Structures and Algorithms (C#), integration

| # | What you do | You start when | You are done when | Who is waiting for you |
|---|---|---|---|---|
| 1 | **Phase 0:** prepare the repo. Design notes from `/design`, mobile skeleton, theme, `http.js`, mock data, analysis skeleton, backend gap check, contract notes. Create the Supabase tables. | Right now, before anyone else. | `dotnet test` passes, `npx expo start` runs, everything is pushed to `main`, tables exist in Supabase, you wrote "Phase 0 pushed, everyone pull". | Everyone. Nobody can start Round 1 without it. |
| 2 | **Phase 3:** Linked List. `EventHistory`, `JourneyTimelines`, timeline endpoint, tests. | After Phase 0 is on `main`. Branch: `feature/backend-history`. | `dotnet test` is green, the Swagger timeline shows SOS before earlier normal events, PR merged. | Aliyan (Phase C), Aimen (timeline on the real API). |
| 3 | **Phase 4:** Merge Sort + Binary Search. `HistoryService`, history endpoint with sort, date and place filters, tests. | After Phase 3 is merged. | `dotnet test` is green, history works in Swagger, PR merged. | Aimen (Phase C, History screen). |
| 4 | Review and merge every PR in a sensible order. Check: only the author's own files changed, tests pass, no secrets. Add Abdullah's DI line to `Program.cs`. | Whenever a Pull Request arrives. | PR merged and you posted "main updated, everyone pull" in the group. | The PR author and everyone who needs that code. |
| 5 | **Phase 7:** final integration. SignalR live SOS alert, latency log, `run_all` scripts, README, `ARCHITECTURE.md` update. | After ALL other PRs are merged. | The full demo runs: start journey, SOS, timeline, history, dashboard. | Aimen (latency table) and the final demo. |

**Your files (only touch these)**
- `backend/.../SafeGo.Core/History/` and backend services for history and timeline
- `ARCHITECTURE.md`, `README.md`, `Program.cs` (final version)
- `mobile/src/theme/`, `navigation/`, `services/http.js`, `components/ui/`
- `run_all` scripts, `.gitignore`, `database/schema.sql`

**Your git moments**
- Phase 0 and Phase 7: work on `main` and push. Phase 3 and 4: work on `feature/backend-history`.
- Merge PRs on GitHub: open the PR, read Files changed, check there are no conflicts, click
  **Merge pull request**.
- After EVERY merge: write "main updated, everyone pull" in the group.
- Share the Supabase connection string privately, never in git.

**You depend on**
- Nobody for Phase 0.
- Abdullah's one DI line for the dashboard service (`Program.cs`).
- Everyone's PRs before Phase 7.

**These people depend on you**
- Aliyan, Abdullah and Aimen: all of them need Phase 0 first.
- Aliyan needs Phase 3.
- Aimen needs Phase 4 and Phase 7.

> **How to use your prompt file:** open it, copy the Common header, add the phase prompt under it,
> paste both into Cursor (Agent mode), and give Cursor one phase at a time. Run the checks, commit,
> push, then move to the next phase.

---

## Abdullah — Data science in Python and the dashboard API in C#

**Branch:** `feature/analysis` · **Prompt file:** `PROMPTS_Abdullah.md`
**Subjects:** Introduction to Data Science, Python (pandas, matplotlib, seaborn)

| # | What you do | You start when | You are done when | Who is waiting for you |
|---|---|---|---|---|
| 1 | **Phase A:** data layer and synthetic data. `config`, small Dijkstra, `generate_data.py` (CSV or DB), `db.py`, tests. | After you pull Phase 0 from `main` and create `feature/analysis`. | `python generate_data.py --to csv` creates `journeys.csv` and `events.csv`, `pytest` is green. | Your own Phase B. |
| 2 | **Phase B:** cleaning and EDA. Duplicates, outliers (IQR), missing values, features, summary functions, tests. | After Phase A. | `pytest` is green, `cleaning_report()` and `summary()` print sensible numbers. | Your own Phase C. |
| 3 | **Phase C:** charts and `run_analysis`. 8 charts (matplotlib + seaborn), `insights.json`, one-command runner. | After Phase B. | `python run_analysis.py` creates 8 PNG files and `insights.json`, tests green, PR opened. | Your own Phase D, then Aimen's dashboard. |
| 4 | **Phase D:** dashboard API (C#). `ChartCatalogService`, `DashboardController`, `DashboardResponse`, xUnit tests. Give Huzaifa the single DI line. | After Phase C. Needs Phase 0 on `main` (static files). | `dotnet test` is green, `/api/dashboard/charts` returns the charts, PR merged. | Aimen (Dashboard on the real API). |
| 5 | DB mode and final run. `generate_data --to db --reset`, then `run_analysis --source db`. Re-run before the demo. | When Huzaifa gives you the Supabase string privately. | Charts are built from the real database and are in `wwwroot/charts`. | The final demo. |

**Your files (only touch these)**
- Everything inside `analysis/`
- `backend/.../Controllers/DashboardController.cs`
- `backend/.../Dtos/DashboardResponse.cs` and `Services/ChartCatalogService.cs`
- Dashboard xUnit tests

**Your git moments**
- Pull Phase 0, then create your branch: `git checkout -b feature/analysis`.
- Commit small and often. Push with `git push -u origin feature/analysis`.
- Open one PR after Phase C (analysis) and one after Phase D (dashboard API).
- Pull `main` every morning. Never commit `.env`, data CSVs or chart PNGs.

**You depend on**
- Huzaifa's Phase 0 (skeleton, static files).
- Huzaifa's Supabase string, for DB mode only.

**These people depend on you**
- Aimen: needs your Phase D merged and `run_analysis.py` executed so the charts exist.
- Huzaifa: adds your DI line to `Program.cs`.

> **How to use your prompt file:** open it, copy the Common header, add the phase prompt under it,
> paste both into Cursor (Agent mode), and give Cursor one phase at a time. Run the checks, commit,
> push, then move to the next phase.

---

## Aliyan — Mobile app: the journey flow

**Branch:** `feature/mobile-journey` · **Prompt file:** `PROMPTS_Aliyan.md`
**Subjects:** React Native (JavaScript), REST/HTTP basics

| # | What you do | You start when | You are done when | Who is waiting for you |
|---|---|---|---|---|
| 1 | **Phase A:** start-journey flow (mock data). Login, Home, Start Journey, Route Result with the SVG route map, contexts, `journeyApi.js`. | After you pull Phase 0 and create `feature/mobile-journey`. | Normal route, same start and destination, and the "No route found" error all work with `USE_MOCK = true`. | Your own Phase B. |
| 2 | **Phase B:** active journey (mock data). I'm Safe, SOS with confirmation, Next place, safety-check popup, live timeline, polling every 5 seconds. | After Phase A. | All buttons, the SOS state and the safety-check yes/no/timeout work with mock data. PR opened. | Your own Phase C. |
| 3 | **Phase C:** real API on a real phone. `USE_MOCK = false`, set your laptop's LAN IP in `mobile/.env`, fix mismatches, polish. | After Huzaifa's Phase 3 (timeline) is merged and you pulled `main`. | Home to Uni gives Home, B, D, Uni and 11 min on a phone; SOS rows appear in Supabase `journey_events`. PR merged. | The final demo. |
| 4 | Test and demo prep. Full journey on the phone, bug fixes, practise the demo. | After Phase C, and after Phase 7 is merged. | You can run the demo without help and explain every screen. | The whole team. |

**Your files (only touch these)**
- `mobile/src/screens/`: Login, Home, StartJourney, RouteResult, ActiveJourney
- `mobile/src/components/journey/`
- `mobile/src/context/` (`UserContext`, `JourneyContext`)
- `mobile/src/services/journeyApi.js` and `mocks/journeyMocks.js`

**Your git moments**
- Pull Phase 0 before you start, then create `feature/mobile-journey`.
- Pull `main` again before Phase C (you need Phase 3).
- Phone and laptop must be on the same Wi-Fi; use the laptop's LAN IP, not `localhost`.
- Never commit `mobile/.env` or `node_modules`.

**You depend on**
- Huzaifa's Phase 0 (theme, `http.js`, mocks, navigation).
- Huzaifa's Phase 3 (timeline endpoint) for Phase C.
- A running backend and Supabase string.

**These people depend on you**
- The final demo: the journey flow is the heart of the app.
- Huzaifa: needs the PR merged before Phase 7.

> **How to use your prompt file:** open it, copy the Common header, add the phase prompt under it,
> paste both into Cursor (Agent mode), and give Cursor one phase at a time. Run the checks, commit,
> push, then move to the next phase.

---

## Aimen — Mobile app: history and dashboard, plus the Computer Networks report

**Branch:** `feature/mobile-history-dashboard` · **Prompt file:** `PROMPTS_Aimen.md`
**Subjects:** React Native (JavaScript), Computer Networks

| # | What you do | You start when | You are done when | Who is waiting for you |
|---|---|---|---|---|
| 1 | **Phase A:** History and Journey Detail (mock data). Sort toggle, date filter, place search, cards, timeline view. | After you pull Phase 0 and create `feature/mobile-history-dashboard`. | Sort, valid and invalid date, place search, empty result and the detail screen work with `USE_MOCK = true`. | Your own Phase B. |
| 2 | **Phase B:** Dashboard (mock data). Insights card, chart cards, full-screen chart, pull to refresh, empty and error states. | After Phase A. | Normal, empty and broken-image cases work with mock data. PR opened. | Your own Phase C. |
| 3 | **Phase D, part 1:** Computer Networks report. Write all sections that need no backend data (client-server, HTTP/REST, ports, LAN IP, DNS, TLS, CORS, polling vs WebSocket). | Any time you are waiting for the backend. | `docs/network_report.md` has real text; screenshot and result placeholders are clearly marked. | Nobody (but it is part of your marks). |
| 4 | **Phase C:** real API on a real phone. `USE_MOCK = false` in `historyApi.js` and `dashboardApi.js`, LAN IP in `mobile/.env`, polish. | After Huzaifa's Phase 4 AND Abdullah's Phase D are merged, and Abdullah has run `run_analysis.py`. | History shows journeys made in the app, filters work, the dashboard shows the charts on a phone. PR merged. | The final demo. |
| 5 | **Phase D, part 2:** finish the report. Latency table (`latency_summary.py`), Wireshark screenshots, nslookup result. | After Huzaifa's Phase 7 (latency log) is merged. | Every `[SCREENSHOT]` and `[RESULT]` placeholder is replaced with real material. | The final submission. |

**Your files (only touch these)**
- `mobile/src/screens/`: History, JourneyDetail, Dashboard
- `mobile/src/components/history/` and `components/dashboard/`
- `mobile/src/services/historyApi.js`, `dashboardApi.js` and their mocks
- `docs/network_report.md`, `docs/network_screenshots/`, `docs/tools/latency_summary.py`

**Your git moments**
- Pull Phase 0 before you start, then create `feature/mobile-history-dashboard`.
- Pull `main` again before Phase C (you need Phase 4 and Abdullah's Phase D).
- Pull once more after Phase 7 for the latency log.
- Never commit `mobile/.env` or `node_modules`.

**You depend on**
- Huzaifa's Phase 0, Phase 4 and Phase 7.
- Abdullah's Phase D and a completed `run_analysis.py`.

**These people depend on you**
- The final demo: the history and dashboard screens.
- Computer Networks submission: your report.

> **How to use your prompt file:** open it, copy the Common header, add the phase prompt under it,
> paste both into Cursor (Agent mode), and give Cursor one phase at a time. Run the checks, commit,
> push, then move to the next phase.

---

## Git cheat sheet

### One time only (per person)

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

# 2. after Cursor generated code and you tested it
git add .
git commit -m "feat: what you built"
git push origin feature/your-branch

# 3. open a Pull Request on GitHub (base: main)
```

> **Huzaifa merges a Pull Request:** GitHub, Pull requests tab, open the PR, read Files changed
> (only the author's own files? no `.env`? no `node_modules`, `bin` or `obj`?), check that tests
> passed and there are no conflicts, click **Merge pull request** and **Confirm merge**. Do not
> delete the branch. Then post in the group: "main updated, everyone pull".

### Troubleshooting

| Problem | Fix |
|---|---|
| Permission denied / 403 when pushing | Huzaifa has not added you as a collaborator, or you have not accepted the invitation email. |
| Updates were rejected | Run `git pull origin <your-branch>` first, then push again. |
| Merge conflict | Open the file in Cursor, keep the correct version, then `git add .` and `git commit`. Conflicts should be rare because everyone owns different files. |
| I worked on `main` by mistake | Run `git checkout -b feature/your-branch`. Your changes move to the new branch. |
| I committed `.env` or the connection string | Tell Huzaifa immediately. The Supabase password must be reset, because git history keeps it. |
| My teammate says it works but I do not see their code | You have not pulled yet. Merge must happen first, then you run `git pull origin main`. |
