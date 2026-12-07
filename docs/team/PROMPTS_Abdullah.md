# Abdullah: Data Science (Python) + Dashboard Endpoint (Phase A, B, C, D)

**Branch:** `feature/analysis`
**Subjects:** Introduction to Data Science, Python (pandas, matplotlib, seaborn), a little C#.
**Start after:** Huzaifa finishes Phase 0 and tells you to `git pull`.
**Order:** A -> B -> C -> D. Give Cursor **one prompt at a time**, check, commit, then the next.

**Your files only:** everything inside `analysis/`, plus (Phase D) `backend/.../Controllers/DashboardController.cs`,
`Dtos/DashboardResponse.cs`, `Services/ChartCatalogService.cs` and their tests.
You can work **without Supabase** at first (CSV mode). Do not edit ARCHITECTURE.md, README.md or Program.cs
(only add the one DI line in Phase D and tell Huzaifa).

---

## Common header (paste at the top of EVERY prompt below)

````text
You are working on ONE part of the SafeGo project inside a 4-person team: the Python data analysis.
1. Read ARCHITECTURE.md fully (sections 7 and 8 matter most). It is the single source of truth.
2. Backend Phases 1 and 2 and the repo skeleton (Phase 0) are already on main. Do not change them.
3. Work ONLY inside /analysis (Phases A to C). If you think another file must change, STOP and tell me.
4. Never edit ARCHITECTURE.md or README.md. No secrets in code (use .env). No new folders outside /analysis.
5. Python 3.10+, type hints, small functions, short comments in simple English, docstrings.
6. When done: run `pytest`, fix every failure, then summarize files changed and the commands I used to verify.
````

---

## PHASE A: Data layer and synthetic data

````text
[paste Common header here]

TASK: PHASE A = config, database/CSV loading and synthetic data generation.

A) config.py
   - PLACES = ["Home","A","B","C","D","Uni"]
   - ROADS = [("Home","A",4),("Home","B",2),("B","D",3),("B","C",8),("A","C",5),("D","Uni",6),("C","Uni",3)]
   - CHARTS_DIR: <repo root>/backend/src/SafeGo.Api/wwwroot/charts, resolved from the file location
     (works from any working directory), created if missing
   - DATA_DIR: analysis/data (created if missing), SEED = 42
   - chart colors taken from docs/DESIGN_NOTES.md (fall back to a clean palette if missing)

B) routes.py: a small Dijkstra (heapq) over ROADS returning (path, minutes) for any two places.
   Used only to compute realistic ETAs for synthetic data.

C) generate_data.py (argparse CLI)
   Options: --journeys 2000, --days 60, --to csv|db (default csv), --reset
   Generate with numpy random (seeded):
   - journeys: id "S-00001"... (never "J-"), user_id from "U-001".."U-040", start/destination random and different,
     route + eta_minutes from routes.py (add small random delay of 0-4 minutes), created_at spread over the last
     --days days with two daily peaks (08:00-09:30 and 17:00-19:00) plus a smaller night share (22:00-03:00),
     status, is_synthetic = true
   - events per journey: STARTED at created_at, LOCATION_UPDATE for each place on the route (place filled),
     IM_SAFE randomly, SAFETY_CHECK more often at night, DEVIATION rare, ARRIVED at the end if no SOS.
     SOS probability: low in the day, 5x higher between 22:00 and 04:00, and higher when the route contains place "C".
     A journey with SOS gets status "SOS", else "COMPLETED".
     Priority: SOS=1, SAFETY_CHECK and DEVIATION=2, others=3. Event timestamps are spread inside the ETA.
   - Make the data slightly DIRTY on purpose so cleaning is meaningful (only things the DB allows):
     about 2% duplicate journeys (same user, route, created_at but a new id), about 1% extreme ETA outliers
     (300-600 minutes), about 3% LOCATION_UPDATE events with a missing place.
   - csv mode: write analysis/data/journeys.csv and analysis/data/events.csv (column names = database columns).
   - db mode: connect with DATABASE_URL (psycopg2), insert in batches with execute_values (parameterized),
     events reference journey ids. --reset first deletes ONLY rows with is_synthetic = true (events first, then journeys).
     Never touch real rows.
   - Print a summary (counts per table, SOS count, date range).

