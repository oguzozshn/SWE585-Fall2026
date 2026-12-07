# /// script
# requires-python = ">=3.10"
# dependencies = ["pandas", "matplotlib"]
# ///
"""Analyses the profiling pass (TermProject.exe -profile): profiler marker times, physics
counters and memory for every scene and condition.

Usage:  uv run profile_breakdown.py <Results/Profile folder> [output folder]

Each run writes two CSVs with one row per frame: Load_120_All_run1.csv (the normal logger,
used here for the physics step count) and Load_120_All_run1_markers.csv (ProfilerBreakdownLogger).
The rows of both files describe the same frames, so they are joined by position.

The profiling pass has one run per scene and condition, and its recorders add overhead, so it
explains where the frame time goes; the FPS results come from the normal measurement runs.
"""
import re
import sys
import warnings
from pathlib import Path

import matplotlib
import matplotlib.pyplot as plt
import pandas as pd

from analyze import SWEEPS, SWEEP_CONDITIONS

matplotlib.use("Agg")
# Adding a few columns to the wide marker tables is fine; pandas warns about it needlessly.
warnings.simplefilter("ignore", pd.errors.PerformanceWarning)

WARMUP_SECONDS = 1.0
NAME = re.compile(r"^Load_(?P<load>\d+)_(?P<condition>[A-Za-z0-9]+)_run(?P<run>\d+)_markers\.csv$")
PHASES = ["intact", "shake", "after"]
ORDER = ["Baseline", "Settings", "WakeOnDemand", "DebrisFreezer", "BudgetGovernor", "All"]
COLORS = {"Baseline": "#8a8a8a", "Settings": "#257de0", "WakeOnDemand": "#f47230",
          "DebrisFreezer": "#00b894", "BudgetGovernor": "#f2a600", "All": "#ee7fac"}

# Main-thread stages of one physics step, in player loop order, and our FixedUpdate scripts.
STAGES = [
    ("Physics.PrepareSimulationStage [ms]", "Prepare (sync transforms in)", "#b6d5f8"),
    ("Physics.RunSimulationStage [ms]", "Run simulation (Physics.Simulate)", "#257de0"),
    ("Physics.PublishResultsStage [ms]", "Publish results (poses out)", "#f47230"),
    ("FixedBehaviourUpdate [ms]", "FixedUpdate scripts", "#00b894"),
]
# Profiler counters jump between frames (e.g. "Active Dynamic Bodies" alternates between about
# half and all bodies), so the timeline uses our own awake-body count and a smoothed contact
# count. "Active Constraints" is left out: it reports hundreds of millions, not a count.
COUNTERS = ["awakeBodies", "Narrowphase Touches", "intactJoints"]
SMOOTH = {"Narrowphase Touches": 15}  # rolling median over this many frames
FIXED_STEP_MS = 20.0  # project fixed timestep (0.02 s); Settings and All use 30 ms
MEMORY = ["Total Used Memory [MB]", "GC Used Memory [MB]", "Gfx Used Memory [MB]"]


def load(folder: Path) -> pd.DataFrame:
    parts = []
    for path in sorted(folder.glob("*_markers.csv")):
        match = NAME.match(path.name)
        if not match:
            continue
        markers = pd.read_csv(path)
        logger = pd.read_csv(path.with_name(path.name.replace("_markers", "")))
        if len(logger) != len(markers):
            sys.exit(f"{path.name}: {len(markers)} marker rows but {len(logger)} logger rows")
        markers["physicsSteps"] = logger["physicsSteps"].values
        markers["intactJoints"] = logger["intactJoints"].values
        markers["awakeBodies"] = logger["awakeBodies"].values
        markers["load"] = int(match["load"])
        markers["condition"] = match["condition"]
        parts.append(markers[markers["time"] >= WARMUP_SECONDS].copy())
    if not parts:
        sys.exit(f"No *_markers.csv files in {folder}")
    return pd.concat(parts, ignore_index=True)


def summarise(frames: pd.DataFrame) -> pd.DataFrame:
    """Per load, condition and phase: mean per frame, plus ms per physics step for time columns."""
    keys = ["load", "condition", "phase"]
    numeric = [c for c in frames.columns if c not in keys + ["time"]]
    per_frame = frames.groupby(keys)[numeric].mean()
    sums = frames.groupby(keys)[numeric].sum()
    for column in numeric:
        if column.endswith("[ms]"):
            per_frame[column.replace("[ms]", "[ms/step]")] = sums[column] / sums["physicsSteps"]
    return per_frame.reset_index()


