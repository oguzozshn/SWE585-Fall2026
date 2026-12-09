"""Baseline-versus-optimization charts and tables for the presentation.

For every optimization condition this writes one chart with FPS against the number of
buildings, one panel per phase, with the Baseline as reference, and writes tables.md: a
Markdown table of every logged metric at the given load, Baseline -> condition, per phase.

Usage: uv run --with pandas --with matplotlib Analysis/presentation_charts.py Analysis/out Analysis/out/presentation
"""
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import pandas as pd

CONDITIONS = ["Settings", "WakeOnDemand", "DebrisFreezer", "BudgetGovernor", "All"]
PHASES = [("intact", "Intact (2 s)"), ("shake", "Shake (15 s)"), ("after", "After (10 s)")]
BASELINE_COLOR = "#8A8F98"
SOLUTION_COLOR = "#B5400B"
INK = "#14213D"
MUTED = "#4A5568"
GRID = "#E3E1DA"
TABLE_LOAD = 120

# (column prefix in summary.csv, label, number format)
METRICS = [
    ("fps", "FPS", "{:.1f}"),
    ("frameMs", "Frame time (ms)", "{:.1f}"),
    ("p95FrameMs", "95th percentile frame time (ms)", "{:.1f}"),
    ("cpuMs", "CPU frame time (ms)", "{:.1f}"),
    ("gpuMs", "GPU frame time (ms)", "{:.1f}"),
    ("physicsMs", "Physics.Simulate (ms per frame)", "{:.1f}"),
    ("physicsSteps", "Physics steps per frame", "{:.2f}"),
    ("awakeBodies", "Awake bodies", "{:,.0f}"),
    ("memoryMB", "Total Used Memory (MB)", "{:,.0f}"),
]


def number(value: float, fmt: str) -> str:
    text = fmt.format(value)
    # Keep large FPS values short: 680.1 -> 680.
    if fmt == "{:.1f}" and value >= 100:
        text = f"{value:.0f}"
    return text.replace(",", " ")


def errors(rows: pd.DataFrame) -> list[list[float]]:
    return [
        (rows["fps_median"] - rows["fps_min"]).tolist(),
        (rows["fps_max"] - rows["fps_median"]).tolist(),
    ]


def fps_chart(summary: pd.DataFrame, condition: str, out: Path, narrow: bool = False) -> None:
    """Writes fps_<condition>.png; narrow=True writes a taller fps_<condition>_slide.png
    that fits next to the metric table on a slide."""
    loads = sorted(summary["load"].unique())
    x = list(range(len(loads)))
    scale = 1.25 if narrow else 1.0
    fig, axes = plt.subplots(1, 3, figsize=(8.2, 6.6) if narrow else (16, 6.2), sharey=True)
    for ax, (phase, title) in zip(axes, PHASES):
        lasts = {}
        for name, color, style, width in [
            ("Baseline", BASELINE_COLOR, "--", 2),
            (condition, SOLUTION_COLOR, "-", 2.5),
        ]:
            rows = summary[(summary["condition"] == name) & (summary["phase"] == phase)].sort_values("load")
            ax.errorbar(x, rows["fps_median"], yerr=errors(rows), color=color, linestyle=style,
                        linewidth=width, marker="o", markersize=8, capsize=4, label=name,
                        markeredgecolor="white", markeredgewidth=1.5)
            lasts[name] = rows["fps_median"].iloc[-1]
        # Direct labels on the last points; pushed apart when the two values are close.
        base, value = lasts["Baseline"], lasts[condition]
        close = max(base, value) / min(base, value) < 1.6
        for name, last in lasts.items():
            higher = last > value if name == "Baseline" else last >= base
            offset = (9 if higher else -9) if close else 0
            ax.annotate(f"{last:.1f}" if last < 100 else f"{last:.0f}", (x[-1], last),
                        textcoords="offset points", xytext=(10, offset), va="center",
                        fontsize=13 * scale, color=INK, fontweight="bold" if name != "Baseline" else "normal")
        ax.axhline(30, color=MUTED, linewidth=1, linestyle=":")
        ax.set_yscale("log")
        ax.set_yticks([1, 2, 5, 10, 20, 30, 50, 100, 200, 500, 1000])
        ax.get_yaxis().set_major_formatter(matplotlib.ticker.ScalarFormatter())
        ax.yaxis.set_minor_locator(matplotlib.ticker.NullLocator())
        ax.set_ylim(1, 1200)
        ax.set_xticks(x, [str(load) for load in loads])
        ax.set_xlim(-0.3, len(loads) + (0.9 if narrow else -0.3))
        ax.set_title(title.split(" (")[0] if narrow else title, fontsize=16 * scale, color=INK, loc="left")
        ax.set_xlabel("Buildings", fontsize=13 * scale, color=MUTED)
        ax.grid(axis="y", color=GRID, linewidth=0.8)
        ax.tick_params(colors=MUTED, labelsize=12 * scale)
        if narrow:
            ax.tick_params(axis="x", labelsize=9 * scale)
        for side in ("top", "right"):
            ax.spines[side].set_visible(False)
        for side in ("left", "bottom"):
            ax.spines[side].set_color(GRID)
    axes[0].set_ylabel("FPS (log scale)", fontsize=13 * scale, color=MUTED)
    if narrow:
        # Left end of the line: the right end holds the direct labels.
        axes[0].text(-0.2, 30, "30 FPS", fontsize=11 * scale, color=MUTED, va="bottom", ha="left")
    else:
        axes[0].text(len(loads) - 0.35, 30, "30 FPS", fontsize=11, color=MUTED, va="bottom", ha="right")
    if narrow:
        fig.legend(*axes[0].get_legend_handles_labels(), loc="lower center", ncol=2, frameon=False,
                   fontsize=13 * scale)
        fig.tight_layout(rect=(0, 0.07, 1, 1), w_pad=0.4)
    else:
        axes[0].legend(loc="lower left", frameon=False, fontsize=13)
        fig.tight_layout()
    name = f"fps_{condition}_slide.png" if narrow else f"fps_{condition}.png"
    fig.savefig(out / name, dpi=150, facecolor="#FDFDFB")
    plt.close(fig)


