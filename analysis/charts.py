"""Build the dashboard charts and save them as PNG files (Phase C)."""

from __future__ import annotations

from pathlib import Path

import matplotlib

matplotlib.use("Agg")  # No window needed, charts are saved to disk.

import matplotlib.pyplot as plt
import pandas as pd
import seaborn as sns
from matplotlib.colors import LinearSegmentedColormap

import config
import eda

FIG_SIZE = (8, 6)
DPI = 100  # 800x600 px, readable on a phone.
WEEKDAY_ORDER = ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]
NO_DATA = "No data yet"

# Light blue -> navy, so the heatmaps match the app colours.
BRAND_CMAP = LinearSegmentedColormap.from_list(
    "safego", ["#FFFFFF", config.COLOR_ACCENT, config.COLOR_PRIMARY]
)

sns.set_theme(style="whitegrid")


def sos_per_hour(sos_counts: pd.Series, out_dir: Path) -> Path:
    """Bar chart: SOS count for every hour of the day."""
    counts = pd.Series(sos_counts, dtype=int).reindex(range(24), fill_value=0)

    fig, ax = plt.subplots(figsize=FIG_SIZE)
    ax.bar(counts.index, counts.values, color=config.COLOR_PRIMARY, width=0.8)
    ax.set_title("SOS events per hour")
    ax.set_xlabel("Hour of day (0-23)")
    ax.set_ylabel("SOS events (count)")
    ax.set_xticks(range(0, 24, 2))
    ax.set_xlim(-0.5, 23.5)
    return _save(fig, out_dir, "sos_per_hour.png")


def journeys_per_day(per_day: pd.Series, out_dir: Path) -> Path:
    """Line chart: daily journey count."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    if per_day is None or len(per_day) == 0:
        _no_data(ax)
    else:
        series = pd.Series(per_day).sort_index()
        ax.plot(
            series.index,
            series.values,
            marker="o",
            linewidth=2,
            color=config.COLOR_PRIMARY,
        )
        ax.set_title("Journeys per day")
        ax.set_xlabel("Date")
        ax.set_ylabel("Journeys (count)")
        fig.autofmt_xdate()
    return _save(fig, out_dir, "journeys_per_day.png")


def eta_distribution(journeys: pd.DataFrame, out_dir: Path) -> Path:
    """Histogram with KDE: distribution of ETA minutes."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    eta = _numeric(journeys, "eta_minutes").dropna()
    if eta.empty:
        _no_data(ax)
    else:
        sns.histplot(eta, bins=20, kde=True, color=config.COLOR_PRIMARY, ax=ax)
        ax.set_title("ETA distribution")
        ax.set_xlabel("ETA (minutes)")
        ax.set_ylabel("Journeys (count)")
    return _save(fig, out_dir, "eta_distribution.png")


def event_types(events: pd.DataFrame, out_dir: Path) -> Path:
    """Countplot: how many events of each type."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    if events is None or events.empty:
        _no_data(ax)
    else:
        order = events["event_type"].value_counts().index.tolist()
        sns.countplot(
            data=events,
            x="event_type",
            order=order,
            color=config.COLOR_ACCENT,
            edgecolor=config.COLOR_PRIMARY,
            ax=ax,
        )
        ax.set_title("Event types")
        ax.set_xlabel("Event type")
        ax.set_ylabel("Events (count)")
        ax.tick_params(axis="x", rotation=30)
    return _save(fig, out_dir, "event_types.png")


def hour_weekday_heatmap(events: pd.DataFrame, out_dir: Path) -> Path:
    """Heatmap: event count per weekday (Mon-Sun) and hour of day."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    if events is None or events.empty:
        _no_data(ax)
    else:
        frame = pd.crosstab(_weekday(events), _hour(events))
        frame = frame.reindex(index=WEEKDAY_ORDER, columns=range(24), fill_value=0)
        sns.heatmap(
            frame,
            cmap=BRAND_CMAP,
            cbar_kws={"label": "Events (count)"},
            linewidths=0.2,
            linecolor="white",
            ax=ax,
        )
        ax.set_title("Events by weekday and hour")
        ax.set_xlabel("Hour of day (0-23)")
        ax.set_ylabel("Weekday")
        ax.set_xticks(range(0, 24, 2))
        ax.set_xticklabels(range(0, 24, 2))
    return _save(fig, out_dir, "hour_weekday_heatmap.png")


