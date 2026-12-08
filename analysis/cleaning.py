"""Clean raw journey/event data and add analysis features (Phase B)."""

from __future__ import annotations

import json
from typing import Any, Iterable

import pandas as pd

# Night window used everywhere: 22:00-04:59.
NIGHT_HOURS = frozenset(list(range(22, 24)) + list(range(0, 5)))

# Values allowed by database/schema.sql.
VALID_STATUSES = {"ACTIVE", "SOS", "COMPLETED", "CANCELLED"}
VALID_EVENT_TYPES = {
    "STARTED",
    "LOCATION_UPDATE",
    "IM_SAFE",
    "SAFETY_CHECK",
    "DEVIATION",
    "SOS",
    "ARRIVED",
}

# Cleaning counts are kept on the DataFrame so cleaning_report() can read them later.
REPORT_KEY = "cleaning_report"
UNKNOWN_PLACE = "Unknown"
UNKNOWN_STATUS = "UNKNOWN"

DUPLICATE_KEY = ["user_id", "start_place", "destination", "created_at"]


def clean_journeys(df: pd.DataFrame) -> pd.DataFrame:
    """Clean journeys and keep a small report of every removed row.

    Steps: parse timestamps (UTC), drop duplicate rows and duplicate trips,
    standardize status, remove ETA outliers with the IQR rule and parse `route`
    from JSON text into a Python list.
    """
    report: dict[str, Any] = {
        "rows_before": len(df),
        "duplicates_removed": 0,
        "invalid_timestamps_removed": 0,
        "invalid_eta_removed": 0,
        "outliers_removed": 0,
        "nulls_filled": 0,
        "route_parse_failures": 0,
    }
    journeys = df.copy()

    journeys["created_at"] = pd.to_datetime(
        journeys["created_at"], utc=True, errors="coerce"
    )
    bad_time = journeys["created_at"].isna()
    report["invalid_timestamps_removed"] = int(bad_time.sum())
    journeys = journeys.loc[~bad_time]

    before = len(journeys)
    # Route can already be a list when the frame was cleaned before; store it as JSON
    # text for the duplicate check so cleaning stays idempotent.
    journeys["route"] = journeys["route"].map(_route_text)
    journeys = journeys.drop_duplicates()
    journeys = journeys.drop_duplicates(subset=DUPLICATE_KEY, keep="first")
    report["duplicates_removed"] = before - len(journeys)

    journeys["status"] = _standardize_status(journeys["status"])
    report["nulls_filled"] = int(journeys["status"].eq(UNKNOWN_STATUS).sum())

    journeys["eta_minutes"] = pd.to_numeric(journeys["eta_minutes"], errors="coerce")
    bad_eta = journeys["eta_minutes"].isna() | journeys["eta_minutes"].lt(0)
    report["invalid_eta_removed"] = int(bad_eta.sum())
    journeys = journeys.loc[~bad_eta]

    journeys, outliers = _drop_eta_outliers(journeys)
    report["outliers_removed"] = outliers

    parsed_routes = journeys["route"].map(parse_route)
    report["route_parse_failures"] = int(parsed_routes.map(len).eq(0).sum())
    journeys["route"] = parsed_routes

    journeys["eta_minutes"] = journeys["eta_minutes"].astype(int)
    journeys = journeys.reset_index(drop=True)
    report["rows_after"] = len(journeys)
    journeys.attrs[REPORT_KEY] = report
    return journeys


def clean_events(
    df: pd.DataFrame, journeys: pd.DataFrame | Iterable[str] | None = None
) -> pd.DataFrame:
    """Clean events: timestamps, duplicates, missing places and event types.

    Pass `journeys` (a DataFrame with an `id` column or a list of ids) to also drop
    events whose journey does not exist. Without it no rows are dropped for that reason.
    """
    report: dict[str, Any] = {
        "events_rows_before": len(df),
        "events_duplicates_removed": 0,
        "events_invalid_timestamps_removed": 0,
        "events_orphans_removed": 0,
        "events_invalid_types_removed": 0,
        "events_places_filled": 0,
    }
    events = df.copy()

    events["created_at"] = pd.to_datetime(
        events["created_at"], utc=True, errors="coerce"
    )
    bad_time = events["created_at"].isna()
    report["events_invalid_timestamps_removed"] = int(bad_time.sum())
    events = events.loc[~bad_time]

    before = len(events)
    events = events.drop_duplicates()
    report["events_duplicates_removed"] = before - len(events)

    events["event_type"] = events["event_type"].astype(str).str.strip().str.upper()
    valid_type = events["event_type"].isin(VALID_EVENT_TYPES)
    report["events_invalid_types_removed"] = int((~valid_type).sum())
    events = events.loc[valid_type]

    missing_place = events["place"].isna() | events["place"].astype(str).str.strip().eq("")
    report["events_places_filled"] = int(missing_place.sum())
    events.loc[missing_place, "place"] = UNKNOWN_PLACE

    if journeys is not None:
        valid_ids = _journey_ids(journeys)
        orphans = ~events["journey_id"].isin(valid_ids)
        report["events_orphans_removed"] = int(orphans.sum())
        events = events.loc[~orphans]

    events = events.reset_index(drop=True)
    report["events_rows_after"] = len(events)
    events.attrs[REPORT_KEY] = report
    return events


