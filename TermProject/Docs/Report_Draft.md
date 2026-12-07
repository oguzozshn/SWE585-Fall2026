# Real-Time Earthquake Collapse in Unity: Measuring and Reducing the Physics Cost

**SWE 585 Term Project — Option A: Single Challenge**

Oguz Ozsahin · Unity 6.3 (6000.3.25f1), URP, built-in 3D physics (PhysX) · Draft of 7 December 2026

---

## Abstract

A building that collapses in real time turns one static object into hundreds of rigid bodies held together by breakable joints. This project builds a controlled Unity scene in which 4 to 120 frame buildings stand on a kinematic ground, are shaken by an identical earthquake, and collapse. A per-frame logger, the Profiler API and the Unity frame timing API measure frame, CPU, GPU and physics time, physics steps per frame, awake bodies, intact joints, profiler markers and memory in a standalone development build (5 load levels × 6 conditions × 5 runs = 150 runs, plus one profiling pass).

The cost of one 20 ms physics step grows roughly linearly with the number of buildings, from 0.8 ms (4 buildings) to 14.4 ms (80) and 23.1 ms (120). As soon as one step costs more real time than the 20 ms it simulates, Unity's fixed-timestep loop can no longer catch up (the "spiral of death"): steps per frame jump from 0.6 to 10, and FPS during the shake falls from 78 to 4.3. The challenge is CPU-bound: GPU time stays below 5 ms.

Four optimizations were implemented as switchable components: cheaper physics settings, wake on demand, debris freeze and a physics budget governor. Each one helps the phase it targets (intact FPS 71 → 191, after-shake FPS 14 → 154, shake FPS 4.3 → 31.5), and only their combination is good in every phase (212 / 28.5 / 57 FPS). The settings and the governor buy their speed partly with fidelity: the buildings collapse less.

---

## 1. Introduction and rationale

### 1.1 The challenge

Destruction is one of the most visible features a game can offer, but a building that fully collapses under simulation is rare. When a building breaks, every fragment becomes a rigid body, every connection a constraint the solver must satisfy, and every fragment lying in the pile a source of new contact pairs. The load is not steady: frame time is low while the building stands and spikes exactly when the player is watching.

Unity runs physics in fixed steps (0.02 s by default). If one frame takes longer than one step, the engine runs several steps in the next frame to catch up. If a single step costs more real time than the game time it simulates, every catch-up makes the next frame longer still. Unity's manual calls this the "spiral of doom" and caps it with the Maximum Allowed Timestep [7]; Fiedler's classic article describes the same "spiral of death" for any fixed-timestep loop [11]. Used carelessly, real-time collapse therefore turns a CPU budget problem into a frame-rate collapse.

### 1.2 Case analysis: how games handle it

| Case | What they do | What it shows |
|---|---|---|
| Red Faction: Guerrilla, GDC 2009 [1] | Stress-based structural collapse; large buildings with few supports must fall | Stress models make destruction believable but cause instability and "self-destruction" that the team had to fight constantly — the same at-rest joint loss we observe (Section 6.1) |
| Star Wars: The Force Unleashed [2] | Real-time FEM deformation and fracture on console | Fracture must be fast and robust to any player input; implementation tricks matter as much as the model |
| NVIDIA research, SIGGRAPH 2013 [3] | Pre-fractured pieces, local fracture patterns | Pre-fracturing is the standard real-time approach — the approach of our buildings, which are pre-split into jointed elements |
| Teardown [4] | Custom voxel engine; separated pieces become new bodies | No structural stability model: buildings can hang on one voxel. Fidelity is traded for speed |
| The Finals [5] | Destruction simulated on the server, structural "strain" + debris physics | The cost is high enough to move it off the player's machine; maps are kept small |
| Battlefield 6 [6] | Engine work so destruction runs on all platforms | Destruction treated as a balance of fidelity, performance and gameplay |
| Unity forum: building of ~150 fragments [12] | 20–30 FPS on Android because bodies never slept; one hit woke the whole building | Awake bodies drive the cost; one impact wakes a whole jointed structure |
| Unity forum: spiral after an update [13] | Stutter when physics exceeds frame time up to the Maximum Allowed Timestep | The spiral is a problem developers meet in practice |

