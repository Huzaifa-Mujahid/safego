"""Generate synthetic SafeGo journeys and events for CSV or database mode (Phase A).

Usage:
    python generate_data.py --to csv --journeys 2000 --days 60
    python generate_data.py --to db --reset

The data is realistic but fake: night journeys and routes through "C" get more
SOS events. Everything is marked is_synthetic = true.
"""

from __future__ import annotations

import argparse
import json
import os
from datetime import datetime, time, timedelta, timezone

import numpy as np
import pandas as pd

import config
import db
import routes

NIGHT_START_HOUR = 22
NIGHT_END_HOUR = 4

DAY_SOS_RATE = 0.04
NIGHT_SOS_MULTIPLIER = 5
RISKY_PLACE = "C"
RISKY_PLACE_MULTIPLIER = 1.8
MAX_SOS_RATE = 0.55

DUPLICATE_SHARE = 0.02
OUTLIER_SHARE = 0.01
MISSING_PLACE_SHARE = 0.03

EVENT_TYPES = (
    "STARTED",
    "LOCATION_UPDATE",
    "IM_SAFE",
    "SAFETY_CHECK",
    "DEVIATION",
    "SOS",
    "ARRIVED",
)


def priority_for(event_type: str) -> int:
    """Map an event type to its priority (1 = urgent, 3 = normal)."""
    if event_type not in EVENT_TYPES:
        raise ValueError(f"Unknown event type: {event_type}")
    if event_type == "SOS":
        return 1
    if event_type in ("SAFETY_CHECK", "DEVIATION"):
        return 2
    return 3


def _is_night(hour: int) -> bool:
    return hour >= NIGHT_START_HOUR or hour < NIGHT_END_HOUR


def _pick_time_of_day(rng: np.random.Generator) -> tuple[int, int]:
    """Pick an hour/minute with two commute peaks and a smaller night share."""
    bucket = rng.random()
    if bucket < 0.30:  # morning peak 08:00-09:30
        minute = int(rng.integers(8 * 60, 9 * 60 + 30))
    elif bucket < 0.60:  # evening peak 17:00-19:00
        minute = int(rng.integers(17 * 60, 19 * 60))
    elif bucket < 0.78:  # night 22:00-03:00
        if rng.random() < 0.65:
            minute = int(rng.integers(22 * 60, 24 * 60))
        else:
            minute = int(rng.integers(0, 3 * 60 + 1))
    else:  # rest of the day
        minute = int(rng.integers(0, 24 * 60))

    return minute // 60, minute % 60


def _sos_rate(hour: int, path: list[str]) -> float:
    rate = DAY_SOS_RATE
    if _is_night(hour):
        rate *= NIGHT_SOS_MULTIPLIER
    if RISKY_PLACE in path:
        rate *= RISKY_PLACE_MULTIPLIER
    return min(rate, MAX_SOS_RATE)


def _build_journey_events(
    journey: dict,
    path: list[str],
    eta_minutes: int,
    rng: np.random.Generator,
) -> list[dict]:
    """Build all events for one journey, in time order."""
    start_time: datetime = journey["created_at"]
    duration = timedelta(minutes=eta_minutes)

    def at(fraction: float) -> datetime:
        # Keep timestamps on whole seconds so the CSV stays clean and easy to parse.
        return (start_time + duration * fraction).replace(microsecond=0)

    events: list[dict] = [
        _event(journey["id"], "STARTED", journey["start_place"], at(0.0))
    ]

    # One location update per place on the route.
    last_index = max(len(path) - 1, 1)
    for index, place in enumerate(path):
        events.append(
            _event(journey["id"], "LOCATION_UPDATE", place, at(index / last_index))
        )

    if rng.random() < 0.35:
        events.append(
            _event(journey["id"], "IM_SAFE", rng.choice(path), at(rng.uniform(0.2, 0.9)))
        )

    safety_chance = 0.45 if _is_night(start_time.hour) else 0.08
    if rng.random() < safety_chance:
        events.append(
            _event(
                journey["id"],
                "SAFETY_CHECK",
                rng.choice(path),
                at(rng.uniform(0.1, 0.95)),
            )
        )

    if rng.random() < 0.06:
        events.append(
            _event(journey["id"], "DEVIATION", rng.choice(path), at(rng.uniform(0.1, 0.9)))
        )

    if journey["status"] == "SOS":
        events.append(
            _event(journey["id"], "SOS", rng.choice(path), at(rng.uniform(0.1, 0.9)))
        )
    else:
        events.append(_event(journey["id"], "ARRIVED", journey["destination"], at(1.0)))

    # A few location updates lose their place on purpose (dirty data).
    for event in events:
        if event["event_type"] == "LOCATION_UPDATE" and rng.random() < MISSING_PLACE_SHARE:
            event["place"] = None

    events.sort(key=lambda item: item["created_at"])
    return events


