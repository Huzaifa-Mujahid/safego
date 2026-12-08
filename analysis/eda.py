"""Exploratory data analysis functions that return numbers, not plots (Phase B)."""

from __future__ import annotations

from typing import Any

import pandas as pd

import cleaning

SOS = "SOS"

NUMERIC_FEATURES = [
    "eta_minutes",
    "hour",
    "events_per_journey",
    "had_sos",
    "is_night",
]


def summary(journeys: pd.DataFrame, events: pd.DataFrame) -> dict[str, Any]:
    """Return the headline numbers used by the report, the charts and the insights."""
    total_journeys = len(journeys)
    total_events = len(events)

    sos_per_hour = sos_by_hour(events)
    sos_from_events = int(sos_per_hour.sum())
    sos_count = sos_from_events or int(_had_sos(journeys).sum())

    eta = _numeric(journeys, "eta_minutes").dropna()
    busiest_hour = _peak_hour(events)
    peak_sos_hour = int(sos_per_hour.idxmax()) if sos_per_hour.sum() > 0 else None

    return {
        "total_journeys": total_journeys,
        "total_events": total_events,
        "sos_count": sos_count,
        "sos_rate": _safe_ratio(sos_count, total_journeys),
        "sos_rate_day": _sos_rate(journeys, night=False),
        "sos_rate_night": _sos_rate(journeys, night=True),
        "avg_eta": float(eta.mean()) if not eta.empty else 0.0,
        "median_eta": float(eta.median()) if not eta.empty else 0.0,
        "busiest_hour": busiest_hour,
        "peak_sos_hour": peak_sos_hour,
        "most_common_route": most_common_route(journeys),
    }


def sos_by_hour(events: pd.DataFrame) -> pd.Series:
    """SOS events for every hour of the day, always 24 rows, zero filled."""
    counts = pd.Series(0, index=range(24), dtype=int, name="sos")
    if events is None or events.empty:
        return counts

    sos = events.loc[events["event_type"] == SOS]
    if sos.empty:
        return counts

    hours = sos["hour"] if "hour" in sos.columns else _hour(sos)
    observed = hours.dropna().astype(int).value_counts()
    counts = counts.add(observed, fill_value=0).astype(int)
    counts.name = "sos"
    return counts


def risky_places(events: pd.DataFrame) -> pd.Series:
    """SOS count per place, highest first. "Unknown" is not a real place, so it is skipped."""
    if events is None or events.empty:
        return pd.Series(dtype=int, name="sos")

    sos = events.loc[events["event_type"] == SOS]
    places = sos["place"].fillna(cleaning.UNKNOWN_PLACE).astype(str)
    places = places[places != cleaning.UNKNOWN_PLACE]
    if places.empty:
        return pd.Series(dtype=int, name="sos")

    counts = places.value_counts().astype(int)
    counts.name = "sos"
    return counts.sort_values(ascending=False, kind="stable")


def journeys_per_day(journeys: pd.DataFrame) -> pd.Series:
    """Daily journey count, indexed by date and sorted from oldest to newest."""
    if journeys is None or journeys.empty:
        return pd.Series(dtype=int, name="journeys")

    dates = journeys["date"] if "date" in journeys.columns else _date(journeys)
    counts = dates.dropna().value_counts().sort_index()
    counts.name = "journeys"
    return counts.astype(int)


def correlation_frame(journeys: pd.DataFrame) -> pd.DataFrame:
    """Numeric feature frame (0/1 for the flags) ready for `.corr()`."""
    if journeys is None or journeys.empty:
        return pd.DataFrame(columns=NUMERIC_FEATURES)

    frame = pd.DataFrame(index=journeys.index)
    for column in ("eta_minutes", "hour"):
        frame[column] = _numeric(journeys, column)
    frame["events_per_journey"] = _numeric(journeys, "events_per_journey")
    frame["had_sos"] = _had_sos(journeys).astype(int)
    frame["is_night"] = (
        journeys["is_night"] if "is_night" in journeys.columns else False
    )
    frame["is_night"] = frame["is_night"].fillna(False).astype(int)
    return frame[NUMERIC_FEATURES]


def most_common_route(journeys: pd.DataFrame) -> str | None:
    """The route label that appears most often, or None when there are no journeys."""
    if journeys is None or journeys.empty:
        return None

    if "route_key" in journeys.columns:
        keys = journeys["route_key"].dropna().astype(str)
    else:
        keys = pd.Series(
            [
                cleaning.route_key(route, start, destination)
                for route, start, destination in zip(
                    journeys["route"], journeys["start_place"], journeys["destination"]
                )
            ]
        )

    keys = keys[keys != ""]
    if keys.empty:
        return None
    return str(keys.value_counts().idxmax())


def _had_sos(journeys: pd.DataFrame) -> pd.Series:
    """True for journeys that ended in SOS (from the flag, else from the status)."""
    if "had_sos" in journeys.columns:
        return journeys["had_sos"].fillna(False).astype(bool)
    if "status" in journeys.columns:
        return journeys["status"].eq(SOS)
    return pd.Series(False, index=journeys.index, dtype=bool)


def _sos_rate(journeys: pd.DataFrame, night: bool) -> float:
    """SOS rate for the night or the day group. 0.0 when that group is empty."""
    if journeys is None or journeys.empty or "is_night" not in journeys.columns:
        return 0.0

    flags = journeys["is_night"].fillna(False).astype(bool)
    group = journeys.loc[flags if night else ~flags]
    return _safe_ratio(int(_had_sos(group).sum()), len(group))


def _peak_hour(events: pd.DataFrame) -> int | None:
    """Hour with the most events, or None when there are no events."""
    if events is None or events.empty:
        return None

    hours = events["hour"] if "hour" in events.columns else _hour(events)
    hours = hours.dropna().astype(int)
    if hours.empty:
        return None
    return int(hours.value_counts().idxmax())


def _hour(frame: pd.DataFrame) -> pd.Series:
    return pd.to_datetime(frame["created_at"], utc=True).dt.hour


def _numeric(frame: pd.DataFrame, column: str) -> pd.Series:
    """Column as numbers, or an empty numeric Series when the column is missing."""
    if column not in frame.columns:
        return pd.Series(dtype=float)
    return pd.to_numeric(frame[column], errors="coerce")


def _date(frame: pd.DataFrame) -> pd.Series:
    return pd.to_datetime(frame["created_at"], utc=True).dt.normalize()


def _safe_ratio(part: int, whole: int) -> float:
    return float(part) / float(whole) if whole else 0.0
