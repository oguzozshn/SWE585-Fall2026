# /// script
# requires-python = ">=3.10"
# dependencies = ["pandas", "matplotlib"]
# ///
"""Summarises the experiment CSVs and draws the charts for the presentation and report.

Usage:  uv run analyze.py <results folder> [output folder]

Expected file names: Load_120_WakeOnDemand_run3.csv (M3) or Load_120_run3.csv (M2, read
as condition "Baseline"). Each run is first averaged per phase; the table then reports the
median, minimum and maximum of those run averages. The median is used because the runs
drift during a session (the machine heats up, so later runs are slower): one outlying run
moves the mean but not the median. Error bars in the charts show the range (minimum to
maximum) of the runs.
"""
import re
import sys
from pathlib import Path

import matplotlib
import matplotlib.pyplot as plt
import pandas as pd

matplotlib.use("Agg")

WARMUP_SECONDS = 1.0  # the first second holds the scene-load hitch
NAME = re.compile(r"^Load_(?P<load>\d+)(?:_(?P<condition>[A-Za-z0-9]+))?_run(?P<run>\d+)\.csv$")
PHASES = ["intact", "shake", "after"]
ORDER = ["Baseline", "Settings", "WakeOnDemand", "DebrisFreezer", "BudgetGovernor", "All"]
COLORS = {"Baseline": "#8a8a8a", "Settings": "#257de0", "WakeOnDemand": "#f47230",
          "DebrisFreezer": "#00b894", "BudgetGovernor": "#f2a600", "All": "#ee7fac"}
METRICS = ["frameMs", "cpuMs", "gpuMs", "physicsMs", "otherMs", "physicsSteps", "awakeBodies"]


def load_runs(folder: Path) -> pd.DataFrame:
    rows = []
    for path in sorted(folder.glob("*.csv")):
        match = NAME.match(path.name)
        if not match:
            continue
        data = pd.read_csv(path)
        data = data[data["time"] >= WARMUP_SECONDS].copy()
        # 0 means the GPU time was not available for that frame; a few frames report a
        # corrupt value of billions of ms, which no real frame can take.
        data.loc[(data["gpuMs"] <= 0) | (data["gpuMs"] > 1000), "gpuMs"] = float("nan")
        # Frame time outside the Physics.Simulate marker (rendering, scripts and the
        # per-step engine work around the simulation).
        data["otherMs"] = data["frameMs"] - data["physicsMs"]
        data["load"] = int(match["load"])
        data["condition"] = match["condition"] or "Baseline"
        data["run"] = int(match["run"])
        rows.append(data)
    if not rows:
        sys.exit(f"No Load_*.csv files in {folder}")
    return pd.concat(rows, ignore_index=True)


def per_run(frames: pd.DataFrame) -> pd.DataFrame:
    keys = ["load", "condition", "run", "phase"]
    runs = frames.groupby(keys)[METRICS].mean()
    runs["p95FrameMs"] = frames.groupby(keys)["frameMs"].quantile(0.95)
    # FPS from the mean frame time (averaging per-frame FPS would overweight fast frames).
    runs["fps"] = 1000.0 / runs["frameMs"]
    return runs.reset_index()


def summarise(runs: pd.DataFrame) -> pd.DataFrame:
    table = runs.drop(columns="run").groupby(["load", "condition", "phase"]).agg(["median", "min", "max"])
    table.columns = [f"{metric}_{stat}" for metric, stat in table.columns]
    table["runs"] = runs.groupby(["load", "condition", "phase"]).size()
    return table.reset_index()


def joints_per_run(frames: pd.DataFrame) -> pd.DataFrame:
    """Intact joints when the shake starts and at the end of the run (collapse result)."""
    rows = []
    for (load, condition, run), d in frames.groupby(["load", "condition", "run"]):
        shake = d[d["phase"] == "shake"]
        rows.append({"load": load, "condition": condition, "run": run,
                     "jointsAtShake": shake["intactJoints"].iloc[0] if len(shake) else float("nan"),
                     "jointsAtEnd": d["intactJoints"].iloc[-1]})
    joints = pd.DataFrame(rows)
    table = joints.drop(columns="run").groupby(["load", "condition"]).agg(["median", "min", "max"])
    table.columns = [f"{metric}_{stat}" for metric, stat in table.columns]
    return table.reset_index()