def _event(
    journey_id: str, event_type: str, place: str | None, created_at: datetime
) -> dict:
    return {
        "journey_id": journey_id,
        "event_type": event_type,
        "priority": priority_for(event_type),
        "place": place,
        "note": None,
        "is_synthetic": True,
        "created_at": created_at.replace(microsecond=0),
    }


def build_journeys(
    count: int, days: int, rng: np.random.Generator, now: datetime
) -> list[dict]:
    """Create `count` synthetic journeys (with their events added separately)."""
    all_routes = routes.all_pairs()
    places = list(config.PLACES)
    journey_rows: list[dict] = []
    event_rows: list[dict] = []

    start_date = (now - timedelta(days=days)).date()

    for index in range(count):
        start = places[int(rng.integers(0, len(places)))]
        destination = places[int(rng.integers(0, len(places)))]
        while destination == start:  # start and destination must differ
            destination = places[int(rng.integers(0, len(places)))]

        path, base_eta = all_routes[(start, destination)]
        eta = base_eta + int(rng.integers(0, 5))  # small traffic delay

        if rng.random() < OUTLIER_SHARE:  # impossible trip, removed later in cleaning
            eta = int(rng.integers(300, 601))

        hour, minute = _pick_time_of_day(rng)
        created_at = datetime.combine(
            start_date + timedelta(days=int(rng.integers(0, days))),
            time(hour, minute),
            tzinfo=timezone.utc,
        )

        is_sos = rng.random() < _sos_rate(hour, path)
        journey = {
            "id": f"S-{index + 1:05d}",
            "user_id": f"U-{int(rng.integers(1, 41)):03d}",
            "start_place": start,
            "destination": destination,
            "route": path,
            "eta_minutes": eta,
            "status": "SOS" if is_sos else "COMPLETED",
            "is_synthetic": True,
            "created_at": created_at,
        }

        journey_rows.append(journey)
        event_rows.extend(_build_journey_events(journey, path, eta, rng))

    return journey_rows, event_rows


def generate_dataset(
    count: int = 2000,
    days: int = 60,
    seed: int = config.SEED,
    now: datetime | None = None,
) -> tuple[pd.DataFrame, pd.DataFrame]:
    """Generate journeys and events with a fixed seed. Same input -> same output."""
    if count <= 0:
        raise ValueError("count must be greater than zero")
    if days <= 0:
        raise ValueError("days must be greater than zero")

    rng = np.random.default_rng(seed)
    moment = (now or datetime.now(timezone.utc)).astimezone(timezone.utc)

    journeys, events = build_journeys(count, days, rng, moment)
    journeys, events = _add_duplicates(journeys, events, rng)

    for index, event in enumerate(events, start=1):
        event["id"] = index

    journeys_frame = pd.DataFrame(journeys, columns=db.JOURNEY_COLUMNS)
    events_frame = pd.DataFrame(events, columns=db.EVENT_COLUMNS)
    return journeys_frame, events_frame


def _add_duplicates(
    journeys: list[dict], events: list[dict], rng: np.random.Generator
) -> tuple[list[dict], list[dict]]:
    """Copy a few journeys (same user/route/time, new id) to make cleaning necessary."""
    if not journeys:
        return journeys, events

    duplicate_count = max(1, int(round(len(journeys) * DUPLICATE_SHARE)))
    picked = rng.choice(len(journeys), size=duplicate_count, replace=False)

    events_by_journey: dict[str, list[dict]] = {}
    for event in events:
        events_by_journey.setdefault(event["journey_id"], []).append(event)

    next_number = len(journeys) + 1
    for position in sorted(int(value) for value in picked):
        original = journeys[position]
        copy = dict(original)
        copy["id"] = f"S-{next_number:05d}"
        next_number += 1
        journeys.append(copy)

        for event in events_by_journey.get(original["id"], []):
            copied_event = dict(event)
            copied_event["journey_id"] = copy["id"]
            events.append(copied_event)

    return journeys, events


