"""Tests for the EDA functions (Phase B)."""

from __future__ import annotations

import pandas as pd
import pytest

import eda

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
    "hour",
    "weekday",
    "date",
    "is_night",
    "events_per_journey",
    "had_sos",
    "route_key",
]

EVENT_COLUMNS = ["journey_id", "event_type", "place", "created_at", "hour", "is_night"]


@pytest.fixture()
def journeys() -> pd.DataFrame:
    """Four journeys: two with SOS (one at night), two without."""
    rows = [
        {
            "id": "S-001",
            "user_id": "U-001",
            "start_place": "Home",
            "destination": "B",
            "route": ["Home", "B"],
            "eta_minutes": 10,
            "status": "SOS",
            "is_synthetic": True,
            "created_at": pd.Timestamp("2026-11-01 23:10", tz="UTC"),
            "hour": 23,
            "weekday": "Sunday",
            "date": pd.Timestamp("2026-11-01 00:00", tz="UTC"),
            "is_night": True,
            "events_per_journey": 3,
            "had_sos": True,
            "route_key": "Home>B",
        },
        {
            "id": "S-002",
            "user_id": "U-002",
            "start_place": "Home",
            "destination": "B",
            "route": ["Home", "B"],
            "eta_minutes": 20,
            "status": "COMPLETED",
            "is_synthetic": True,
            "created_at": pd.Timestamp("2026-11-01 08:10", tz="UTC"),
            "hour": 8,
            "weekday": "Sunday",
            "date": pd.Timestamp("2026-11-01 00:00", tz="UTC"),
            "is_night": False,
            "events_per_journey": 2,
            "had_sos": False,
            "route_key": "Home>B",
        },
        {
            "id": "S-003",
            "user_id": "U-003",
            "start_place": "Home",
            "destination": "C",
            "route": ["Home", "B", "C"],
            "eta_minutes": 30,
            "status": "SOS",
            "is_synthetic": True,
            "created_at": pd.Timestamp("2026-11-02 09:10", tz="UTC"),
            "hour": 9,
            "weekday": "Monday",
            "date": pd.Timestamp("2026-11-02 00:00", tz="UTC"),
            "is_night": False,
            "events_per_journey": 4,
            "had_sos": True,
            "route_key": "Home>B>C",
        },
        {
            "id": "S-004",
            "user_id": "U-004",
            "start_place": "B",
            "destination": "D",
            "route": ["B", "D"],
            "eta_minutes": 40,
            "status": "COMPLETED",
            "is_synthetic": True,
            "created_at": pd.Timestamp("2026-11-03 08:15", tz="UTC"),
            "hour": 8,
            "weekday": "Tuesday",
            "date": pd.Timestamp("2026-11-03 00:00", tz="UTC"),
            "is_night": False,
            "events_per_journey": 1,
            "had_sos": False,
            "route_key": "B>D",
        },
    ]
    return pd.DataFrame(rows, columns=JOURNEY_COLUMNS)


@pytest.fixture()
def events() -> pd.DataFrame:
    """SOS at 23:00 (two), 09:00 (one) and one SOS without a place."""
    rows = [
        ("S-001", "SOS", "C", "2026-11-01 23:10", 23, True),
        ("S-001", "STARTED", "Home", "2026-11-01 23:05", 23, True),
        ("S-001", "ARRIVED", "B", "2026-11-01 23:20", 23, True),
        ("S-001", "SOS", "C", "2026-11-01 23:15", 23, True),
        ("S-002", "STARTED", "Home", "2026-11-01 08:05", 8, False),
        ("S-002", "ARRIVED", "B", "2026-11-01 08:25", 8, False),
        ("S-003", "SOS", "Home", "2026-11-02 09:10", 9, False),
        ("S-003", "SOS", None, "2026-11-02 09:12", 9, False),
        ("S-004", "STARTED", "B", "2026-11-03 08:15", 8, False),
    ]
    frame = pd.DataFrame(
        rows,
        columns=["journey_id", "event_type", "place", "created_at", "hour", "is_night"],
    )
    frame["created_at"] = pd.to_datetime(frame["created_at"], utc=True)
    return frame


def test_sos_by_hour_has_24_rows_and_zero_filled(events):
    counts = eda.sos_by_hour(events)

    assert len(counts) == 24
    assert counts.index.tolist() == list(range(24))
    assert counts.sum() == 4
    assert counts.loc[23] == 2
    assert counts.loc[9] == 2
    assert counts.loc[0] == 0


def test_sos_by_hour_on_empty_events():
    counts = eda.sos_by_hour(pd.DataFrame(columns=EVENT_COLUMNS))

    assert len(counts) == 24
    assert counts.sum() == 0


def test_risky_places_is_descending_and_skips_unknown(events):
    places = eda.risky_places(events)

    assert places.index.tolist() == ["C", "Home"]
    assert places.tolist() == [2, 1]
    assert places.is_monotonic_decreasing


def test_journeys_per_day_is_sorted(journeys):
    per_day = eda.journeys_per_day(journeys)

    assert per_day.index.is_monotonic_increasing
    assert per_day.tolist() == [2, 1, 1]


def test_correlation_frame_has_numeric_flags(journeys):
    frame = eda.correlation_frame(journeys)

    assert list(frame.columns) == eda.NUMERIC_FEATURES
    assert frame["had_sos"].tolist() == [1, 0, 1, 0]
    assert frame["is_night"].tolist() == [1, 0, 0, 0]
    assert frame["eta_minutes"].mean() == 25
    assert frame.notna().all().all()


def test_summary_numbers(journeys, events):
    result = eda.summary(journeys, events)

    assert result["total_journeys"] == 4
    assert result["total_events"] == 9
    assert result["sos_count"] == 4
    assert result["sos_rate"] == pytest.approx(1.0)
    assert result["avg_eta"] == pytest.approx(25.0)
    assert result["median_eta"] == pytest.approx(25.0)
    assert result["busiest_hour"] == 23
    assert result["peak_sos_hour"] == 9
    assert result["most_common_route"] == "Home>B"
    assert result["sos_rate_night"] == pytest.approx(1.0)
    assert result["sos_rate_day"] == pytest.approx(1 / 3)


def test_summary_on_empty_frames():
    journeys = pd.DataFrame(columns=JOURNEY_COLUMNS)
    events = pd.DataFrame(columns=EVENT_COLUMNS)

    result = eda.summary(journeys, events)

    assert result["total_journeys"] == 0
    assert result["total_events"] == 0
    assert result["sos_count"] == 0
    assert result["sos_rate"] == 0.0
    assert result["avg_eta"] == 0.0
    assert result["median_eta"] == 0.0
    assert result["busiest_hour"] is None
    assert result["peak_sos_hour"] is None
    assert result["most_common_route"] is None


def test_journeys_per_day_on_empty_frame():
    per_day = eda.journeys_per_day(pd.DataFrame(columns=JOURNEY_COLUMNS))

    assert per_day.empty
