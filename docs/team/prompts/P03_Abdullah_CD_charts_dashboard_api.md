# P03 - Abdullah - Analysis Phase C + D: charts, run_analysis, dashboard API

You are working on ONE part of **SafeGo**, a 4-person university project.
This prompt finishes the Python analysis and adds the C# endpoint that serves the charts.

> This prompt has **two parts**. Do Part 1 fully (test + commit), then Part 2 fully (test + commit).
> Do not paste both into Cursor at the same time.

## Context you must read first
- `ARCHITECTURE.md` - sections 6.6 (dashboard contract), 8.4 (chart list) and 8.5 (output folder).
- `docs/DESIGN_NOTES.md` - colors to use in charts.
- Phase B is already on `main`: `cleaning.py` and `eda.py` work and have tests.
- `backend/src/SafeGo.Api/Controllers/DashboardController.cs` is still a 501 stub.
- `appsettings.json` already has `"Charts": { "Folder": "wwwroot/charts" }`.

## Rules
- Part 1: work ONLY inside `analysis/`. Part 2: edit ONLY the C# files listed.
- If another file must change, STOP and tell me.
- Do not edit `Program.cs` yourself - give me the ONE DI line and I will add it.
- No new libraries. Short comments, docstrings, simple English.
- Use the `Agg` backend (no window). Always call `plt.close()` after saving.

## Part 1 files
- `analysis/charts.py`
- `analysis/insights.py` (new)
- `analysis/run_analysis.py`
- `analysis/tests/test_charts.py`
- `analysis/tests/test_insights.py`
- OPTIONAL: `analysis/notebooks/safego_analysis.ipynb`

---

# PART 1 - the 8 charts, insights and the one-command runner

## A) charts.py
One function per chart. Each takes the data + an output directory and returns the saved file path.
Use `figsize=(8, 6)`, `dpi=100` (800x600 px, readable on a phone), a clear title, axis labels with
units, colors from `config`, `tight_layout()`, `plt.close()` after saving.
File names **exactly**:
1. `sos_per_hour.png` - matplotlib bar: SOS count per hour (0-23)
2. `journeys_per_day.png` - matplotlib line: daily journey count
3. `eta_distribution.png` - seaborn histplot with KDE: ETA minutes
4. `event_types.png` - seaborn countplot: count per event type
5. `hour_weekday_heatmap.png` - seaborn heatmap: events by weekday (rows, Mon-Sun order) x hour
6. `eta_by_route.png` - seaborn boxplot: ETA per `route_key` (top 6 most common routes, rotate labels)
7. `risky_places.png` - matplotlib barh: SOS count per place, highest at the top
8. `correlation.png` - seaborn heatmap: correlation matrix with annotations

## B) insights.py
`make_insights(summary, sos_by_hour, risky_places) -> list[str]`
- 3-5 plain-English sentences built from the numbers (peak SOS hour, night vs day SOS rate,
  riskiest place, average ETA, busiest hour).
- No hard-coded numbers in the text.

## C) run_analysis.py (argparse: `--source csv|db`, default from `DATA_SOURCE`)
Pipeline: load -> clean -> features -> eda -> all 8 charts into `CHARTS_DIR` -> write
`CHARTS_DIR/insights.json`:
```json
{ "generatedAt": "<UTC ISO time>", "insights": ["...", "..."] }
```
Print the cleaning report, the summary and the list of created files. Exit code 1 with a clear
message on failure.

## D) Tests
- Every chart function creates a non-empty PNG in a temporary directory (use `tmp_path`).
- `insights.json` has the keys `generatedAt` and `insights` with 3-5 strings.
- `make_insights` works with an all-zero SOS dataset (no crash).

## E) Optional
`notebooks/safego_analysis.ipynb` following the same pipeline with markdown explanations of each
step (collect, clean, EDA, visualize, insights). Must run top to bottom.

## Part 1 done when
```
python run_analysis.py --source csv
pytest
```
Show the created file list (8 PNGs + insights.json). Then commit:
```
git pull --rebase origin main
git add .
git commit -m "feat(analysis): phase C charts and run_analysis"
git push origin main
```
Then tell the lead that `main` is updated (analysis A-C). Chart PNGs are git-ignored, do not commit
them. Do not commit `data/*.csv`, `.env` or `__pycache__`.

---

# PART 2 - dashboard API in C#

## Your files
- `backend/src/SafeGo.Api/Services/ChartCatalogService.cs` (new)
- `backend/src/SafeGo.Api/Services/IChartCatalogService.cs` (new)
- `backend/src/SafeGo.Api/Dtos/DashboardResponse.cs` (new)
- `backend/src/SafeGo.Api/Controllers/DashboardController.cs`
- `backend/tests/SafeGo.Tests/DashboardTests.cs` (new)

## A) ChartCatalogService (singleton, behind IChartCatalogService)
- Reads config `"Charts:Folder"` (default: `wwwroot/charts` under the content root).
- `GetCatalog()` returns a `DashboardResponse`:
  - `charts`: every `*.png` file in the folder, sorted by file name, each
    `{ name (file name without extension), title, url = "/charts/<file>" }` (RELATIVE url).
  - `title` from this dictionary, otherwise the name with underscores replaced by spaces and
    capitalized:
    `sos_per_hour` -> "SOS events per hour", `journeys_per_day` -> "Journeys per day",
    `eta_distribution` -> "ETA distribution", `event_types` -> "Event types",
    `hour_weekday_heatmap` -> "Events by weekday and hour", `eta_by_route` -> "ETA by route",
    `risky_places` -> "Riskiest places", `correlation` -> "Correlation".
  - `insights` and `generatedAt` read from `insights.json` in the same folder.
    If the file is missing or broken: `insights = []`, `generatedAt = null`; **never throw**.

## B) Dtos/DashboardResponse.cs
```csharp
public class DashboardResponse
{
    public string? GeneratedAt { get; set; }
    public string[] Insights { get; set; } = Array.Empty<string>();
    public ChartInfo[] Charts { get; set; } = Array.Empty<ChartInfo>();
}

public class ChartInfo
{
    public string Name { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
}
```

## C) DashboardController
- `GET /api/dashboard/charts` -> `200 DashboardResponse`.
- Controller only calls the service; no file logic in the controller.

## D) DI line
Tell me the ONE line to add in `Program.cs`:
`builder.Services.AddSingleton<IChartCatalogService, ChartCatalogService>();`

## E) xUnit tests with a temporary folder (never the real wwwroot)
- 2 fake png files + `insights.json` -> correct names, titles, urls, insights, generatedAt.
- Empty folder -> `charts []`, `insights []`, `generatedAt null`.
- Broken `insights.json` -> `insights []` (no crash).
- API test: `GET /api/dashboard/charts` returns 200 with `Charts:Folder` overridden to the temp
  folder (WebApplicationFactory + `UseSetting`).

## Part 2 done when
```
dotnet test
python run_analysis.py
```
Start the backend, open `/api/dashboard/charts` and one `/charts/*.png` in the browser.
Paste the JSON response. Then commit:
```
git pull --rebase origin main
git add .
git commit -m "feat(api): dashboard charts endpoint"
git push origin main
```
Then tell the lead that `main` is updated (dashboard API). Do not commit chart PNGs or
`insights.json` (git-ignored).
