# P01 - Abdullah - Analysis Phase A: data layer + synthetic data

You are working on ONE part of **SafeGo**, a 4-person university project (safe-travel app).
Stack: React Native (mobile), C# / ASP.NET Core (backend + DSA), Supabase (PostgreSQL),
Python (pandas, matplotlib, seaborn).

## Context you must read first
- `ARCHITECTURE.md` - sections 7 and 8 matter most. It is the single source of truth.
- `docs/DESIGN_NOTES.md` - colors to use in charts.
- Backend phases 1-2 and the repo skeleton (Phase 0) are already on `main`. Do not change them.

## Rules
- Work ONLY inside `analysis/`. If you think another file must change, STOP and tell me.
- Never edit `ARCHITECTURE.md` or `README.md`. No secrets in code (use `.env`).
- Python 3.10+, type hints, small functions, short comments in simple English, docstrings.
- Do not add libraries that are not in `requirements.txt`.

## Your files
- `analysis/config.py`
- `analysis/routes.py` (new file)
- `analysis/generate_data.py`
- `analysis/db.py`
- `analysis/tests/test_generate_data.py`
- `analysis/tests/test_db.py`
- `analysis/requirements.txt` (only if a package is missing)

## Task

### A) config.py
- `PLACES = ["Home", "A", "B", "C", "D", "Uni"]`
- `ROADS = [("Home","A",4), ("Home","B",2), ("B","D",3), ("B","C",8), ("A","C",5), ("D","Uni",6), ("C","Uni",3)]`
- `CHARTS_DIR`: `<repo root>/backend/src/SafeGo.Api/wwwroot/charts`, resolved from this file's
  location (must work from any working directory), created if missing.
- `DATA_DIR`: `analysis/data`, created if missing.
- `SEED = 42`.
- Chart colors taken from `docs/DESIGN_NOTES.md` (navy `#0B1F4B`, light blue `#E6F0FF`,
  mid blue `#B9D4FF`); fall back to a clean palette if the file is missing.

### B) routes.py
- A small Dijkstra (heapq) over `ROADS`.
- `shortest_route(start, destination) -> (path: list[str], minutes: int)` for any two places.
- Used only to compute realistic ETAs for synthetic data (never call the backend).

### C) generate_data.py (argparse CLI)
Options: `--journeys 2000`, `--days 60`, `--to csv|db` (default `csv`), `--reset`.
Generate with `numpy.random` seeded by `SEED`:
- **journeys**: id `"S-00001"`... (never `"J-"`), `user_id` from `"U-001"`..`"U-040"`,
  start/destination random and different, route + `eta_minutes` from `routes.py`
  (add a small random delay of 0-4 minutes), `created_at` spread over the last `--days` days
  with two daily peaks (08:00-09:30 and 17:00-19:00) plus a smaller night share (22:00-03:00),
  status, `is_synthetic = true`.
- **events per journey**: `STARTED` at `created_at`, `LOCATION_UPDATE` for each place on the route
  (place filled), `IM_SAFE` randomly, `SAFETY_CHECK` more often at night, `DEVIATION` rare,
  `ARRIVED` at the end if there was no SOS.
  SOS probability: low in the day, **5x higher between 22:00 and 04:00**, and higher when the
  route contains place `"C"`. A journey with SOS gets status `"SOS"`, otherwise `"COMPLETED"`.
  Priority: SOS=1, SAFETY_CHECK and DEVIATION=2, everything else=3.
  Event timestamps spread inside the ETA.
- Make the data slightly **dirty on purpose** (only things the DB allows):
  about 2% duplicate journeys (same user, route, created_at but a new id),
  about 1% extreme ETA outliers (300-600 minutes),
  about 3% `LOCATION_UPDATE` events with a missing place.
- **csv mode**: write `analysis/data/journeys.csv` and `analysis/data/events.csv`
  (column names = database columns).
- **db mode**: connect with `DATABASE_URL` (psycopg2), insert in batches with `execute_values`
  (parameterized). Events reference journey ids. `--reset` first deletes ONLY rows with
  `is_synthetic = true` (events first, then journeys). Never touch real rows.
- Print a summary: counts per table, SOS count, date range.

### D) db.py
- `load_journeys()` and `load_events()` -> pandas DataFrames.
- `DATA_SOURCE` env var: `"csv"` (default, reads `analysis/data/*.csv`) or `"db"`
  (`DATABASE_URL`, read with psycopg2 cursor into a DataFrame, no SQLAlchemy).
- Clear error message if the file or variable is missing.

### E) Tests (pytest)
- Same `SEED` gives identical output; ids start with `"S-"`; start != destination.
- SOS journeys have an SOS event.
- Night SOS rate is higher than day SOS rate (use a big sample).
- Events belong to existing journeys.
- CSV loaders return the expected columns.

## Definition of done
Run these and paste the output in the chat:
```
python generate_data.py --to csv --journeys 2000
pytest
```
Show `head()` of both CSV files, then summarize the files changed.

## After Cursor finishes (run in terminal)
```
git pull --rebase origin main
git add .
git commit -m "feat(analysis): phase A data layer and synthetic data"
git push origin main
```
Then tell the lead that `main` is updated. Do not commit `.env`, `data/*.csv` or `__pycache__`.