Engine documentation lists the same counter-measures we test: sleeping bodies ("can drastically reduce CPU load" [8, 9]), a lower Maximum Allowed Timestep [7], fewer solver iterations and simpler scenes after a spike ("well of despair") [10], and fewer joints and bodies [14]. Phase I also cited a Unity developer whose mobile game with collapsing apartment blocks lagged so badly that they replaced PhysX with a custom voxel engine and still reached only about 30 FPS at full CPU load *[link to be added]*.

### 1.3 Goal

Measure, in a controlled and repeatable Unity scene, how the cost of real-time collapse grows with the number of buildings, find where it breaks, show where the time goes using the Profiler, and test how far four in-engine optimizations reduce it without leaving Unity's built-in physics.

---

## 2. Scene and experiment design

### 2.1 Buildings

*[Figure to add: screenshot of the 120-building scene before and during the shake.]*

Each building is a frame of pre-split elements connected by breakable `FixedJoint`s. One story has 13 rigid bodies — 4 columns (4 kg), 4 beams (3 kg), 1 floor slab (6 kg) and 4 infill walls (3 kg), 46 kg in total. Four building types differ in height: Low3, Low5, Low7 and Low10 stories. Every building is jointed to the ground with 4 column joints.

| Joint | Break force |
|---|---|
| Column–column (vertical continuity) | 1 000 N |
| Beam and slab connections | 300–600 N |
| Wall connections | 90–120 N |

The weak walls fail first and the columns last, so a building loses its infill, then its floors, then falls. Jointed pairs do not collide with each other (`enableCollision = false`). Elements are placed with a 2 cm gap: without it, floating-point overlap makes PhysX push bodies apart on the first step, and non-jointed neighbours inside the 1 cm contact offset would create contact pairs while standing.

### 2.2 Earthquake and phases

The ground is a kinematic Rigidbody moved along a fixed sine wave: x axis, 0.5 m amplitude, 3 Hz, 15 s. It is identical in every run. Each run has three phases, measured in game time:

1. **Intact** — 2 s standing before the shake;
2. **Shake** — 15 s;
3. **After** — 10 s of settling debris.

### 2.3 Parameters

| Type | Parameter | Values |
|---|---|---|
| Independent | Load (number of buildings) | 4, 20, 40, 80, 120 (1, 5, 10, 20, 30 of each type) |
| Independent | Optimization condition | Baseline, Settings, WakeOnDemand, DebrisFreezer, BudgetGovernor, All |
| Fixed | Shake | 0.5 m, 3 Hz, 15 s |
| Fixed | Building models and break forces | Section 2.1 |
| Fixed | Project physics | fixed timestep 0.02 s, Maximum Allowed Timestep 0.333 s, 6 solver iterations, sleep threshold 0.005 |
| Fixed | Display | 1920×1080 windowed, VSync off |

At 120 buildings the scene has 9 750 rigid bodies and 23 520 joints. Break force, solver iterations and shake strength were kept fixed. They change *whether* buildings collapse, not *how much it costs to simulate a collapse*, and sweeping them would multiply the run count. Solver iterations and timestep do appear as part of the `Settings` condition.

### 2.4 Adding objects

Load scenes are generated, not hand-edited. The editor command **Tools ▸ Earthquake ▸ Build Load Scenes** (`LoadSceneBuilder`) opens the base scene, places N buildings of each type through the `FrameBuildingSpawner` generator, sets the runner and saves `Load_004` … `Load_120` into the build list. A new load level is one number in an array. **Build Measurement Player** (`MeasurementBuild`) always builds the same development player, from the menu or headless from the command line.

### 2.5 Automation

`ExperimentRunner` drives every run without input. It starts the logger, waits 2 s, starts the shake, waits for it to end plus 10 s, writes the CSV and reloads the scene. The order is scene → condition → run. `OptimizationSwitchboard` enables the components of the current condition after each reload and restores the project defaults, so conditions cannot leak into each other. One build therefore runs all 150 runs (about 70 minutes) and writes `Load_120_WakeOnDemand_run3.csv`-style files.

---

## 3. Optimizations

### 3.1 Options considered

| # | Option | Effort | Targets | Decision |
|---|---|---|---|---|
| 0 | Cheaper physics settings | minutes | every phase | implemented (`Settings`) |
| 1 | Wake on demand | ~1 h | intact | implemented (`WakeOnDemand`) |
| 2 | Debris freeze | 2–3 h | after | implemented (`DebrisFreezer`) |
| 3 | Physics budget governor | 3–4 h | shake | implemented (`BudgetGovernor`) |
| 4 | Joint sparsification | 3–4 h + prefab work | every phase | future work |
| 5 | Particle debris | ~1 day | shake, after (moves cost to the GPU) | future work |
| 6 | Chunk merging (clusters that split on break) | 2+ days, high risk | intact, early shake | future work |