def spread(rows: pd.DataFrame, metric: str) -> list[list[float]]:
    """Asymmetric error bar from the median to the slowest and fastest run."""
    median = rows[f"{metric}_median"]
    return [list(median - rows[f"{metric}_min"]), list(rows[f"{metric}_max"] - median)]


def conditions_in(table: pd.DataFrame) -> list[str]:
    present = set(table["condition"])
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


def fps_vs_load(table, out):
    shake = table[table["phase"] == "shake"]
    fig, ax = plt.subplots(figsize=(8, 4.5))
    for condition in conditions_in(table):
        part = shake[shake["condition"] == condition].sort_values("load")
        ax.errorbar(part["load"], part["fps_median"], yerr=spread(part, "fps"), label=condition,
                    color=COLORS.get(condition), linewidth=2, marker="o", markersize=6, capsize=3)
    ax.axhline(30, color="#555555", linewidth=1, linestyle="--")
    ax.text(ax.get_xlim()[1], 30, " 30 FPS", va="center", fontsize=9, color="#555555")
    # Log scale: FPS spans 4 to 650, and the differences that matter are at high load.
    ax.set_yscale("log")
    ax.set_xticks(sorted(shake["load"].unique()))
    style(ax, "FPS during the shake vs number of buildings", "FPS (median of runs, log)", "Buildings")
    ax.legend(frameon=False, ncol=3, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / "fps_vs_load_shake.png", dpi=150)
    plt.close(fig)


def grouped_bars(table, out, load, columns, labels, title, ylabel, filename, phase=None):
    part = table[table["load"] == load]
    if phase:
        part = part[part["phase"] == phase]
    conditions = conditions_in(part)
    groups = PHASES if phase is None else labels
    width = 0.8 / len(conditions)
    fig, ax = plt.subplots(figsize=(9, 4.5))
    for i, condition in enumerate(conditions):
        rows = part[part["condition"] == condition]
        if phase is None:
            ordered = rows.set_index("phase").reindex(PHASES).reset_index()
            values = list(ordered[f"{columns[0]}_median"])
            errors = spread(ordered, columns[0])
        else:
            values = [rows[f"{c}_median"].iloc[0] for c in columns]
            low = [rows[f"{c}_median"].iloc[0] - rows[f"{c}_min"].iloc[0] for c in columns]
            high = [rows[f"{c}_max"].iloc[0] - rows[f"{c}_median"].iloc[0] for c in columns]
            errors = [low, high]
        x = [g + (i - (len(conditions) - 1) / 2) * width for g in range(len(groups))]
        ax.bar(x, values, width * 0.9, yerr=errors, capsize=2, label=condition,
               color=COLORS.get(condition), edgecolor="white", linewidth=1)
    ax.set_xticks(range(len(groups)), groups)
    style(ax, title, ylabel)
    ax.legend(frameon=False, ncol=3, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / filename, dpi=150)
    plt.close(fig)


def steps_vs_load(table, out):
    shake = table[table["phase"] == "shake"]
    fig, ax = plt.subplots(figsize=(8, 4.5))
    for condition in conditions_in(table):
        part = shake[shake["condition"] == condition].sort_values("load")
        ax.errorbar(part["load"], part["physicsSteps_median"], yerr=spread(part, "physicsSteps"), label=condition,
                    color=COLORS.get(condition), linewidth=2, marker="o", markersize=6, capsize=3)
    ax.axhline(1, color="#555555", linewidth=1, linestyle="--")
    ax.text(ax.get_xlim()[1], 1, " 1 step", va="center", fontsize=9, color="#555555")
    ax.set_xticks(sorted(shake["load"].unique()))
    style(ax, "Physics steps per frame during the shake (spiral of death)", "Steps per frame (median of runs)", "Buildings")
    ax.legend(frameon=False, ncol=3, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / "steps_vs_load_shake.png", dpi=150)
    plt.close(fig)


def fps_by_phase(table, out, load):
    grouped_bars(table, out, load, ["fps"], None, f"FPS per phase ({load} buildings)",
                 "FPS (median of runs)", f"fps_by_phase_{load}.png")


