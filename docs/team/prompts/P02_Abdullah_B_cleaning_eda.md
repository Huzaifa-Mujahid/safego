# P02 - Abdullah - Analysis Phase B: cleaning + EDA

You are working on ONE part of **SafeGo**, a 4-person university project.
This prompt continues the Python analysis after Phase A is pushed to `main`.

## Context you must read first
- `ARCHITECTURE.md` - sections 8.2 and 8.3 (pipeline, cleaning, feature engineering).
- `analysis/cleaning.py` and `analysis/eda.py` are still one-line stubs.
- Phase A is already on `main`: `config.py`, `routes.py`, `generate_data.py`, `db.py` work
  and the CSV files exist in `analysis/data/`.

## Rules
- Work ONLY inside `analysis/`. If another file must change, STOP and tell me.
- Python 3.10+, type hints, small functions, short comments, docstrings.
- Do not edit `ARCHITECTURE.md` or `README.md`. No new libraries.

## Your files
- `analysis/cleaning.py`
- `analysis/eda.py`
- `analysis/tests/test_cleaning.py`
- `analysis/tests/test_eda.py`

## Task

### A) cleaning.py
- `clean_journeys(df)`:
  - parse `created_at` to datetime (UTC),
  - drop exact duplicates,
  - drop duplicates on `(user_id, start_place, destination, created_at)` keeping the first,
  - fill/standardize `status` values,
  - remove ETA outliers with the IQR rule (keep a report of how many rows were removed and why),
  - convert `route` from JSON text/list safely.
- `clean_events(df)`:
  - parse timestamps,
  - drop duplicates,
  - fill missing `place` with `"Unknown"`,
  - keep only events whose journey exists,
  - validate `event_type` values.
- `add_features(journeys, events)`:
  - on journeys: `hour`, `weekday` (name), `date`, `is_night` (22:00-04:59),
    `events_per_journey`, `had_sos`, `route_key` (e.g. `"Home>B>D>Uni"`).
  - on events: `hour`, `weekday`, `is_night`.
  - Return the cleaned journeys frame with features and the events frame with the extra columns.
- `cleaning_report(...) -> dict`: rows before/after, duplicates removed, outliers removed,
  nulls filled.

### B) eda.py (pure functions that return values, no plotting)
- `summary(journeys, events) -> dict`: total journeys, total events, SOS count and rate,
  average and median ETA, busiest hour, peak SOS hour, most common route.
- `sos_by_hour(events) -> Series` (all 24 hours, zero filled).
- `risky_places(events) -> Series` of SOS counts per place, sorted descending.
- `journeys_per_day(journeys) -> Series` indexed by date.
- `correlation_frame(journeys) -> DataFrame` with numeric columns:
  `eta_minutes`, `hour`, `events_per_journey`, `had_sos` (0/1), `is_night` (0/1).

### C) Tests with small hand-made DataFrames
- Duplicates and outliers are removed; report counts are right.
- Missing place becomes `"Unknown"`.
- Features are correct for a known timestamp (e.g. 23:30 -> `is_night` True, weekday name correct).
- `sos_by_hour` always has 24 rows; `risky_places` order is descending.
- Cleaning is idempotent (cleaning twice gives the same result).

## Definition of done
Run on the CSV data and print `cleaning_report()` and `summary()`:
```
python -c "from db import load_journeys, load_events; from cleaning import clean_journeys, clean_events, add_features, cleaning_report; from eda import summary; j=clean_journeys(load_journeys()); e=clean_events(load_events()); j,e=add_features(j,e); print(cleaning_report(j)); print(summary(j,e))"
pytest
```
Summarize the files changed.

## After Cursor finishes (run in terminal)
```
git pull --rebase origin main
git add .
git commit -m "feat(analysis): phase B cleaning and eda"
git push origin main
```
Do not commit `data/*.csv`, `.env` or `__pycache__`.