D) db.py
   - load_journeys() and load_events() -> pandas DataFrames
   - DATA_SOURCE env var: "csv" (default, reads analysis/data/*.csv) or "db" (DATABASE_URL, read with psycopg2
     cursor into a DataFrame, no SQLAlchemy). Clear error message if the file or variable is missing.

E) pytest tests (tests/test_generate_data.py, tests/test_db.py)
   - same SEED gives identical output; ids start with "S-"; start != destination; SOS journeys have an SOS event
   - night SOS rate is higher than day SOS rate (use a big sample)
   - events belong to existing journeys; csv loaders return the expected columns

Run: python generate_data.py --to csv --journeys 2000, then show head() of both files.
````

---

## PHASE B: Cleaning and EDA

````text
[paste Common header here]

TASK: PHASE B = data cleaning, feature engineering and exploratory analysis (Introduction to Data Science).

A) cleaning.py
   - clean_journeys(df): parse created_at to datetime (UTC), drop exact duplicates, drop duplicates on
     (user_id, start_place, destination, created_at) keeping the first, fill/standardize status values,
     remove ETA outliers with the IQR rule (keep a report of how many rows were removed and why),
     convert route from JSON text/list safely.
   - clean_events(df): parse timestamps, drop duplicates, fill missing place with "Unknown",
     keep only events whose journey exists, validate event_type values.
   - add_features(journeys, events): hour, weekday (name), date, is_night (22:00-04:59), events_per_journey,
     had_sos, route_key (e.g. "Home>B>D>Uni"). Return the cleaned journeys frame with features and the events
     frame with hour/weekday/is_night.
   - cleaning_report(...) -> dict: rows before/after, duplicates removed, outliers removed, nulls filled.

B) eda.py (pure functions that return values, no plotting)
   - summary(journeys, events) -> dict: total journeys, total events, SOS count and rate, average and median ETA,
     busiest hour, peak SOS hour, most common route
   - sos_by_hour(events) -> Series (all 24 hours, zero filled)
   - risky_places(events) -> Series of SOS counts per place, sorted descending
   - journeys_per_day(journeys) -> Series indexed by date
   - correlation_frame(journeys) -> numeric DataFrame (eta_minutes, hour, events_per_journey, had_sos as 0/1, is_night as 0/1)

C) pytest tests with small hand-made DataFrames
   - duplicates and outliers are removed, report counts are right, missing place becomes "Unknown"
   - features are correct for a known timestamp (e.g. 23:30 is_night True, weekday name correct)
   - sos_by_hour always has 24 rows, risky_places order is descending
   - cleaning is idempotent (cleaning twice gives the same result)

Then run on the CSV data and print cleaning_report() and summary().
````

---

## PHASE C: Charts and run_analysis

````text
[paste Common header here]

TASK: PHASE C = the 8 charts, the insights and the one-command runner.

A) charts.py: one function per chart, each takes data + an output directory and returns the saved file path.
   Use figsize=(8, 6), dpi=100 (800x600 px, readable on a phone), clear title, axis labels with units,
   colors from config, tight_layout, plt.close() after saving. Use the Agg backend (no window).
   File names (exactly):
   1. sos_per_hour.png          matplotlib bar: SOS count per hour (0-23)
   2. journeys_per_day.png      matplotlib line: daily journey count
   3. eta_distribution.png      seaborn histplot with KDE: ETA minutes
   4. event_types.png           seaborn countplot: count per event type
   5. hour_weekday_heatmap.png  seaborn heatmap: events by weekday (rows, Mon-Sun order) x hour (columns)
   6. eta_by_route.png          seaborn boxplot: ETA per route_key (top 6 most common routes, rotate labels)
   7. risky_places.png          matplotlib barh: SOS count per place, highest at the top
   8. correlation.png           seaborn heatmap: correlation matrix with annotations

B) insights.py: make_insights(summary, sos_by_hour, risky_places) -> list of 3-5 plain-English sentences built
   from the numbers (peak SOS hour, night vs day SOS rate, riskiest place, average ETA, busiest hour).
   No hard-coded numbers in the text.

C) run_analysis.py (argparse: --source csv|db, default from DATA_SOURCE)
   load -> clean -> features -> eda -> all 8 charts into CHARTS_DIR -> write CHARTS_DIR/insights.json:
   { "generatedAt": "<UTC ISO time>", "insights": ["...", "..."] }
   Print the cleaning report, the summary and the list of created files. Exit code 1 with a clear message on failure.

D) tests
   - every chart function creates a non-empty PNG in a temporary directory (use tmp_path)
   - insights.json has the keys generatedAt and insights with 3-5 strings
   - make_insights works with an all-zero SOS dataset (no crash)

E) OPTIONAL: notebooks/safego_analysis.ipynb that follows the same pipeline with markdown explanations of each step
   (collect, clean, EDA, visualize, insights). Keep it runnable top to bottom.

Run `python run_analysis.py --source csv` and show the created file list.
````

---

## PHASE D: Dashboard endpoint (C#)

````text
[paste Common header here, but you may now ALSO edit these C# files: backend/src/SafeGo.Api/Controllers/DashboardController.cs,
Dtos/DashboardResponse.cs, Services/ChartCatalogService.cs and tests in backend/tests/SafeGo.Tests/Dashboard*]

TASK: PHASE D = serve the charts to the mobile app (small C# task).

A) Services/ChartCatalogService.cs (registered as singleton, behind IChartCatalogService)
   - reads config "Charts:Folder" (default: wwwroot/charts under the content root)
   - GetCatalog() -> DashboardResponse:
       * charts: every *.png file in the folder, sorted by file name, each
         { name (file name without extension), title, url = "/charts/<file>" (RELATIVE path) }
       * title from this dictionary, otherwise the name with underscores replaced by spaces and capitalized:
         sos_per_hour -> "SOS events per hour", journeys_per_day -> "Journeys per day",
         eta_distribution -> "ETA distribution", event_types -> "Event types",
         hour_weekday_heatmap -> "Events by weekday and hour", eta_by_route -> "ETA by route",
         risky_places -> "Riskiest places", correlation -> "Correlation"
       * insights and generatedAt read from insights.json in the same folder
         (if the file is missing or broken: insights = [], generatedAt = null; never throw)
B) Dtos/DashboardResponse.cs: { generatedAt (string?), insights (string[]), charts ([{name,title,url}]) }
C) Controllers/DashboardController.cs: GET /api/dashboard/charts -> 200 DashboardResponse (controller only calls the service).
D) Tell me the ONE line to add in Program.cs (DI registration). Do not edit Program.cs yourself unless I ask.
E) xUnit tests with a temporary folder (never the real wwwroot):
   - 2 fake png files + insights.json -> correct names, titles, urls, insights, generatedAt
   - empty folder -> charts [] and insights [] and generatedAt null
   - broken insights.json -> insights [] (no crash)
   - API test: GET /api/dashboard/charts returns 200 (override Charts:Folder to the temp folder)

Run `dotnet test`, then `python run_analysis.py` and open /api/dashboard/charts and one /charts/*.png in the browser.
````

---

## Setup for the DB mode (when Huzaifa gives you the Supabase string)
```
cd analysis
python -m venv .venv && .venv\Scripts\activate      # Windows
pip install -r requirements.txt
copy .env.example .env      # set DATABASE_URL and DATA_SOURCE=db
python generate_data.py --to db --reset --journeys 2000
python run_analysis.py --source db
```
Never commit `.env` or the connection string.

## Git steps (short)
```bash
git checkout main && git pull origin main
git checkout -b feature/analysis
# ... work, pytest ...
git add . && git commit -m "feat(analysis): cleaning and eda"
git push origin feature/analysis     # then open a PR to main
```
Pull `main` into your branch every day before you start.

## Viva notes (you must be able to explain)
- Why the data is synthetic and how it was generated (night SOS higher, route C riskier).
- Each cleaning step and why: duplicates, outliers (IQR rule), missing values.
- What each of the 8 charts shows and which insight comes from it.
- Why Python writes PNG files and C# only serves them (no direct app-to-Python call).
