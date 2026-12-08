"""Tests for the CSV / database loaders (Phase A)."""

from __future__ import annotations

from datetime import datetime, timezone

import pandas as pd
import pytest

import db
import generate_data

FIXED_NOW = datetime(2026, 12, 8, 12, 0, tzinfo=timezone.utc)


@pytest.fixture()
def csv_folder(tmp_path, monkeypatch):
    """Generate a small dataset into a temporary folder and point db.py at it."""
    monkeypatch.setenv("SAFEGO_DATA_DIR", str(tmp_path))
    monkeypatch.setenv("DATA_SOURCE", "csv")

    journeys, events = generate_data.generate_dataset(
        count=40, days=10, seed=11, now=FIXED_NOW
    )
    generate_data.write_csv(journeys, events)
    return tmp_path, journeys, events


def test_load_journeys_returns_expected_columns(csv_folder):
    _, journals, _ = csv_folder

    loaded = db.load_journeys()

    assert list(loaded.columns) == db.JOURNEY_COLUMNS
    assert len(loaded) == len(journals)
    assert loaded["id"].is_unique


def test_load_events_returns_expected_columns(csv_folder):
    _, _, events = csv_folder

    loaded = db.load_events()

    assert list(loaded.columns) == db.EVENT_COLUMNS
    assert len(loaded) == len(events)
    assert loaded["journey_id"].isin(db.load_journeys()["id"]).all()


def test_missing_csv_file_has_clear_error(tmp_path, monkeypatch):
    monkeypatch.setenv("SAFEGO_DATA_DIR", str(tmp_path))
    monkeypatch.setenv("DATA_SOURCE", "csv")

    with pytest.raises(FileNotFoundError) as error:
        db.load_journeys()

    assert "generate_data.py" in str(error.value)


def test_db_source_requires_database_url(monkeypatch):
    monkeypatch.setenv("DATA_SOURCE", "db")
    monkeypatch.delenv("DATABASE_URL", raising=False)

    with pytest.raises(RuntimeError) as error:
        db.load_events()

    assert "DATABASE_URL" in str(error.value)


def test_unknown_data_source_is_rejected(monkeypatch):
    monkeypatch.setenv("DATA_SOURCE", "excel")

    with pytest.raises(ValueError) as error:
        db.load_journeys()

    assert "csv" in str(error.value) and "db" in str(error.value)


def test_csv_route_is_stored_as_json_text(csv_folder):
    _, _, _ = csv_folder

    loaded = db.load_journeys()

    assert isinstance(loaded["route"].iloc[0], str)
    assert loaded["route"].iloc[0].startswith("[")


def test_csv_timestamps_can_be_parsed(csv_folder):
    _, _, _ = csv_folder

    loaded = db.load_events()
    parsed = pd.to_datetime(loaded["created_at"], utc=True)

    assert parsed.notna().all()