def conditions_in(table):
    """Optimization conditions only; the parameter sweep has its own chart."""
    present = set(table["condition"]) - SWEEP_CONDITIONS
    return [c for c in ORDER if c in present] + sorted(present - set(ORDER))


def style(ax, title, ylabel, xlabel=None):
    ax.set_title(title, loc="left", fontsize=12)
    ax.set_ylabel(ylabel)
    if xlabel:
        ax.set_xlabel(xlabel)
    ax.grid(axis="y", color="#e5e5e5", linewidth=0.8)
    ax.set_axisbelow(True)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)


def stage_breakdown(table, out, load, phase="shake"):
    """Stacked bars: per frame, the physics stages and the rest of the frame, per condition."""
    part = table[(table["load"] == load) & (table["phase"] == phase)]
    conditions = conditions_in(part)
    fig, ax = plt.subplots(figsize=(9, 4.8))
    bottom = [0.0] * len(conditions)
    for column, label, color in STAGES:
        values = [part.loc[part["condition"] == c, column].iloc[0] if column in part else 0.0 for c in conditions]
        ax.bar(range(len(conditions)), values, 0.6, bottom=bottom, label=label, color=color,
               edgecolor="white", linewidth=1)
        bottom = [b + v for b, v in zip(bottom, values)]
    frame = [part.loc[part["condition"] == c, "frameMs"].iloc[0] for c in conditions]
    rest = [max(f - b, 0.0) for f, b in zip(frame, bottom)]
    ax.bar(range(len(conditions)), rest, 0.6, bottom=bottom, label="Rest of the frame", color="#dddddd",
           edgecolor="white", linewidth=1)
    for i, f in enumerate(frame):
        ax.text(i, f, f"{f:.0f} ms", ha="center", va="bottom", fontsize=9)
    ax.set_xticks(range(len(conditions)), conditions)
    style(ax, f"Profiler breakdown of a frame during the {phase} ({load} buildings)", "ms per frame")
    ax.legend(frameon=False, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / f"profiler_stages_{phase}_{load}.png", dpi=150)
    plt.close(fig)


def per_step_vs_load(table, out, condition="Baseline", phase="shake"):
    """Cost of one physics step, split by stage, against the number of buildings, with the
    fixed timestep: once one step costs more real time than the game time it simulates, the
    player loop can never catch up (spiral of death)."""
    part = table[(table["condition"] == condition) & (table["phase"] == phase)].sort_values("load")
    loads = list(part["load"])
    x = range(len(loads))
    fig, ax = plt.subplots(figsize=(8, 4.5))
    bottom = [0.0] * len(loads)
    for column, label, color in STAGES[:3]:
        per_step = list(part[column.replace("[ms]", "[ms/step]")])
        ax.bar(x, per_step, 0.6, bottom=bottom, label=label, color=color, edgecolor="white", linewidth=1)
        bottom = [b + v for b, v in zip(bottom, per_step)]
    for i, total in enumerate(bottom):
        ax.text(i, total, f"{total:.1f} ms", ha="center", va="bottom", fontsize=9)
    ax.axhline(FIXED_STEP_MS, color="#d03b3b", linewidth=1.2, linestyle="--")
    ax.text(len(loads) - 0.5, FIXED_STEP_MS, " fixed timestep\n 20 ms", va="center", fontsize=9, color="#d03b3b")
    ax.set_xticks(list(x), loads)
    style(ax, f"Real time to compute one 20 ms physics step ({condition}, {phase})", "ms per physics step",
          "Buildings")
    ax.legend(frameon=False, fontsize=9, loc="upper left")
    fig.tight_layout()
    fig.savefig(out / f"profiler_per_step_{condition}.png", dpi=150)
    plt.close(fig)


def counters_timeline(frames, out, load, conditions=("Baseline", "All")):
    present = [c for c in COUNTERS if c in frames]
    titles = {"intactJoints": "Intact joints", "awakeBodies": "Awake bodies",
              "Narrowphase Touches": "Narrowphase touches (contact pairs, Profiler counter)"}
    fig, axes = plt.subplots(len(present), 1, figsize=(9, 2.3 * len(present)), sharex=True)
    for ax, counter in zip(axes, present):
        for condition in conditions:
            run = frames[(frames["load"] == load) & (frames["condition"] == condition)]
            values = run[counter].rolling(SMOOTH[counter], center=True, min_periods=1).median()                 if counter in SMOOTH else run[counter]
            ax.plot(run["time"], values, label=condition, color=COLORS.get(condition), linewidth=1.5)
        style(ax, titles.get(counter, counter), "")
    axes[0].legend(frameon=False, fontsize=9)
    axes[-1].set_xlabel("Time (s)")
    fig.suptitle(f"Bodies, contacts and joints over one run ({load} buildings)", x=0.01, ha="left", fontsize=12)
    fig.tight_layout()
    fig.savefig(out / f"profiler_counters_{load}.png", dpi=150)
    plt.close(fig)


