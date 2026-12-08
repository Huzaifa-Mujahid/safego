"""Tests for the cleaning and feature engineering step (Phase B)."""

from __future__ import annotations

import pandas as pd
import pytest

import cleaning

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


def make_journey(journey_id: str, eta: int, created_at: str, **overrides):
    """One journey row with sensible defaults."""
    row = {
        "id": journey_id,
        "user_id": "U-001",
        "start_place": "Home",
        "destination": "B",
        "route": '["Home", "B"]',
        "eta_minutes": eta,
        "status": "COMPLETED",
        "is_synthetic": True,
        "created_at": created_at,
    }
    row.update(overrides)
    return row


def make_event(event_id: int, journey_id: str, event_type: str, created_at: str, place=None):
    """One event row with sensible defaults."""
    return {
        "id": event_id,
        "journey_id": journey_id,
        "event_type": event_type,
        "priority": 3,
        "place": place,
        "note": None,
        "is_synthetic": True,
        "created_at": created_at,
    }


@pytest.fixture()
def journeys_with_problems() -> pd.DataFrame:
    """Eight normal-ish journeys plus a duplicate row, a duplicate trip and an outlier."""
    rows = [
        make_journey("S-001", 4, "2026-11-01 08:00:00+00:00"),
        make_journey("S-002", 6, "2026-11-01 09:00:00+00:00"),
        make_journey("S-003", 8, "2026-11-01 10:00:00+00:00"),
        make_journey("S-004", 10, "2026-11-01 11:00:00+00:00"),
        make_journey("S-005", 12, "2026-11-01 12:00:00+00:00"),
        make_journey("S-006", 14, "2026-11-01 13:00:00+00:00"),
        make_journey("S-007", 16, "2026-11-01 14:00:00+00:00"),
        make_journey("S-008", 500, "2026-11-01 15:00:00+00:00"),
        # Exact duplicate of S-001.
        make_journey("S-001", 4, "2026-11-01 08:00:00+00:00"),
        # Same trip as S-002 but a new id.
        make_journey("S-009", 6, "2026-11-01 09:00:00+00:00"),
    ]
    return pd.DataFrame(rows, columns=JOURNEY_COLUMNS)


def test_clean_journeys_removes_duplicates_and_outliers(journeys_with_problems):
    clean = cleaning.clean_journeys(journeys_with_problems)
    report = cleaning.cleaning_report(clean)

    assert report["rows_before"] == 10
    assert report["duplicates_removed"] == 2
    assert report["outliers_removed"] == 1
    assert report["rows_after"] == 7
    assert "S-008" not in set(clean["id"])
    assert clean["eta_minutes"].max() == 16
    assert clean["created_at"].dt.tz is not None


def test_clean_journeys_is_idempotent(journeys_with_problems):
    once = cleaning.clean_journeys(journeys_with_problems)
    twice = cleaning.clean_journeys(once)

    pd.testing.assert_frame_equal(once, twice)


def test_clean_journeys_parses_route_and_flags_failures():
    frame = pd.DataFrame(
        [
            make_journey("S-001", 5, "2026-11-01 08:00:00+00:00", route='["Home", "B"]'),
            make_journey("S-002", 6, "2026-11-01 09:00:00+00:00", route="not json"),
        ],
        columns=JOURNEY_COLUMNS,
    )

    clean = cleaning.clean_journeys(frame)
    report = cleaning.cleaning_report(clean)

    assert clean["route"].tolist() == [["Home", "B"], []]
    assert report["route_parse_failures"] == 1


def test_clean_journeys_standardizes_status():
    frame = pd.DataFrame(
        [
            make_journey("S-001", 5, "2026-11-01 08:00:00+00:00", status=" completed "),
            make_journey("S-002", 6, "2026-11-01 09:00:00+00:00", status=None),
            make_journey("S-003", 7, "2026-11-01 10:00:00+00:00", status="SOS"),
        ],
        columns=JOURNEY_COLUMNS,
    )

    clean = cleaning.clean_journeys(frame)

    assert clean["status"].tolist() == ["COMPLETED", cleaning.UNKNOWN_STATUS, "SOS"]


