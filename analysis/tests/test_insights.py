"""Tests for the insights text and the one-command pipeline (Phase C)."""

from __future__ import annotations

import json

import pandas as pd
import pytest

import cleaning
import generate_data
import insights
import run_analysis


def sample_summary() -> dict:
    return {
        "total_journeys": 1969,
        "total_events": 10759,
        "sos_count": 206,
        "sos_rate": 0.1046,
        "sos_rate_day": 0.0559,
        "sos_rate_night": 0.2392,
        "avg_eta": 8.4,
        "median_eta": 9.0,
        "busiest_hour": 8,
        "peak_sos_hour": 22,
        "most_common_route": "C>Uni",
    }


def sos_series() -> pd.Series:
    counts = pd.Series(0, index=range(24), dtype=int, name="sos")
    counts.loc[22] = 30
    counts.loc[23] = 12
    return counts


@pytest.fixture()
def csv_folder(tmp_path, monkeypatch):
    """Generate a small dataset into a temporary folder for the pipeline test."""
    monkeypatch.setenv("SAFEGO_DATA_DIR", str(tmp_path))
    monkeypatch.setenv("DATA_SOURCE", "csv")
    journeys, events = generate_data.generate_dataset(count=120, days=10, seed=9)
    generate_data.write_csv(journeys, events)
    return tmp_path


def test_make_insights_returns_three_to_five_sentences():
    places = pd.Series({"C": 60, "B": 25})

    lines = insights.make_insights(sample_summary(), sos_series(), places)

    assert 3 <= len(lines) <= 5
    assert all(isinstance(line, str) and line.endswith(".") for line in lines)
    joined = " ".join(lines)
    assert "22:00" in joined
    assert "C" in joined


def test_make_insights_handles_zero_sos():
    zeros = pd.Series(0, index=range(24), dtype=int, name="sos")
    summary = {
        "total_journeys": 10,
        "total_events": 30,
        "sos_count": 0,
        "sos_rate": 0.0,
        "sos_rate_day": 0.0,
        "sos_rate_night": 0.0,
        "avg_eta": 12.0,
        "median_eta": 11.0,
        "busiest_hour": 8,
        "peak_sos_hour": None,
        "most_common_route": "Home>B",
    }

    lines = insights.make_insights(summary, zeros, pd.Series(dtype=int))

    assert 3 <= len(lines) <= 5
    assert any("No SOS" in line for line in lines)


def test_make_insights_handles_empty_dataset():
    empty = pd.Series(dtype=int)

    lines = insights.make_insights({}, empty, empty)

    assert len(lines) == 3


def test_run_analysis_writes_charts_and_insights_json(csv_folder, tmp_path):
    out_dir = tmp_path / "charts"

    created = run_analysis.run(source="csv", out_dir=out_dir)

    png_files = sorted(path.name for path in created if path.suffix == ".png")
    assert len(png_files) == 8
    assert all((out_dir / name).exists() for name in png_files)

    payload = json.loads((out_dir / "insights.json").read_text(encoding="utf-8"))
    assert set(payload) == {"generatedAt", "insights"}
    assert 3 <= len(payload["insights"]) <= 5


def test_run_analysis_fails_clearly_for_missing_data(tmp_path, monkeypatch, capsys):
    monkeypatch.setenv("SAFEGO_DATA_DIR", str(tmp_path))
    monkeypatch.setenv("DATA_SOURCE", "csv")

    code = run_analysis.main(["--source", "csv", "--out", str(tmp_path / "charts")])
    captured = capsys.readouterr()

    assert code == 1
    assert "Analysis failed" in captured.err
    assert "generate_data.py" in captured.err


def test_pipeline_summary_matches_cleaned_data(csv_folder):
    from db import load_events, load_journeys
    from eda import summary

    journeys = cleaning.clean_journeys(load_journeys())
    events = cleaning.clean_events(load_events(), journeys)
    journeys, events = cleaning.add_features(journeys, events)

    numbers = summary(journeys, events)

    assert numbers["total_journeys"] == len(journeys)
    assert numbers["total_events"] == len(events)
    assert numbers["sos_rate"] == pytest.approx(numbers["sos_count"] / len(journeys))
    assert numbers["avg_eta"] == pytest.approx(journeys["eta_minutes"].mean())