def eta_by_route(journeys: pd.DataFrame, out_dir: Path) -> Path:
    """Boxplot: ETA spread for the six most common routes."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    eta = _numeric(journeys, "eta_minutes")
    routes = journeys["route_key"].astype(str) if "route_key" in journeys.columns else None
    if journeys is None or journeys.empty or eta.empty or routes is None:
        _no_data(ax)
    else:
        top = routes.value_counts().head(6).index.tolist()
        subset = pd.DataFrame({"route_key": routes, "eta_minutes": eta}).dropna()
        subset = subset.loc[subset["route_key"].isin(top)]
        sns.boxplot(
            data=subset,
            x="route_key",
            y="eta_minutes",
            order=top,
            color=config.COLOR_ACCENT,
            ax=ax,
        )
        ax.set_title("ETA by route")
        ax.set_xlabel("Route")
        ax.set_ylabel("ETA (minutes)")
        ax.tick_params(axis="x", rotation=30)
    return _save(fig, out_dir, "eta_by_route.png")


def risky_places(places: pd.Series, out_dir: Path) -> Path:
    """Horizontal bar chart: SOS count per place, the riskiest place on top."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    if places is None or len(places) == 0:
        _no_data(ax)
    else:
        series = pd.Series(places).sort_values(ascending=True)
        ax.barh(series.index, series.values, color=config.COLOR_PRIMARY)
        ax.set_title("Riskiest places")
        ax.set_xlabel("SOS events (count)")
        ax.set_ylabel("Place")
    return _save(fig, out_dir, "risky_places.png")


def correlation(journeys: pd.DataFrame, out_dir: Path) -> Path:
    """Heatmap: correlation between the numeric journey features."""
    fig, ax = plt.subplots(figsize=FIG_SIZE)
    frame = eda.correlation_frame(journeys)
    if frame.empty or len(frame) < 2:
        _no_data(ax)
    else:
        matrix = frame.corr(numeric_only=True)
        sns.heatmap(
            matrix,
            annot=True,
            fmt=".2f",
            cmap=BRAND_CMAP,
            vmin=-1,
            vmax=1,
            square=True,
            cbar_kws={"label": "Correlation"},
            ax=ax,
        )
        ax.set_title("Correlation")
    return _save(fig, out_dir, "correlation.png")


def build_all(journeys: pd.DataFrame, events: pd.DataFrame, out_dir: Path) -> list[Path]:
    """Create all eight dashboard charts and return their file paths."""
    return [
        sos_per_hour(eda.sos_by_hour(events), out_dir),
        journeys_per_day(eda.journeys_per_day(journeys), out_dir),
        eta_distribution(journeys, out_dir),
        event_types(events, out_dir),
        hour_weekday_heatmap(events, out_dir),
        eta_by_route(journeys, out_dir),
        risky_places(eda.risky_places(events), out_dir),
        correlation(journeys, out_dir),
    ]


def _save(fig, out_dir: Path, file_name: str) -> Path:
    """Save the figure as a PNG, close it and return the path."""
    folder = Path(out_dir)
    folder.mkdir(parents=True, exist_ok=True)
    target = folder / file_name
    fig.tight_layout()
    fig.savefig(target, dpi=DPI)
    plt.close(fig)
    return target


def _no_data(ax) -> None:
    """Write a friendly message instead of an empty chart."""
    ax.text(
        0.5,
        0.5,
        NO_DATA,
        ha="center",
        va="center",
        transform=ax.transAxes,
        color=config.COLOR_PRIMARY,
    )
    ax.set_axis_off()


def _numeric(frame: pd.DataFrame, column: str) -> pd.Series:
    """Column as numbers, or an empty Series when the column is missing."""
    if frame is None or column not in frame.columns:
        return pd.Series(dtype=float)
    return pd.to_numeric(frame[column], errors="coerce")


def _hour(events: pd.DataFrame) -> pd.Series:
    """Hour column, computed from created_at when the feature is not there yet."""
    if "hour" in events.columns:
        return events["hour"].astype(int)
    return pd.to_datetime(events["created_at"], utc=True).dt.hour


def _weekday(events: pd.DataFrame) -> pd.Series:
    """Weekday name column, computed from created_at when missing."""
    if "weekday" in events.columns:
        return events["weekday"]
    return pd.to_datetime(events["created_at"], utc=True).dt.day_name()