def test_clean_events_fills_missing_place_and_validates_types():
    frame = pd.DataFrame(
        [
            make_event(1, "S-001", "STARTED", "2026-11-01 08:00:00+00:00", place="Home"),
            make_event(2, "S-001", "LOCATION_UPDATE", "2026-11-01 08:02:00+00:00"),
            make_event(3, "S-001", "TELEPORT", "2026-11-01 08:03:00+00:00", place="B"),
            make_event(4, "S-001", "sos", "2026-11-01 08:04:00+00:00", place="C"),
        ],
        columns=EVENT_COLUMNS,
    )

    clean = cleaning.clean_events(frame)
    report = cleaning.cleaning_report(pd.DataFrame(columns=JOURNEY_COLUMNS), clean)

    assert report["events_places_filled"] == 1
    assert "TELEPORT" not in set(clean["event_type"])
    assert set(clean["event_type"]) == {"STARTED", "LOCATION_UPDATE", "SOS"}
    assert clean.loc[clean["event_type"] == "LOCATION_UPDATE", "place"].iloc[0] == (
        cleaning.UNKNOWN_PLACE
    )


def test_clean_events_drops_orphans_when_journeys_given():
    journeys = cleaning.clean_journeys(
        pd.DataFrame(
            [make_journey("S-001", 5, "2026-11-01 08:00:00+00:00")],
            columns=JOURNEY_COLUMNS,
        )
    )
    events = pd.DataFrame(
        [
            make_event(1, "S-001", "STARTED", "2026-11-01 08:00:00+00:00", place="Home"),
            make_event(2, "S-999", "STARTED", "2026-11-01 08:00:00+00:00", place="Home"),
        ],
        columns=EVENT_COLUMNS,
    )

    clean = cleaning.clean_events(events, journeys)
    report = cleaning.cleaning_report(journeys, clean)

    assert report["events_orphans_removed"] == 1
    assert clean["journey_id"].tolist() == ["S-001"]


def test_add_features_on_known_timestamp():
    # 2026-11-05 is a Thursday, 23:30 is night time.
    journeys = cleaning.clean_journeys(
        pd.DataFrame(
            [make_journey("S-001", 30, "2026-11-05 23:30:00+00:00")],
            columns=JOURNEY_COLUMNS,
        )
    )
    events = cleaning.clean_events(
        pd.DataFrame(
            [
                make_event(1, "S-001", "STARTED", "2026-11-05 23:30:00+00:00", place="Home"),
                make_event(2, "S-001", "SOS", "2026-11-05 23:40:00+00:00", place="B"),
                make_event(3, "S-001", "ARRIVED", "2026-11-05 23:55:00+00:00", place="B"),
            ],
            columns=EVENT_COLUMNS,
        ),
        journeys,
    )

    with_features, event_features = cleaning.add_features(journeys, events)

    row = with_features.iloc[0]
    assert row["hour"] == 23
    assert row["is_night"] is True or bool(row["is_night"])
    assert row["weekday"] == "Thursday"
    assert row["route_key"] == "Home>B"
    assert row["events_per_journey"] == 3
    assert bool(row["had_sos"]) is True
    assert event_features["hour"].tolist() == [23, 23, 23]
    assert (event_features["weekday"] == "Thursday").all()


def test_add_features_marks_had_sos_from_status():
    journeys = cleaning.clean_journeys(
        pd.DataFrame(
            [
                make_journey("S-001", 5, "2026-11-01 12:00:00+00:00", status="SOS"),
                make_journey("S-002", 6, "2026-11-01 13:00:00+00:00"),
            ],
            columns=JOURNEY_COLUMNS,
        )
    )
    events = cleaning.clean_events(pd.DataFrame(columns=EVENT_COLUMNS))

    with_features, _ = cleaning.add_features(journeys, events)

    assert with_features["had_sos"].tolist() == [True, False]
    assert with_features["events_per_journey"].tolist() == [0, 0]


def test_add_features_works_on_empty_frames():
    journeys = cleaning.clean_journeys(pd.DataFrame(columns=JOURNEY_COLUMNS))
    events = cleaning.clean_events(pd.DataFrame(columns=EVENT_COLUMNS))

    with_features, event_features = cleaning.add_features(journeys, events)

    assert with_features.empty and event_features.empty
    assert with_features["events_per_journey"].dtype.kind == "i"
    assert "hour" in with_features.columns and "is_night" in event_features.columns


def test_cleaning_report_after_feature_step_has_both_sides(journeys_with_problems):
    journeys = cleaning.clean_journeys(journeys_with_problems)
    events = cleaning.clean_events(
        pd.DataFrame(
            [make_event(1, "S-001", "STARTED", "2026-11-01 08:00:00+00:00")],
            columns=EVENT_COLUMNS,
        ),
        journeys,
    )

    journeys, events = cleaning.add_features(journeys, events)
    one_argument = cleaning.cleaning_report(journeys)
    both = cleaning.cleaning_report(journeys, events)

    assert one_argument["duplicates_removed"] == 2
    assert one_argument["events_rows_after"] == 1
    assert both["events_rows_after"] == 1