Options 0–3 are cheap, each targets a different phase, and together they cover the whole run. Options 4–6 change the building model or need runtime re-jointing. Every optimization is a separate component, disabled by default and switched on by the switchboard, so all conditions run from the same build.

### 3.2 Implemented techniques

- **Settings (`PhysicsSettingsOverride`).** Changes four values:
    - fixed timestep 0.02 → 0.03 s, so fewer steps are needed per second;
    - Maximum Allowed Timestep 0.333 → 0.1 s, so at most about 3 catch-up steps run per frame;
    - solver iterations 6 → 4, which makes each step cheaper;
    - sleep threshold 0.005 → 0.05, so bodies fall asleep earlier.
- **Wake on demand (`WakeOnDemand`).** Puts every building to sleep at load and wakes them when the shake starts. A freshly loaded kinematic ground counts as awake for its first two steps and wakes every building jointed to it. Measured with a diagnostic probe (`SleepProbe`): all 1 625 bodies of `Load_020` were asleep after `Sleep()` and all awake again after one step. The component therefore repeats `Sleep()` until the ground itself sleeps.
- **Debris freeze (`DebrisFreezer`).** Runs only after the shake, because nothing on a moving ground is still. Every 0.2 s it checks each body. A body that stays below 0.1 m/s and 0.2 rad/s for 1 s becomes kinematic and leaves the simulation.
- **Budget governor (`PhysicsBudgetGovernor`).** Watches a smoothed frame time against a 33.3 ms (30 FPS) budget and steps through three levels:
    1. solver iterations 2;
    2. Maximum Allowed Timestep = 2 × fixed step;
    3. Maximum Allowed Timestep = 1 fixed step.

    It steps back down below 60 % of the budget, with a 0.5 s hold time. Phase I planned to freeze distant debris instead. That was dropped because debris frozen during the shake would hang in the air while the ground moves.

---

## 4. Measurement method

### 4.1 Tools and metrics

| Metric | Source | Why |
|---|---|---|
| Frame time, FPS | `Time.unscaledDeltaTime` | what the player sees |
| CPU and GPU frame time | `FrameTimingManager` | the brief asks for CPU/GPU usage |
| `Physics.Simulate` time | `ProfilerRecorder` on the Profiler marker | physics share of the frame |
| Physics steps per frame | `FixedUpdate` counter | shows the spiral of death directly |
| Awake bodies, intact joints | `StructureCounter` | simulation load, amount of collapse |
| All Physics-category markers, player-loop markers, physics counters, memory | `ProfilerRecorderHandle.GetAvailable` + `ProfilerRecorder` (profiling pass) | where the time goes |
| Binary Profiler captures (`.raw`) | `Profiler.logFile`, `enableBinaryLog` | inspection in the Profiler window |

`PhysicsMetricsLogger` keeps all rows in memory and writes once at the end of a run, so no disk I/O happens during measured frames. Every timing describes the previous completed frame, because profiler and frame-timing data are final only after a frame ends.

### 4.2 Profiler use

The Profiler was used in three ways:

1. **Live in the Editor.** Early on it showed that the expensive frames are `Physics.Simulate`.
2. **Through `ProfilerRecorder` in every measurement run.** This provides the `Physics.Simulate` column.
3. **In a scripted profiling pass.** Started with `TermProject.exe -profile`, it records every frame of one run per scene and condition (30 runs). Each frame has about 50 Physics-category markers, among them `Physics.RunSimulationStage`, `Physics.PublishResultsStage` and the PhysX internals `PxsContext.contactManagerDiscreteUpdate` and `PxsDynamics.parallelSolver`. It also records physics counters (contacts) and memory counters. Baseline and All at 80 and 120 buildings also wrote binary captures that the Profiler window can open.

The scripted pass turns the Profiler from a screenshot of one frame into numbers for every frame, scene and condition. The pass adds overhead, so it explains where the time goes, while FPS results come from the normal runs. Its frame times agree with them (120 buildings, Baseline shake: 233 ms vs 227 ms).

### 4.3 Protocol

