"""Tests for the synthetic data generator (Phase A)."""

from __future__ import annotations

from datetime import datetime, timezone

import pandas as pd
import pytest

import config
import generate_data

FIXED_NOW = datetime(2026, 12, 8, 12, 0, tzinfo=timezone.utc)


@pytest.fixture(scope="module")
def dataset() -> tuple[pd.DataFrame, pd.DataFrame]:
    return generate_data.generate_dataset(
        count=2000, days=60, seed=config.SEED, now=FIXED_NOW
    )


def test_same_seed_gives_identical_output(dataset):
    journeys, events = dataset
    again_journeys, again_events = generate_data.generate_dataset(
        count=2000, days=60, seed=config.SEED, now=FIXED_NOW
    )

    pd.testing.assert_frame_equal(journeys, again_journeys)
    pd.testing.assert_frame_equal(events, again_events)


def test_different_seed_gives_different_output(dataset):
    journeys, _ = dataset
    other_journeys, _ = generate_data.generate_dataset(
        count=100, days=60, seed=7, now=FIXED_NOW
    )

    assert len(journeys) > 0
    assert not journeys["id"].head(100).equals(other_journeys["id"])


def test_journey_ids_and_places(dataset):
    journeys, _ = dataset

    assert journeys["id"].is_unique
    assert journeys["id"].str.match(r"^S-\d{5}$").all()
    assert (journeys["start_place"] != journeys["destination"]).all()
    assert journeys["eta_minutes"].gt(0).all()
    assert set(journeys["start_place"]).issubset(set(config.PLACES))


def test_route_matches_start_and_destination(dataset):
    journeys, _ = dataset

    for start, destination, route in zip(
        journeys["start_place"], journeys["destination"], journeys["route"]
    ):
        assert route[0] == start
        assert route[-1] == destination
        assert len(route) >= 2


def test_sos_journeys_have_sos_event(dataset):
    journeys, events = dataset

    sos_ids = set(journeys.loc[journeys["status"] == "SOS", "id"])
    sos_event_ids = set(events.loc[events["event_type"] == "SOS", "journey_id"])

    assert sos_ids, "the sample should contain SOS journeys"
    assert sos_ids == sos_event_ids

    completed_ids = set(journeys.loc[journeys["status"] == "COMPLETED", "id"])
    assert not (completed_ids & sos_event_ids)


def test_night_sos_rate_is_higher(dataset):
    journeys, _ = dataset
    hours = pd.to_datetime(journeys["created_at"], utc=True).dt.hour
    is_night = (hours >= 22) | (hours < 4)
    is_sos = journeys["status"] == "SOS"

    night_rate = is_sos[is_night].mean()
    day_rate = is_sos[~is_night].mean()

    assert is_night.sum() > 100
    assert night_rate > day_rate * 2


def test_events_belong_to_existing_journeys(dataset):
    journeys, events = dataset

    journey_ids = set(journeys["id"])
    assert set(events["journey_id"]).issubset(journey_ids)


def test_every_journey_starts_and_ends(dataset):
    journeys, events = dataset

    grouped = events.groupby("journey_id")["event_type"].agg(set)
    assert grouped.map(lambda types: "STARTED" in types).all()

    for journey_id, status in zip(journeys["id"], journeys["status"]):
        types = grouped.loc[journey_id]
        if status == "SOS":
            assert "SOS" in types
        else:
            assert "ARRIVED" in types


def test_priorities_follow_the_rule(dataset):
    _, events = dataset

    for event_type, priority in zip(events["event_type"], events["priority"]):
        assert priority == generate_data.priority_for(event_type)

    sos = events.loc[events["event_type"] == "SOS", "priority"]
    safety = events.loc[events["event_type"] == "SAFETY_CHECK", "priority"]
    normal = events.loc[events["event_type"] == "STARTED", "priority"]

    assert (sos == 1).all()
    assert (safety == 2).all()
    assert (normal == 3).all()


def test_dirty_rows_are_present(dataset):
    journeys, _ = dataset

    duplicate_key = ["user_id", "start_place", "destination", "created_at"]
    duplicates = journeys.duplicated(subset=duplicate_key).sum()
    assert duplicates > 0

    assert (journeys["eta_minutes"] > 250).any()


def test_event_ids_are_unique(dataset):
    _, events = dataset

    assert events["id"].is_unique
    assert events["id"].is_monotonic_increasing


def test_rejects_invalid_sizes():
    with pytest.raises(ValueError):
        generate_data.generate_dataset(count=0)
    with pytest.raises(ValueError):
        generate_data.generate_dataset(days=0)