def baseline_chart(summary: pd.DataFrame, out: Path) -> None:
    """Writes fps_Baseline_shake.png: Baseline FPS during the shake against the number of buildings."""
    rows = summary[(summary["condition"] == "Baseline") & (summary["phase"] == "shake")].sort_values("load")
    x = list(range(len(rows)))
    fig, ax = plt.subplots(figsize=(9, 5.6))
    ax.errorbar(x, rows["fps_median"], yerr=errors(rows), color=INK, linewidth=2.5, marker="o", markersize=9,
                capsize=4, markeredgecolor="white", markeredgewidth=1.5)
    for i, value in zip(x, rows["fps_median"]):
        last = i == x[-1]
        ax.annotate(f"{value:.1f}" if value < 100 else f"{value:.0f}", (i, value), textcoords="offset points",
                    xytext=(12, 0) if last else (0, 14), ha="left" if last else "center", va="center" if last else "bottom",
                    fontsize=16, color=SOLUTION_COLOR if last else INK, fontweight="bold")
    ax.axhline(30, color=MUTED, linewidth=1, linestyle=":")
    ax.text(-0.2, 30, "30 FPS", fontsize=13, color=MUTED, va="bottom", ha="left")
    ax.set_yscale("log")
    ax.set_yticks([1, 2, 5, 10, 20, 30, 50, 100, 200, 500, 1000])
    ax.get_yaxis().set_major_formatter(matplotlib.ticker.ScalarFormatter())
    ax.yaxis.set_minor_locator(matplotlib.ticker.NullLocator())
    ax.set_ylim(1, 1200)
    ax.set_xticks(x, [str(load) for load in rows["load"]])
    ax.set_xlim(-0.3, len(x) - 0.4)
    ax.set_xlabel("Buildings", fontsize=15, color=MUTED)
    ax.set_ylabel("FPS during the shake (log scale)", fontsize=15, color=MUTED)
    ax.grid(axis="y", color=GRID, linewidth=0.8)
    ax.tick_params(colors=MUTED, labelsize=14)
    for side in ("top", "right"):
        ax.spines[side].set_visible(False)
    for side in ("left", "bottom"):
        ax.spines[side].set_color(GRID)
    fig.tight_layout()
    fig.savefig(out / "fps_Baseline_shake.png", dpi=150, facecolor="#FDFDFB")
    plt.close(fig)


def metric_table(summary: pd.DataFrame, joints: pd.DataFrame, condition: str, load: int) -> str:
    lines = [f"| {load} buildings | Intact | Shake | After |", "|---|---|---|---|"]
    rows = summary[summary["load"] == load]
    for prefix, label, fmt in METRICS:
        cells = []
        for phase, _ in PHASES:
            base = rows[(rows["condition"] == "Baseline") & (rows["phase"] == phase)][f"{prefix}_median"].iloc[0]
            value = rows[(rows["condition"] == condition) & (rows["phase"] == phase)][f"{prefix}_median"].iloc[0]
            cells.append(f"{number(base, fmt)} → {number(value, fmt)}")
        lines.append(f"| {label} | " + " | ".join(cells) + " |")
    j = joints[joints["load"] == load].set_index("condition")
    at_shake = f"{j.loc['Baseline', 'jointsAtShake_median']:,.0f} → {j.loc[condition, 'jointsAtShake_median']:,.0f}"
    at_end = f"{j.loc['Baseline', 'jointsAtEnd_median']:,.0f} → {j.loc[condition, 'jointsAtEnd_median']:,.0f}"
    lines.append(f"| Intact joints (shake start / end) | | {at_shake.replace(',', ' ')} | {at_end.replace(',', ' ')} |")
    return "\n".join(lines)


def main() -> None:
    source = Path(sys.argv[1])
    out = Path(sys.argv[2])
    out.mkdir(parents=True, exist_ok=True)
    summary = pd.read_csv(source / "summary.csv")
    joints = pd.read_csv(source / "joints.csv")
    baseline_chart(summary, out)
    tables = []
    for condition in CONDITIONS:
        fps_chart(summary, condition, out)
        fps_chart(summary, condition, out, narrow=True)
        tables.append(f"### {condition}\n\n{metric_table(summary, joints, condition, TABLE_LOAD)}\n")
    (out / "tables.md").write_text("\n".join(tables), encoding="utf-8")


if __name__ == "__main__":
    main()