- **Player.** Standalone development build. A release player does not record the `Physics.Simulate` marker: the first baseline had −1 in every row. Script debugging and the profiler connection are off, and every condition carries the same small overhead.
- **Machine.** Intel Core i7-13650HX (14 cores, 20 threads), NVIDIA GeForce RTX 5070 Laptop GPU, 24 GB RAM, Windows 11 Pro, "Best performance" power mode.
- **Conditions.** Unity Editor, Hub and other programs closed, OneDrive sync paused.
- **Repetitions.** 5 runs per cell. Collapse is not deterministic, so single runs differ.
- **Cleaning.** The first second of each run (scene-load hitch) is dropped. GPU times of 0 (not ready yet, about a quarter of frames) and above 1 000 ms are dropped. The latter occurred in 5 of 209 411 frames, a value near 2⁶⁴ ns consistent with an unsigned wrap-around of two GPU timestamps.
- **Aggregation.** Each run is averaged per phase. Tables and charts show the **median of the 5 runs**, and error bars show the range from the slowest to the fastest run. The median was chosen because runs drift during a session: the machine heats up and later runs are slower. At 120 buildings, Baseline shake physics took 152, 168, 181, 190 and 188 ms in runs 1–5, and one outlying run moves a mean but not a median.

---

## 5. Results

### 5.1 The baseline breaks at a cliff

![FPS vs load](../Analysis/out/fps_vs_load_shake.png)
*Figure 1. FPS during the shake vs number of buildings (median of 5 runs, log scale, range as error bars).*

| Buildings | 4 | 20 | 40 | 80 | 120 |
|---|---|---|---|---|---|
| Baseline FPS (shake) | 581 | 448 | 282 | 78 | **4.3** |
| `Physics.Simulate` ms per frame | 0.1 | 0.3 | 0.9 | 7.5 | 181 |
| Physics steps per frame | 0.09 | 0.11 | 0.18 | 0.64 | **10.4** |
| Intact joints at shake start | 643 | 3 213 | 6 413 | 12 894 | 19 279 |

From 4 to 80 buildings FPS falls smoothly. Between 80 and 120 it falls by a factor of 18, far below the 30 FPS line. The breaking point is the 120-building level. A release build earlier gave the same shape (774 / 552 / 341 / 79 / 5.6 FPS).

![Steps per frame](../Analysis/out/steps_vs_load_shake.png)
*Figure 2. Physics steps per frame during the shake. Baseline jumps to about 10 steps per frame at 120 buildings: the spiral of death.*

### 5.2 Why the cliff: one step costs more than it simulates

![Per-step cost](../Analysis/out/profile/profiler_per_step_Baseline.png)
*Figure 3. Real time to compute one 20 ms physics step (Baseline, shake), split by Profiler stage.*

The profiling pass measures the real time of one physics step:

| Buildings | 4 | 20 | 40 | 80 | 120 |
|---|---|---|---|---|---|
| ms per step | 0.8 | 3.0 | 6.4 | 14.4 | 23.1 |
| ms per step per building | 0.20 | 0.15 | 0.16 | 0.18 | 0.19 |

**Cost per step.** The cost per step grows about linearly with the load. Nothing explodes in the physics itself.

**The 20 ms line.** At 80 buildings a step (14.4 ms) still fits inside the 20 ms it simulates, so the loop keeps up with less than one step per frame. At 120 buildings a step needs 23.1 ms. Every frame then owes more game time than it can simulate, the next frame runs more catch-up steps, and the loop climbs until the Maximum Allowed Timestep stops it at about 10 steps per frame.

**Conclusion.** The cliff is the moment the per-step cost crosses the fixed timestep. This is the textbook condition of the spiral of death [7, 11], here shown with measured numbers.

**Amplification.** The spiral also amplifies small changes. Over the five Baseline runs at 120 buildings, one step became only 3 % slower (17.1 → 17.7 ms in `Physics.Simulate`), but steps per frame rose from 8.9 to 10.9 and frame time from 194 to 244 ms.

### 5.3 Where the frame time goes

![Frame breakdown](../Analysis/out/profile/profiler_stages_shake_120.png)
*Figure 4. Profiler breakdown of a frame during the shake, 120 buildings (profiling pass).*

At 120 buildings in the Baseline shake, a frame takes 233 ms:

- about 10 physics steps;
- per step: `Physics.Simulate` 18.8 ms (81 %) and `Physics.PublishResultsStage` 4.3 ms (19 %);
- `PrepareSimulationStage` and our FixedUpdate scripts below 0.15 ms;
- rendering, scripts and present together about 5 ms.