def add_features(
    journeys: pd.DataFrame, events: pd.DataFrame
) -> tuple[pd.DataFrame, pd.DataFrame]:
    """Add the analysis columns used by EDA and the charts.

    Journeys get `hour`, `weekday`, `date`, `is_night`, `events_per_journey`,
    `had_sos` and `route_key`. Events get `hour`, `weekday` and `is_night`.
    """
    journeys = journeys.copy()
    events = events.copy()

    _add_time_features(journeys)
    _add_time_features(events)

    journeys["date"] = pd.to_datetime(journeys["created_at"], utc=True).dt.normalize()

    events_per_journey = events.groupby("journey_id").size()
    journeys["events_per_journey"] = (
        journeys["id"].map(events_per_journey).fillna(0).astype(int)
    )

    sos_journey_ids = set(events.loc[events["event_type"].eq("SOS"), "journey_id"])
    journeys["had_sos"] = journeys["id"].isin(sos_journey_ids) | journeys[
        "status"
    ].eq("SOS")

    journeys["route_key"] = [
        route_key(route, start, destination)
        for route, start, destination in zip(
            journeys["route"], journeys["start_place"], journeys["destination"]
        )
    ]

    # Keep the cleaning counts reachable from the journeys frame.
    merged = dict(journeys.attrs.get(REPORT_KEY, {}))
    merged.update(events.attrs.get(REPORT_KEY, {}))
    journeys.attrs[REPORT_KEY] = merged
    events.attrs[REPORT_KEY] = dict(events.attrs.get(REPORT_KEY, {}))
    return journeys, events


def cleaning_report(
    journeys: pd.DataFrame, events: pd.DataFrame | None = None
) -> dict[str, Any]:
    """Return the cleaning counts for the cleaned frames.

    The numbers come from `clean_journeys` / `clean_events` / `add_features`; any
    missing value falls back to a sensible default so the report can always print.
    """
    report = dict(journeys.attrs.get(REPORT_KEY, {}))
    if events is not None:
        report.update(events.attrs.get(REPORT_KEY, {}))

    report.setdefault("rows_before", len(journeys))
    report.setdefault("rows_after", len(journeys))
    report.setdefault("duplicates_removed", 0)
    report.setdefault("outliers_removed", 0)
    report.setdefault("nulls_filled", 0)
    report.setdefault("events_rows_before", 0)
    report.setdefault("events_rows_after", 0)
    report.setdefault("events_duplicates_removed", 0)
    report.setdefault("events_orphans_removed", 0)
    report.setdefault("events_places_filled", 0)
    return report


def route_key(route: Any, start: Any = None, destination: Any = None) -> str:
    """Build a readable route label such as "Home>B>D>Uni"."""
    places = parse_route(route)
    if not places and start is not None and destination is not None:
        places = [str(start), str(destination)]
    return ">".join(places)


def parse_route(value: Any) -> list[str]:
    """Turn a route (JSON text, list or tuple) into a list of place names."""
    if isinstance(value, (list, tuple)):
        return [str(item) for item in value]
    if value is None:
        return []
    if not isinstance(value, (str, bytes)) and pd.isna(value):
        return []

    try:
        parsed = json.loads(str(value))
    except (TypeError, ValueError):
        return []

    if isinstance(parsed, str):
        return [parsed]
    if isinstance(parsed, (list, tuple)):
        return [str(item) for item in parsed]
    return []


def _route_text(value: Any) -> str:
    """Route as JSON text, so duplicate checks work for lists and strings alike."""
    if isinstance(value, (list, tuple)):
        return json.dumps(list(value))
    if value is None:
        return ""
    if not isinstance(value, (str, bytes)) and pd.isna(value):
        return ""
    return str(value)


def _standardize_status(values: pd.Series) -> pd.Series:
    """Upper-case status values and replace anything unknown with UNKNOWN."""
    text = values.astype("string").str.strip().str.upper()
    text = text.fillna(UNKNOWN_STATUS)
    text = text.where(text.isin(VALID_STATUSES), UNKNOWN_STATUS)
    return text.astype(object)


def _drop_eta_outliers(frame: pd.DataFrame) -> tuple[pd.DataFrame, int]:
    """Remove ETA outliers with the 1.5 x IQR rule and return how many were dropped."""
    if frame.empty:
        return frame, 0

    q1 = frame["eta_minutes"].quantile(0.25)
    q3 = frame["eta_minutes"].quantile(0.75)
    spread = q3 - q1
    if spread == 0:
        # All values are the same, so nothing can be an outlier.
        return frame, 0

    low = q1 - 1.5 * spread
    high = q3 + 1.5 * spread
    keep = frame["eta_minutes"].between(low, high)
    return frame.loc[keep], int((~keep).sum())


def _add_time_features(frame: pd.DataFrame) -> None:
    """Add `hour`, `weekday` and `is_night` columns in place (works on empty frames)."""
    if frame.empty:
        frame["hour"] = pd.Series(dtype=int)
        frame["weekday"] = pd.Series(dtype=object)
        frame["is_night"] = pd.Series(dtype=bool)
        return

    created = pd.to_datetime(frame["created_at"], utc=True)
    frame["hour"] = created.dt.hour.astype(int)
    frame["weekday"] = created.dt.day_name().astype(object)
    frame["is_night"] = frame["hour"].isin(NIGHT_HOURS)


def _journey_ids(journeys: pd.DataFrame | Iterable[str]) -> set[str]:
    """Accept a journeys DataFrame or an iterable of ids and return a set of ids."""
    if isinstance(journeys, pd.DataFrame):
        if "id" not in journeys.columns:
            raise ValueError("journeys frame must have an 'id' column")
        return set(journeys["id"].astype(str))
    return {str(item) for item in journeys}