def sweep_per_step(table, out, load, phase="shake"):
    """Profiler view of the parameter sweep: the real time of one physics step, split into
    its stages, for every level of every parameter. Together with the steps per frame
    (analyze.py) this shows whether a parameter changes the cost of a step or the number of
    steps."""
    part = table[(table["load"] == load) & (table["phase"] == phase)].set_index("condition")
    fig, ax = plt.subplots(figsize=(13, 5))
    x, labels, centers, position = [], [], [], 0.0
    bottoms = {}
    for parameter, levels in SWEEPS.items():
        start = position
        for condition, value in levels:
            if condition in part.index:
                x.append(position)
                labels.append(value + ("*" if condition == "Baseline" else ""))
                bottoms[position] = (condition, 0.0)
            position += 1
        centers.append(((start + position - 1) / 2, parameter))
        position += 0.8  # gap between parameters
    for column, label, color in STAGES[:3]:
        per_step = column.replace("[ms]", "[ms/step]")
        values = [part.loc[bottoms[p][0], per_step] for p in x]
        ax.bar(x, values, 0.8, bottom=[bottoms[p][1] for p in x], label=label, color=color,
               edgecolor="white", linewidth=1)
        bottoms = {p: (bottoms[p][0], bottoms[p][1] + v) for p, v in zip(x, values)}
    for p in x:
        ax.text(p, bottoms[p][1], f"{bottoms[p][1]:.0f}", ha="center", va="bottom", fontsize=8)
    ax.set_xticks(x, labels, fontsize=8.5)
    for center, parameter in centers:
        ax.text(center, -0.11, parameter.replace(" (", "\n("), transform=ax.get_xaxis_transform(),
                ha="center", va="top", fontsize=9.5)
    style(ax, f"Real time of one physics step per parameter level ({load} buildings, {phase}; * = project value)",
          "ms per physics step")
    ax.set_ylim(0, max(b for _, b in bottoms.values()) * 1.25)  # room for the legend
    ax.legend(frameon=False, fontsize=9, loc="upper center", ncol=3)
    fig.tight_layout()
    fig.savefig(out / f"profiler_sweep_per_step_{load}.png", dpi=150)
    plt.close(fig)


def memory_vs_load(table, out, phase="after"):
    present = [c for c in MEMORY if c in table]
    fig, ax = plt.subplots(figsize=(8, 4.5))
    for condition in conditions_in(table):
        part = table[(table["condition"] == condition) & (table["phase"] == phase)].sort_values("load")
        ax.plot(part["load"], part[present[0]], label=condition, color=COLORS.get(condition), linewidth=2,
                marker="o")
    ax.set_xticks(sorted(table["load"].unique()))
    style(ax, f"{present[0].replace(' [MB]', '')} after the shake", "MB", "Buildings")
    ax.legend(frameon=False, ncol=3, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / "memory_vs_load.png", dpi=150)
    plt.close(fig)


if __name__ == "__main__":
    folder = Path(sys.argv[1])
    out_dir = Path(sys.argv[2]) if len(sys.argv) > 2 else folder / "analysis"
    out_dir.mkdir(parents=True, exist_ok=True)

    frames = load(folder)
    table = summarise(frames)
    table.to_csv(out_dir / "profile_summary.csv", index=False, float_format="%.4f")

    biggest = int(table["load"].max())
    stage_breakdown(table, out_dir, biggest, "shake")
    stage_breakdown(table, out_dir, biggest, "after")
    per_step_vs_load(table, out_dir, "Baseline")
    counters_timeline(frames, out_dir, biggest)
    memory_vs_load(table, out_dir)
    if SWEEP_CONDITIONS & set(table["condition"]):
        for load in sorted(table.loc[table["condition"].isin(SWEEP_CONDITIONS), "load"].unique()):
            sweep_per_step(table, out_dir, int(load))

    shake = table[table["phase"] == "shake"]
    columns = ["load", "condition", "frameMs", "physicsSteps"] + [c for c, _, _ in STAGES] + \
              [c.replace("[ms]", "[ms/step]") for c, _, _ in STAGES[:3]] + MEMORY[:1]
    print(shake[[c for c in columns if c in shake]].to_string(index=False, float_format=lambda v: f"{v:.2f}"))
    print(f"\nWritten to {out_dir}")