**PublishResultsStage.** This stage is almost entirely `Physics.ReadTransforms` / `Physics.UpdateRigidbodies`: copying each simulated pose back to its Transform. It explains the roughly 5 ms per step that the `Physics.Simulate` marker alone missed in the first analysis. It grows with the number of bodies (1.3 / 2.6 / 4.3 ms per step at 40 / 80 / 120 buildings). It still takes 2.3 ms per step with debris freeze, when only about 800 bodies are awake, because frozen kinematic bodies are still visited.

**Inside `PxScene.simulate`.** The PhysX markers show which work dominates. Values are CPU time summed over the worker threads, for 120 buildings, All, shake, per step:

- contact generation (`PxsContext.contactManagerDiscreteUpdate`) ≈ 36 ms;
- the constraint solver for joints and contacts (`PxsDynamics.parallelSolver`) ≈ 26 ms;
- contact finalisation ≈ 22 ms;
- broadphase (`BpSAP.updateWork`) ≈ 8 ms.

Their sum is larger than the 27 ms wall time because PhysX spreads a step over several cores. Contacts and joints, not the number of bodies alone, drive the cost.

![CPU and GPU](../Analysis/out/cpu_gpu_shake_120.png)
*Figure 5. CPU and GPU frame time during the shake, 120 buildings.*

**CPU, not GPU.** CPU frame time reaches 219 ms in the Baseline shake while GPU time stays at 3–5 ms in every condition. The challenge is purely a CPU/physics problem.

### 5.4 Memory

![Memory vs load](../Analysis/out/profile/memory_vs_load.png)
*Figure 6. Total Used Memory after the shake (profiling pass).*

Total Used Memory grows from about 330 MB (4 buildings) to 670 MB (120), about 2.5 MB per building between 40 and 120. The optimizations change time, not the number of objects, so memory barely changes between conditions. Baseline and Settings read lower at 4 buildings only because they ran first, before later scene loads grew the heap. Memory is therefore not the limiting resource; CPU time is.

### 5.5 Effect of the optimizations

![FPS per phase](../Analysis/out/fps_by_phase_120.png)
*Figure 7. FPS per phase at 120 buildings (median of 5 runs, range as error bars).*

At 120 buildings (median of 5 runs):

| Condition | Intact FPS | Shake FPS | After FPS | Shake steps/frame | Shake CPU ms | Shake p95 frame ms |
|---|---|---|---|---|---|---|
| Baseline | 71 | 4.3 | 14.3 | 10.4 | 219 | 394 |
| Settings | 106 | 21.2 | 40.0 | 1.6 | 47 | 88 |
| WakeOnDemand | **191** | 3.3 | 3.8 | 12.5 | 281 | 436 |
| DebrisFreezer | 65 | 4.0 | **154** | 11.0 | 235 | 404 |
| BudgetGovernor | 63 | **31.5** | 37.4 | 1.1 | 32 | 34 |
| All | **212** | 28.5 | 57.4 | 1.0 | 35 | 59 |

Each optimization works in the phase it targets:

- **Wake on demand** removes all awake bodies at rest (0 instead of 9 665) and almost triples intact FPS.
- **Debris freeze** cuts awake bodies after the shake from 9 677 to 577 and multiplies after-phase FPS by 10.8.
- **The governor and the cheaper settings** stop the spiral, from 10.4 to about 1 step per frame. The governor holds the frame at its 33 ms budget with a 95th percentile of 34 ms, the steadiest frame time of all conditions.
- **All** is the only condition that is good in every phase.

![Frame time timeline](../Analysis/out/timeline_120.png)
*Figure 8. Frame time over one run at 120 buildings (run 1 of each condition, log scale).*

At low load (4–40 buildings) physics takes at most about 1 ms per frame. Differences between conditions there are within run-to-run noise. Example: the governor at 40 buildings ranges over 210–289 FPS and the Baseline over 238–290; with 5 runs each the difference is not significant (t ≈ 1.5). The governor never acts there, since frames take about 4 ms against its 33 ms budget.

### 5.6 Fidelity: how much the buildings collapse

![Joints](../Analysis/out/joints_120.png)
*Figure 9. Intact joints at shake start and at the end of the run, 120 buildings.*

