"""Paths, graph data and chart styling for the SafeGo analysis pipeline (Phase A)."""

from __future__ import annotations

import re
from pathlib import Path

# Absolute paths resolved from this file, so the code works from any working directory.
ANALYSIS_DIR = Path(__file__).resolve().parent
REPO_ROOT = ANALYSIS_DIR.parent

CHARTS_DIR = REPO_ROOT / "backend" / "src" / "SafeGo.Api" / "wwwroot" / "charts"
DATA_DIR = ANALYSIS_DIR / "data"
DESIGN_NOTES = REPO_ROOT / "docs" / "DESIGN_NOTES.md"

# The small map used for the university demo (same data as the C# backend).
PLACES = ["Home", "A", "B", "C", "D", "Uni"]

# Undirected road list: (from, to, minutes).
ROADS = [
    ("Home", "A", 4),
    ("Home", "B", 2),
    ("B", "D", 3),
    ("B", "C", 8),
    ("A", "C", 5),
    ("D", "Uni", 6),
    ("C", "Uni", 3),
]

SEED = 42

# Default colours from docs/DESIGN_NOTES.md, used when the file cannot be read.
DEFAULT_NAVY = "#0B1F4B"
DEFAULT_LIGHT_BLUE = "#E6F0FF"
DEFAULT_MID_BLUE = "#B9D4FF"


def _read_palette() -> dict[str, str]:
    """Read the three SafeGo colours from the design notes, with safe fallbacks."""
    palette = {
        "navy": DEFAULT_NAVY,
        "light_blue": DEFAULT_LIGHT_BLUE,
        "mid_blue": DEFAULT_MID_BLUE,
    }
    try:
        text = DESIGN_NOTES.read_text(encoding="utf-8", errors="ignore")
    except OSError:
        return palette

    for line in text.splitlines():
        if not line.strip().startswith("|"):
            continue
        match = re.search(r"#[0-9A-Fa-f]{6}", line)
        if match is None:
            continue
        hex_value = match.group(0).upper()
        cells = [cell.strip() for cell in line.strip().strip("|").split("|")]
        label = cells[0].lower() if cells else ""
        lower_line = line.lower()

        if label == "primary":
            palette["navy"] = hex_value
        elif "container" in label:
            palette["light_blue"] = hex_value
        elif "mid light blue" in lower_line:
            palette["mid_blue"] = hex_value

    return palette


_PALETTE = _read_palette()

# Chart colours, imported by charts.py in Phase C.
COLOR_PRIMARY = _PALETTE["navy"]
COLOR_SECONDARY = _PALETTE["light_blue"]
COLOR_ACCENT = _PALETTE["mid_blue"]
PALETTE = [COLOR_PRIMARY, "#3B6FD4", COLOR_ACCENT, "#7FA9F0", "#1E3A8A", COLOR_SECONDARY]


def ensure_dirs() -> None:
    """Create the output folders used by the pipeline (safe to call many times)."""
    CHARTS_DIR.mkdir(parents=True, exist_ok=True)
    DATA_DIR.mkdir(parents=True, exist_ok=True)


ensure_dirs()
