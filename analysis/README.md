# Analysis

Python pipeline for SafeGo (pandas, matplotlib, seaborn). It reads journey data, cleans it, runs
EDA and writes the dashboard charts plus `insights.json` into
`backend/src/SafeGo.Api/wwwroot/charts/`.

This folder is owned by Abdullah. Do not edit files outside `analysis/` from here.

## Status (Phase 0 skeleton)

Empty modules with one-line docstrings:

| File | Phase | Purpose |
|---|---|---|
| `config.py` | A | places, roads, paths, chart colours |
| `db.py` | A | load CSV / Supabase tables into pandas |
| `generate_data.py` | A | synthetic journeys and events |
| `cleaning.py` | B | cleaning + feature engineering |
| `eda.py` | B | summary statistics |
| `charts.py` | C | the 8 PNG charts |
| `run_analysis.py` | C | one command that runs the pipeline |

## Setup

```bash
python -m venv .venv
.venv\Scripts\activate          # Windows
pip install -r requirements.txt
copy .env.example .env          # set DATABASE_URL and DATA_SOURCE
```

Data files (`data/*.csv`) and `.env` are git-ignored.