![Counters timeline](../Analysis/out/profile/profiler_counters_120.png)
*Figure 10. Awake bodies, contact pairs (Profiler "Narrowphase Touches") and intact joints over one run, 120 buildings, Baseline vs All.*

The optimizations do not only change cost, they change the collapse. Joints left at the end of the run:

| Condition | Joints at end |
|---|---|
| Baseline | 1 518 |
| Settings | 3 465 (2.3×) |
| BudgetGovernor | 2 892 (1.9×) |
| All | 2 648 (1.7×) |

Fewer solver iterations and a longer timestep make joints softer, so fewer of them reach their break force. The buildings collapse less.

More intact structure means more constraints and more contact pairs per step. During the shake All has about 7 000–9 500 narrowphase touches against 3 000–4 600 for the Baseline, and one of its steps costs 31.9 ms against 23.1 ms. All still wins because it takes one step per frame instead of ten. A game choosing these settings accepts a less violent collapse as part of the price.

---

## 6. Discussion

### 6.1 Buildings lose joints at rest

Before the shake, every load level loses about 18 % of its joints (120 buildings: 23 520 → about 19 300). Because jointed elements do not collide, all gravity load runs through the joints. The likely causes are:

- **Walls draw load.** The walls, joined to columns and the beam below, act as stiff panels and draw load from the stories above, and their 90–120 N joints break first.
- **Solver error.** The iterative solver does not resolve a 10-story joint chain exactly, so joint forces spike above their static values.
- **Low10 columns.** The lowest column joints of Low10 carry about 9 × 46 kg × 9.81 / 4 ≈ 1 015 N against their 1 000 N limit.

When buildings sleep (WakeOnDemand, All) no joint breaks at rest (23 520 / 23 520). The loss therefore comes from simulating standing buildings, the same instability Red Faction's team describes for stress-based destruction [1]. It was kept on purpose as a finding, so "intact" means "before the shake".

### 6.2 An optimization can move cost to another phase

**Wake on demand.** It is the best optimization at rest but the worst one in the shake (3.3 vs 4.3 FPS) and after it (3.8 vs 14.3 FPS). Because no joint breaks at rest, the shake starts with 23 520 instead of about 19 300 joints. The heavier structure deepens the spiral, and the spiral lasts past the end of the shake.

**Debris freeze inside All.** It works less well there: 6 175 bodies are still awake after the shake, against 577 with the freezer alone. With 4 solver iterations, a longer step and more intact joints, the piles keep moving above the 0.1 m/s freeze limit for longer.

**Lesson.** Optimizations interact, and must be measured per phase and in combination.

### 6.3 The governor trades time for frame rate

**What the cap does.** By capping steps per frame the governor stops simulating real time. The 15 s shake took about 22 s of wall time with the governor, against 17.4 s with All and 15 s with Settings alone.

**Trade-off.** This is the trade Fiedler recommends — slow motion is better than spiralling [11] — but it is visible to the player.

### 6.4 Limitations

- **Fixed condition order.** Conditions always run in the same order (Baseline first, All last), so thermal drift mixes with the condition effect. The median reduces the effect of single runs but not this order effect.
- **Settings is not split.** `Settings` changes four parameters at once, so their separate effects are not known.
- **One run per cell in the profiling pass.** The pass also adds overhead, so its absolute times are only indicative.
- **Odd Profiler counters.** The "Dynamic Bodies" counter reports 19 500 at 120 buildings while our own count is 9 750, and "Active Constraints" reports values in the hundreds of millions. Our own counters were used instead.
- **Absolute values between sessions.** These differ by 5–20 % (M2 vs M3 baseline), so only conditions measured in the same session are compared.

---

## 7. Changes from the Phase I plan and future work

**Changes from Phase I:**

- **Load levels.** 4/20/40/80/120 buildings instead of 1/4/9/16/25: the cost only becomes visible at higher counts.
- **Building generation.** Buildings are fixed prefabs placed by an editor generator. Only the experiment variables need to be parameters, and a fixed layout is equally repeatable.
- **Metrics.** CPU and GPU frame time and memory were added, as the brief asks for system resources.
- **Sweeps.** The break-force and solver-iteration sweeps were dropped as separate variables (Section 2.3).
- **Budget governor.** It caps physics steps per frame instead of freezing distant debris.
- **Debris freeze timing.** It runs only after the shake.
- **Measurement player.** It is a development build, because a release player does not record the physics marker.

**Before the final submission:**

