"""Run the full pipeline: load, clean, analyse, chart and write insights (Phase C)."""

from __future__ import annotations

import argparse
import json
import os
import sys
from datetime import datetime, timezone
from pathlib import Path

import charts
import cleaning
import config
import db
import eda
import insights


def build_arg_parser() -> argparse.ArgumentParser:
    """CLI options: data source and output folder."""
    parser = argparse.ArgumentParser(
        description="Run the SafeGo analysis pipeline and write the dashboard charts."
    )
    parser.add_argument(
        "--source",
        choices=["csv", "db"],
        default=os.environ.get("DATA_SOURCE", "csv").strip().lower(),
        help="Where to read data from (default: DATA_SOURCE or csv).",
    )
    parser.add_argument(
        "--out",
        default=None,
        help="Output folder for the charts (default: wwwroot/charts from config.py).",
    )
    return parser


def run(source: str = "csv", out_dir: str | Path | None = None) -> list[Path]:
    """Run every pipeline step and return the created files."""
    os.environ["DATA_SOURCE"] = source
    output = Path(out_dir) if out_dir else config.CHARTS_DIR
    output.mkdir(parents=True, exist_ok=True)

    journeys = cleaning.clean_journeys(db.load_journeys())
    events = cleaning.clean_events(db.load_events(), journeys)
    journeys, events = cleaning.add_features(journeys, events)

    report = cleaning.cleaning_report(journeys, events)
    numbers = eda.summary(journeys, events)
    sos_hours = eda.sos_by_hour(events)
    places = eda.risky_places(events)

    created = charts.build_all(journeys, events, output)

    payload = {
        "generatedAt": datetime.now(timezone.utc).isoformat(timespec="seconds"),
        "insights": insights.make_insights(numbers, sos_hours, places),
    }
    insights_path = output / "insights.json"
    insights_path.write_text(
        json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8"
    )
    created.append(insights_path)

    _print_report(report, numbers, created)
    return created


def main(argv: list[str] | None = None) -> int:
    """CLI entry point. Returns 0 on success and 1 with a clear message on failure."""
    args = build_arg_parser().parse_args(argv)
    try:
        run(source=args.source, out_dir=args.out)
    except Exception as exc:  # Keep the CLI friendly: one line, no traceback.
        print(f"Analysis failed: {exc}", file=sys.stderr)
        return 1
    return 0


def _print_report(
    report: dict[str, object], numbers: dict[str, object], created: list[Path]
) -> None:
    """Print the cleaning report, the summary and the created files."""
    print("Cleaning report:")
    for key, value in report.items():
        print(f"  {key}: {value}")

    print("\nSummary:")
    for key, value in numbers.items():
        print(f"  {key}: {value}")

    print("\nCreated files:")
    for path in created:
        print(f"  {path}")


if __name__ == "__main__":
    raise SystemExit(main())
