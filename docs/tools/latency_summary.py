#!/usr/bin/env python3
"""Summarise SafeGo API latency from backend/logs/latency.csv.

The Phase 7 latency middleware writes rows with these columns:
    timestampUtc,method,path,status,durationMs

For every "METHOD path" route (journey IDs normalised to {id}) the tool prints:
    count, average, median, min, max and 95th percentile (ms).

Standard library only. Usage:
    python docs/tools/latency_summary.py
    python docs/tools/latency_summary.py --file path/to/latency.csv
    python docs/tools/latency_summary.py --self-test
"""

import argparse
import csv
import math
import re
import statistics
import sys
import tempfile
from pathlib import Path

REQUIRED_COLUMNS = ["timestampUtc", "method", "path", "status", "durationMs"]

# docs/tools/latency_summary.py -> repo root is three levels up.
PROJECT_ROOT = Path(__file__).resolve().parents[2]
DEFAULT_FILE = PROJECT_ROOT / "backend" / "logs" / "latency.csv"

# Journey ids look like J-101; also accept numeric and GUID segments.
ID_PATTERNS = [
    re.compile(r"/[A-Za-z]+-\d+(?=/|$)"),
    re.compile(
        r"/[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-"
        r"[0-9a-fA-F]{4}-[0-9a-fA-F]{12}(?=/|$)"
    ),
    re.compile(r"/\d+(?=/|$)"),
]


def normalize_path(path):
    """Turn /api/journeys/J-101/timeline into /api/journeys/{id}/timeline."""
    value = (path or "").strip().split("?", 1)[0]
    for pattern in ID_PATTERNS:
        value = pattern.sub("/{id}", value)
    return value or "/"


def percentile(values, percent):
    """Linear-interpolation percentile (same idea as numpy's default)."""
    ordered = sorted(values)
    if not ordered:
        return 0.0
    if len(ordered) == 1:
        return float(ordered[0])
    position = (len(ordered) - 1) * (percent / 100.0)
    lower = math.floor(position)
    upper = math.ceil(position)
    if lower == upper:
        return float(ordered[int(position)])
    weight = position - lower
    return ordered[lower] * (1.0 - weight) + ordered[upper] * weight


def load_rows(path):
    """Read the CSV and return a list of {method, path, duration} dicts."""
    # utf-8-sig tolerates a BOM added by some Windows CSV tools.
    with path.open(newline="", encoding="utf-8-sig") as handle:
        reader = csv.DictReader(handle)
        fieldnames = reader.fieldnames or []
        missing = [name for name in REQUIRED_COLUMNS if name not in fieldnames]
        if missing:
            raise ValueError(
                f"Missing column(s): {', '.join(missing)}. "
                f"Expected: {', '.join(REQUIRED_COLUMNS)}."
            )

        rows = []
        for line_number, raw in enumerate(reader, start=2):
            try:
                duration = float(raw["durationMs"])
            except (TypeError, ValueError):
                print(f"Warning: skipping line {line_number} (bad durationMs).", file=sys.stderr)
                continue

            method = (raw["method"] or "").strip().upper() or "?"
            rows.append(
                {
                    "method": method,
                    "path": normalize_path(raw["path"]),
                    "duration": duration,
                }
            )
    return rows


def summarize(rows):
    """Group durations by "METHOD path" and compute the statistics."""
    groups = {}
    for row in rows:
        key = f"{row['method']} {row['path']}"
        groups.setdefault(key, []).append(row["duration"])

    summary = []
    for route in sorted(groups):
        durations = groups[route]
        summary.append(
            {
                "route": route,
                "count": len(durations),
                "average": statistics.fmean(durations),
                "median": statistics.median(durations),
                "min": min(durations),
                "max": max(durations),
                "p95": percentile(durations, 95),
            }
        )
    return summary


def print_summary(summary, source):
    if not summary:
        print(f"No rows in {source}. Send some requests to the API first.")
        return

    headers = ["Route", "Count", "Avg", "Median", "Min", "Max", "P95"]
    table = [headers]
    for item in summary:
        table.append(
            [
                item["route"],
                str(item["count"]),
                f"{item['average']:.1f}",
                f"{item['median']:.1f}",
                f"{item['min']:.1f}",
                f"{item['max']:.1f}",
                f"{item['p95']:.1f}",
            ]
        )

    widths = [max(len(row[i]) for row in table) for i in range(len(headers))]

    def line(row):
        return "  ".join(row[i].ljust(widths[i]) for i in range(len(headers))).rstrip()

    print(f"Source: {source}")
    print(f"Requests: {sum(item['count'] for item in summary)}")
    print()
    print(line(headers))
    print("  ".join("-" * width for width in widths))
    for row in table[1:]:
        print(line(row))
    print()
    print("Durations are in milliseconds (ms). P95 = 95th percentile.")


def self_test():
    """Build a small CSV, summarise it and check the known results."""
    with tempfile.TemporaryDirectory() as temp_dir:
        csv_path = Path(temp_dir) / "latency.csv"
        csv_path.write_text(
            "timestampUtc,method,path,status,durationMs\n"
            "2026-12-05T10:00:00Z,GET,/api/journeys/J-101/timeline,200,10\n"
            "2026-12-05T10:00:01Z,GET,/api/journeys/J-202/timeline,200,20\n"
            "2026-12-05T10:00:02Z,GET,/api/journeys/J-303/timeline,200,30\n"
            "2026-12-05T10:00:03Z,POST,/api/journeys,201,40\n"
            "2026-12-05T10:00:04Z,GET,/api/health,200,5\n",
            encoding="utf-8",
        )

        rows = load_rows(csv_path)
        summary = {item["route"]: item for item in summarize(rows)}

        assert len(rows) == 5, rows
        assert normalize_path("/api/journeys/J-101/timeline") == "/api/journeys/{id}/timeline"
        assert normalize_path("/api/journeys/123") == "/api/journeys/{id}"
        assert normalize_path("/api/journeys?userId=U-1") == "/api/journeys"

        timeline = summary["GET /api/journeys/{id}/timeline"]
        assert timeline["count"] == 3, timeline
        assert timeline["average"] == 20.0, timeline
        assert timeline["median"] == 20.0, timeline
        assert timeline["p95"] == 29.0, timeline

        assert summary["POST /api/journeys"]["count"] == 1
        assert summary["GET /api/health"]["min"] == 5.0

    print("Self-test passed.")


def main(argv=None):
    parser = argparse.ArgumentParser(description="Summarise SafeGo API latency.")
    parser.add_argument(
        "--file",
        type=Path,
        default=DEFAULT_FILE,
        help=f"CSV file to read (default: {DEFAULT_FILE})",
    )
    parser.add_argument(
        "--self-test",
        action="store_true",
        help="Run the built-in check and exit.",
    )
    args = parser.parse_args(argv)

    if args.self_test:
        self_test()
        return 0

    if not args.file.exists():
        print(f"Latency file not found: {args.file}")
        print("Run the backend and send a few requests first (Phase 7 logging).")
        return 1

    try:
        rows = load_rows(args.file)
    except (OSError, ValueError) as error:
        print(f"Could not read the latency file: {error}")
        return 1

    if not rows:
        print(f"The latency file is empty: {args.file}")
        return 0

    print_summary(summarize(rows), args.file)
    return 0


if __name__ == "__main__":
    sys.exit(main())