def frame_breakdown(table, out, load):
    """Stacked bars: Physics.Simulate time and the rest of the frame, shake phase."""
    part = table[(table["load"] == load) & (table["phase"] == "shake")]
    conditions = conditions_in(part)
    physics = [part.loc[part["condition"] == c, "physicsMs_median"].iloc[0] for c in conditions]
    other = [part.loc[part["condition"] == c, "otherMs_median"].iloc[0] for c in conditions]
    fig, ax = plt.subplots(figsize=(9, 4.5))
    x = range(len(conditions))
    ax.bar(x, physics, 0.6, label="Physics.Simulate", color="#257de0", edgecolor="white", linewidth=2)
    ax.bar(x, other, 0.6, bottom=physics, label="Rest of the frame", color="#b6d5f8",
           edgecolor="white", linewidth=2)
    for i, (p, o) in enumerate(zip(physics, other)):
        ax.text(i, p + o, f"{p + o:.0f} ms", ha="center", va="bottom", fontsize=9)
    ax.set_xticks(list(x), conditions)
    style(ax, f"Where the frame time goes during the shake ({load} buildings)", "ms per frame (median of runs)")
    ax.legend(frameon=False, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / f"frame_breakdown_shake_{load}.png", dpi=150)
    plt.close(fig)


def joints_chart(joints, out, load):
    part = joints[joints["load"] == load]
    conditions = conditions_in(part)
    at_shake = [part.loc[part["condition"] == c, "jointsAtShake_median"].iloc[0] for c in conditions]
    at_end = [part.loc[part["condition"] == c, "jointsAtEnd_median"].iloc[0] for c in conditions]
    fig, ax = plt.subplots(figsize=(9, 4.5))
    x = list(range(len(conditions)))
    ax.bar([i - 0.2 for i in x], at_shake, 0.38, label="When the shake starts", color="#8a8a8a",
           edgecolor="white", linewidth=1)
    ax.bar([i + 0.2 for i in x], at_end, 0.38, label="At the end of the run", color="#257de0",
           edgecolor="white", linewidth=1)
    ax.set_xticks(x, conditions)
    style(ax, f"Intact joints ({load} buildings): how much the buildings collapse", "Intact joints (median of runs)")
    ax.legend(frameon=False, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / f"joints_{load}.png", dpi=150)
    plt.close(fig)


def timeline(frames, load, out):
    fig, ax = plt.subplots(figsize=(9, 4.5))
    part = frames[(frames["load"] == load) & (frames["run"] == 1)]
    for condition in conditions_in(part):
        run = part[part["condition"] == condition]
        ax.plot(run["time"], run["frameMs"], label=condition, color=COLORS.get(condition), linewidth=1.5)
    ax.set_yscale("log")
    style(ax, f"Frame time over one run ({load} buildings, run 1)", "Frame time (ms, log)", "Time (s)")
    ax.legend(frameon=False, ncol=3, fontsize=9)
    fig.tight_layout()
    fig.savefig(out / f"timeline_{load}.png", dpi=150)
    plt.close(fig)


if __name__ == "__main__":
    results = Path(sys.argv[1])
    out_dir = Path(sys.argv[2]) if len(sys.argv) > 2 else results / "analysis"
    out_dir.mkdir(parents=True, exist_ok=True)

    frames = load_runs(results)
    runs = per_run(frames)
    table = summarise(runs)
    table.to_csv(out_dir / "summary.csv", index=False, float_format="%.3f")

    biggest = int(table["load"].max())
    fps_vs_load(table, out_dir)
    grouped_bars(table, out_dir, biggest, ["physicsMs"], None,
                 f"Physics time per phase ({biggest} buildings)", "Physics.Simulate (ms per frame)",
                 f"physics_by_phase_{biggest}.png")
    grouped_bars(table, out_dir, biggest, ["cpuMs", "gpuMs"], ["CPU frame time", "GPU frame time"],
                 f"CPU and GPU time during the shake ({biggest} buildings)", "ms per frame",
                 f"cpu_gpu_shake_{biggest}.png", phase="shake")
    timeline(frames, biggest, out_dir)
    steps_vs_load(table, out_dir)
    fps_by_phase(table, out_dir, biggest)
    frame_breakdown(table, out_dir, biggest)
    joints = joints_per_run(frames)
    joints.to_csv(out_dir / "joints.csv", index=False, float_format="%.1f")
    joints_chart(joints, out_dir, biggest)

    shake = table[table["phase"] == "shake"]
    print(shake[["load", "condition", "fps_median", "fps_min", "fps_max", "physicsMs_median",
                 "physicsSteps_median", "runs"]]
          .to_string(index=False, float_format=lambda v: f"{v:.1f}"))
    print(f"\nWritten to {out_dir}")
