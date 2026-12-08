"""Tests for the eight dashboard charts (Phase C)."""

from __future__ import annotations

from pathlib import Path

import pandas as pd
import pytest

import charts
import cleaning
import eda
import generate_data

CHART_CASES = [
    (
        "sos_per_hour",
        lambda j, e, d: charts.sos_per_hour(eda.sos_by_hour(e), d),
        "sos_per_hour.png",
    ),
    (
        "journeys_per_day",
        lambda j, e, d: charts.journeys_per_day(eda.journeys_per_day(j), d),
        "journeys_per_day.png",
    ),
    ("eta_distribution", lambda j, e, d: charts.eta_distribution(j, d), "eta_distribution.png"),
    ("event_types", lambda j, e, d: charts.event_types(e, d), "event_types.png"),
    (
        "hour_weekday_heatmap",
        lambda j, e, d: charts.hour_weekday_heatmap(e, d),
        "hour_weekday_heatmap.png",
    ),
    ("eta_by_route", lambda j, e, d: charts.eta_by_route(j, d), "eta_by_route.png"),
    (
        "risky_places",
        lambda j, e, d: charts.risky_places(eda.risky_places(e), d),
        "risky_places.png",
    ),
    ("correlation", lambda j, e, d: charts.correlation(j, d), "correlation.png"),
]


@pytest.fixture()
def frames():
    """A small realistic dataset with cleaning and features already applied."""
    journeys, events = generate_data.generate_dataset(count=200, days=14, seed=5)
    journeys = cleaning.clean_journeys(journeys)
    events = cleaning.clean_events(events, journeys)
    return cleaning.add_features(journeys, events)


@pytest.mark.parametrize("label,builder,file_name", CHART_CASES)
def test_each_chart_writes_a_png(frames, tmp_path, label, builder, file_name):
    journeys, events = frames

    path = builder(journeys, events, tmp_path)

    assert isinstance(path, Path)
    assert path == tmp_path / file_name
    assert path.exists()
    assert path.stat().st_size > 1000


def test_build_all_creates_eight_files(frames, tmp_path):
    journeys, events = frames

    paths = charts.build_all(journeys, events, tmp_path)

    names = sorted(path.name for path in paths)
    assert names == sorted(name for _, _, name in CHART_CASES)
    assert all(path.exists() and path.suffix == ".png" for path in paths)


def test_charts_survive_empty_data(tmp_path):
    empty_journeys = pd.DataFrame()
    empty_events = pd.DataFrame()

    paths = charts.build_all(empty_journeys, empty_events, tmp_path)

    assert len(paths) == 8
    assert all(path.exists() and path.stat().st_size > 0 for path in paths)


def test_charts_work_without_feature_columns(tmp_path):
    # A raw frame (no hour/weekday/route_key) still produces a file.
    journeys = pd.DataFrame(
        {"eta_minutes": [5, 6, 7], "created_at": ["2026-11-01 08:00:00+00:00"] * 3}
    )
    events = pd.DataFrame(
        {
            "event_type": ["SOS", "STARTED", "ARRIVED"],
            "place": ["C", "Home", "B"],
            "created_at": [
                "2026-11-01 23:00:00+00:00",
                "2026-11-01 23:10:00+00:00",
                "2026-11-01 23:20:00+00:00",
            ],
        }
    )

    heatmap = charts.hour_weekday_heatmap(events, tmp_path)
    dist = charts.eta_distribution(journeys, tmp_path)

    assert heatmap.exists() and dist.exists()