- one re-measurement with the condition order shuffled between runs;
- `Settings` split into its four parameters;
- the governor level logged per frame.

**Future work:**

- **Joint sparsification:** fewer, stronger joints per element, which attacks the solver cost directly.
- **Particle debris:** small fragments as GPU particles instead of bodies.
- **Chunk merging:** standing buildings as a few merged bodies that split only when a joint breaks, which attacks the body count and the ~5 ms per step spent writing poses back.

---

## 8. Conclusion

Real-time collapse in Unity is a CPU physics problem whose cost per step grows linearly with the structure, but whose frame time collapses as soon as one step costs more than the fixed timestep. In this scene that happens between 80 and 120 buildings (14.4 → 23.1 ms per 20 ms step), turning 78 FPS into 4.3 FPS.

The Profiler shows that 81 % of a step is the PhysX simulation, mainly contact generation and the constraint solver, and 19 % is copying poses back to Transforms. Memory and GPU are not limiting. Each of the four optimizations fixes one phase. Their combination keeps the 120-building scene near 30 FPS in the shake and above 57 FPS elsewhere, at the cost of a slower and less destructive collapse.

---

## References

1. L. Schneider, "Those who seek destruction, find Luke" (Red Faction: Guerrilla), GDC 2009. Summary: https://www.gamedeveloper.com/design/gdc-2009---day-5-4---those-who-seek-destruction-find-luke
2. E. G. Parker, J. F. O'Brien, "Real-Time Deformation and Fracture in a Game Environment", SCA 2009, pp. 165–175. DOI 10.1145/1599470.1599492
3. M. Müller, N. Chentanez, T.-Y. Kim, "Real Time Dynamic Fracture with Volumetric Approximate Convex Decompositions", ACM TOG 32(4), 2013
4. Teardown (Tuxedo Labs): https://80.lv/articles/teardown-developer-breaks-down-multiplayer-and-voxel-destruction-tech ; review: https://www.pcgamer.com/teardown-review/
5. The Finals (Embark Studios): https://pcgamer.com/i-almost-dont-believe-the-destructibility-in-this-fps-is-real ; https://thefinals.wiki/wiki/Meet_The_Makers%CB%90_Movement
6. EA, "How Battlefield 6 redefined destruction", 2025: https://www.ea.com/en/news/how-battlefield-6-redefined-destruction
7. Unity Manual (6000.0), "Set fixed timestep to optimize physics simulation frequency": https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/frequency
8. Unity Manual, "Use Rigidbody sleeping to improve physics performance": https://docs.unity.com/en-us/engine/current/manual/physics-section/physics-overview/physics-optimization/cpu/rigidbody-sleeping
9. NVIDIA PhysX SDK, "Rigid Body Dynamics" (Sleeping): https://nvidia-omniverse.github.io/PhysX/physx/latest/docs/RigidBodyDynamics.html
10. NVIDIA PhysX SDK 5.4, "Best Practices Guide": https://nvidia-omniverse.github.io/PhysX/physx/5.4.0/docs/BestPractices.html
11. G. Fiedler, "Fix Your Timestep!", Gaffer On Games, 2004: https://gafferongames.com/post/fix_your_timestep/
12. Unity forum, "Building made of many rigidbodies": https://forum.unity.com/threads/building-made-of-many-rigidbodies.474210/
13. Unity Discussions, "Physics performance regression in Unity 2022.3.8 and onwards": https://discussions.unity.com/t/physics-performance-regression-in-unity-2022-3-8-and-onwards/929843
14. Unity blog (Spotlight team), "Best practices: collision performance optimization": https://blog.unity.com/technology/spotlight-team-best-practices-collision-performance-optimization

---

## Appendix A. Reproducing the results

| Step | How |
|---|---|
| Generate load scenes | Unity: Tools ▸ Earthquake ▸ Build Load Scenes |
| Build the player | Tools ▸ Earthquake ▸ Build Measurement Player, or `Unity.exe -batchmode -quit -projectPath <TermProject> -executeMethod MeasurementBuild.Build` |
| Measurement runs (150) | `Builds/TermProject.exe` → `Builds/Results/*.csv` |
| Profiling pass (30) | `Builds/TermProject.exe -profile` → `Builds/Results/Profile/` |
| Charts and tables | `uv run Analysis/analyze.py Builds/Results Analysis/out` and `uv run Analysis/profile_breakdown.py Builds/Results/Profile Analysis/out/profile` |
