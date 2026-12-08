"""Load journeys and events from CSV files or Supabase into pandas DataFrames (Phase A)."""

from __future__ import annotations

import os
from pathlib import Path

import pandas as pd

import config

# Column names match the database schema in database/schema.sql.
JOURNEY_COLUMNS = [
    "id",
    "user_id",
    "start_place",
    "destination",
    "route",
    "eta_minutes",
    "status",
    "is_synthetic",
    "created_at",
]

EVENT_COLUMNS = [
    "id",
    "journey_id",
    "event_type",
    "priority",
    "place",
    "note",
    "is_synthetic",
    "created_at",
]


def data_dir() -> Path:
    """Folder with the CSV files. Tests override it with SAFEGO_DATA_DIR."""
    override = os.environ.get("SAFEGO_DATA_DIR")
    return Path(override) if override else config.DATA_DIR


def data_source() -> str:
    """Where to read data from: csv (default) or db."""
    source = os.environ.get("DATA_SOURCE", "csv").strip().lower()
    if source not in {"csv", "db"}:
        raise ValueError(f"DATA_SOURCE must be 'csv' or 'db', got: {source}")
    return source


def load_journeys() -> pd.DataFrame:
    """Return all journeys as a DataFrame using the configured data source."""
    if data_source() == "db":
        return _read_sql("select * from journeys order by created_at", JOURNEY_COLUMNS)
    return _read_csv("journeys.csv", JOURNEY_COLUMNS)


def load_events() -> pd.DataFrame:
    """Return all events as a DataFrame using the configured data source."""
    if data_source() == "db":
        return _read_sql(
            "select * from journey_events order by created_at", EVENT_COLUMNS
        )
    return _read_csv("events.csv", EVENT_COLUMNS)


def _read_csv(file_name: str, columns: list[str]) -> pd.DataFrame:
    path = data_dir() / file_name
    if not path.exists():
        raise FileNotFoundError(
            f"Missing {path}. Run 'python generate_data.py --to csv' first, "
            "or set SAFEGO_DATA_DIR to the folder that holds the CSV files."
        )

    frame = pd.read_csv(path)
    missing = [name for name in columns if name not in frame.columns]
    if missing:
        raise ValueError(f"{path} is missing columns: {', '.join(missing)}")

    return frame[columns]


def _connect():
    """Open a psycopg2 connection using DATABASE_URL."""
    url = os.environ.get("DATABASE_URL")
    if not url:
        raise RuntimeError(
            "DATABASE_URL is not set. Add it to analysis/.env "
            "(for example postgresql://user:pass@host:5432/postgres)."
        )

    try:
        import psycopg2
    except ImportError as exc:  # pragma: no cover - depends on the local machine
        raise RuntimeError(
            "psycopg2 is not installed. Run: pip install -r requirements.txt"
        ) from exc

    return psycopg2.connect(url)


def _read_sql(query: str, columns: list[str]) -> pd.DataFrame:
    connection = _connect()
    try:
        with connection.cursor() as cursor:
            cursor.execute(query)
            rows = cursor.fetchall()
            names = [item[0] for item in cursor.description]
    finally:
        connection.close()

    frame = pd.DataFrame(rows, columns=names)
    missing = [name for name in columns if name not in frame.columns]
    if missing:
        raise ValueError(f"Database result is missing columns: {', '.join(missing)}")

    return frame[columns]