def write_csv(journeys: pd.DataFrame, events: pd.DataFrame) -> list[str]:
    """Write both tables to analysis/data as CSV (column names = database columns)."""
    output = db.data_dir()
    output.mkdir(parents=True, exist_ok=True)

    journeys_path = output / "journeys.csv"
    events_path = output / "events.csv"

    journeys_to_write = journeys.copy()
    journeys_to_write["route"] = journeys_to_write["route"].map(json.dumps)
    journeys_to_write.to_csv(journeys_path, index=False)

    events.to_csv(events_path, index=False)
    return [str(journeys_path), str(events_path)]


def write_db(journeys: pd.DataFrame, events: pd.DataFrame, reset: bool = False) -> None:
    """Insert the generated rows into Supabase/PostgreSQL using DATABASE_URL."""
    try:
        import psycopg2
        from psycopg2.extras import execute_values
    except ImportError as exc:  # pragma: no cover - depends on the local machine
        raise RuntimeError(
            "psycopg2 is not installed. Run: pip install -r requirements.txt"
        ) from exc

    url = os.environ.get("DATABASE_URL")
    if not url:
        raise RuntimeError(
            "DATABASE_URL is not set. Add it to analysis/.env before using --to db."
        )

    journey_rows = [
        (
            row.id,
            row.user_id,
            row.start_place,
            row.destination,
            json.dumps(list(row.route)),
            int(row.eta_minutes),
            row.status,
            True,
            row.created_at,
        )
        for row in journeys.itertuples(index=False)
    ]

    event_rows = [
        (
            row.journey_id,
            row.event_type,
            int(row.priority),
            row.place,
            row.note,
            True,
            row.created_at,
        )
        for row in events.itertuples(index=False)
    ]

    connection = psycopg2.connect(url)
    try:
        with connection, connection.cursor() as cursor:
            if reset:
                # Only synthetic rows are deleted, real rows are never touched.
                cursor.execute("delete from journey_events where is_synthetic = true")
                cursor.execute("delete from journeys where is_synthetic = true")
                print("Reset: removed old synthetic rows.")

            if journey_rows:
                execute_values(
                    cursor,
                    """
                    insert into journeys
                        (id, user_id, start_place, destination, route, eta_minutes,
                         status, is_synthetic, created_at)
                    values %s
                    """,
                    journey_rows,
                    template="(%s, %s, %s, %s, %s::jsonb, %s, %s, %s, %s)",
                    page_size=500,
                )

            if event_rows:
                execute_values(
                    cursor,
                    """
                    insert into journey_events
                        (journey_id, event_type, priority, place, note,
                         is_synthetic, created_at)
                    values %s
                    """,
                    event_rows,
                    page_size=1000,
                )
    finally:
        connection.close()


def summarize(journeys: pd.DataFrame, events: pd.DataFrame) -> None:
    """Print a short summary of the generated data."""
    dates = pd.to_datetime(journeys["created_at"])
    sos_journeys = int((journeys["status"] == "SOS").sum())
    sos_events = int((events["event_type"] == "SOS").sum())

    print(f"journeys:      {len(journeys)}")
    print(f"events:        {len(events)}")
    print(f"SOS journeys:  {sos_journeys}")
    print(f"SOS events:    {sos_events}")
    print(f"date range:    {dates.min():%Y-%m-%d} -> {dates.max():%Y-%m-%d}")


def _load_env() -> None:
    """Load analysis/.env when python-dotenv is available."""
    try:
        from dotenv import load_dotenv
    except ImportError:
        return
    load_dotenv(config.ANALYSIS_DIR / ".env")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Generate synthetic SafeGo data.")
    parser.add_argument("--journeys", type=int, default=2000)
    parser.add_argument("--days", type=int, default=60)
    parser.add_argument("--to", choices=["csv", "db"], default="csv")
    parser.add_argument(
        "--reset",
        action="store_true",
        help="db mode only: delete old synthetic rows before inserting",
    )
    args = parser.parse_args(argv)

    _load_env()
    journeys, events = generate_dataset(args.journeys, args.days)

    if args.to == "csv":
        files = write_csv(journeys, events)
        print("CSV files written:")
        for path in files:
            print(f"  {path}")
    else:
        write_db(journeys, events, reset=args.reset)
        print("Rows inserted into the database (is_synthetic = true).")

    summarize(journeys, events)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
