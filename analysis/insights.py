"""Turn the numbers into 3-5 plain-English sentences for the dashboard (Phase C)."""

from __future__ import annotations

from typing import Any

import pandas as pd


def make_insights(
    summary: dict[str, Any],
    sos_by_hour: pd.Series,
    risky_places: pd.Series,
) -> list[str]:
    """Build 3-5 readable findings. Every number comes from the data, none are typed by hand."""
    total_journeys = int(summary.get("total_journeys", 0) or 0)
    total_events = int(summary.get("total_events", 0) or 0)
    sos_count = int(summary.get("sos_count", 0) or 0)
    sos_rate = float(summary.get("sos_rate", 0.0) or 0.0)
    night_rate = float(summary.get("sos_rate_night", 0.0) or 0.0)
    day_rate = float(summary.get("sos_rate_day", 0.0) or 0.0)
    average_eta = float(summary.get("avg_eta", 0.0) or 0.0)
    peak_hour = summary.get("peak_sos_hour")
    busiest_hour = summary.get("busiest_hour")
    route = summary.get("most_common_route")

    if not total_journeys:
        return [
            "There are no journeys in the dataset yet, so there is nothing to report.",
            "Run generate_data.py or connect the database, then analyse again.",
            "The charts will appear as soon as journeys exist.",
        ]

    lines = [
        f"Out of {_count(total_journeys)} journeys and {_count(total_events)} events, "
        f"{_count(sos_count)} journeys ended with an SOS alert ({_percent(sos_rate)} of all trips)."
    ]

    if night_rate and day_rate:
        lines.append(
            f"Night journeys raise SOS alerts {night_rate / day_rate:.1f} times more often than "
            f"daytime journeys ({_percent(night_rate)} against {_percent(day_rate)})."
        )
    elif night_rate and not day_rate:
        lines.append(
            f"Every SOS alert happened at night: {_percent(night_rate)} of night journeys raised "
            "one, and no daytime journey did."
        )

    if peak_hour is None:
        lines.append("No SOS alerts were recorded, so there is no peak hour yet.")
    else:
        peak_hour = int(peak_hour)
        peak_count = _value_at(sos_by_hour, peak_hour)
        lines.append(
            f"Most SOS alerts start around {peak_hour:02d}:00, with "
            f"{_count(peak_count)} in that hour."
        )

    if risky_places is not None and len(risky_places) > 0:
        place = str(risky_places.index[0])
        lines.append(
            f"{place} is the riskiest place with {_count(int(risky_places.iloc[0]))} SOS alerts."
        )

    if route and len(lines) < 5:
        lines.append(f"The most common trip is {route}.")

    if busiest_hour is not None and len(lines) < 5:
        lines.append(
            f"The average trip takes {average_eta:.0f} minutes and the busiest hour is "
            f"{int(busiest_hour):02d}:00."
        )

    # Keep the contract of 3-5 sentences even on very small datasets.
    if len(lines) < 3:
        lines.append(f"Journeys in this dataset average {average_eta:.0f} minutes.")

    return lines[:5]


def _value_at(series: pd.Series, key: int) -> int:
    """Read one value from a Series safely, 0 when the key is missing."""
    if series is None or key not in series.index:
        return 0
    return int(series.loc[key])


def _count(value: int) -> str:
    """Thousands separator for readable text."""
    return f"{value:,}"


def _percent(value: float) -> str:
    """0.1046 -> "10.5%"."""
    return f"{value * 100:.1f}%"
