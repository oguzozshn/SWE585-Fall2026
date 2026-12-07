# Real-Time Earthquake Collapse in Unity: Measuring and Reducing the Physics Cost

**SWE 585 Term Project — Option A: Single Challenge**

Oguz Ozsahin · Unity 6.3 (6000.3.25f1), URP, built-in 3D physics (PhysX) · Draft of 7 December 2026

---

## Abstract

A building that collapses in real time turns one static object into hundreds of rigid bodies held together by breakable joints. This project builds a controlled Unity scene in which 4 to 120 frame buildings stand on a kinematic ground, are shaken by an identical earthquake, and collapse. A per-frame logger, the Profiler API and the Unity frame timing API measure frame, CPU, GPU and physics time, physics steps per frame, awake bodies, intact joints, profiler markers and memory in a standalone development build. One automatic session ran 250 runs in a shuffled order: 5 load levels × 6 optimization conditions, plus 10 single-parameter conditions at 80 and 120 buildings, 5 runs each. A second, scripted profiling pass recorded about 50 Physics profiler markers for every frame of one run per cell.

The cost of one 20 ms physics step grows roughly linearly with the number of buildings, from 0.8 ms (4 buildings) to 15.8 ms (80) and 23.4 ms (120). As soon as one step costs more real time than the 20 ms it simulates, Unity's fixed-timestep loop can no longer catch up (the "spiral of death"): steps per frame jump from 0.7 to 11, and FPS during the shake falls from 68 to 3.8. The challenge is CPU-bound: GPU time stays below 9 ms.

The parameter sweep shows that the fixed timestep and the Maximum Allowed Timestep decide whether the spiral happens, because they set the number of steps per frame; no parameter changes the cost of one step much. Four optimizations were implemented as switchable components. Each one helps the phase it targets (intact FPS 68 → 218, after-shake FPS 9.5 → 158, shake FPS 3.8 → 32), and only their combination is good in every phase (230 / 30 / 50 FPS). The gains are not free: a longer step makes the buildings collapse less, and capping the steps makes the collapse run in slow motion.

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

Measure, in a controlled and repeatable Unity scene, how the cost of real-time collapse grows with the number of buildings, find where it breaks, show where the time goes using the Profiler, measure how each relevant physics and scene parameter moves the breaking point, and test how far four in-engine optimizations reduce the cost without leaving Unity's built-in physics.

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

The ground is a kinematic Rigidbody moved along a fixed sine wave: x axis, 0.5 m amplitude, 3 Hz, 15 s. The wave is identical in every run except in the amplitude sweep. Each run has three phases, measured in game time:

1. **Intact** — 2 s standing before the shake;
2. **Shake** — 15 s;
3. **After** — 10 s of settling debris.

### 2.3 Parameters

The experiment has two parts. The **load and optimization** part runs every optimization condition at every load. The **parameter sweep** changes one parameter at a time from the project value, at 80 buildings (just below the breaking point) and 120 (above it). In each sweep the Baseline is the middle level.

| Type | Parameter | Values (project value in bold) | Where |
|---|---|---|---|
| Independent | Load (number of buildings) | 4, 20, 40, 80, 120 (1, 5, 10, 20, 30 of each type) | all |
| Independent | Optimization condition | **Baseline**, Settings, WakeOnDemand, DebrisFreezer, BudgetGovernor, All | all loads |
| Independent | Fixed timestep | 0.01 / **0.02** / 0.03 s | 80, 120 |
| Independent | Solver iterations | 2 / **6** / 12 | 80, 120 |
| Independent | Maximum Allowed Timestep | 0.1 / **0.333** s | 80, 120 |
| Independent | Sleep threshold | **0.005** / 0.05 | 80, 120 |
| Independent | Joint break force | ×0.5 / **×1** / ×2 (all joints) | 80, 120 |
| Independent | Shake amplitude | 0.25 / **0.5** / 1.0 m | 80, 120 |
| Fixed | Shake frequency and duration | 3 Hz, 15 s | |
| Fixed | Building models, element sizes | Section 2.1 | |
| Fixed | Solver type, broadphase | PhysX defaults (PGS, sweep and prune) | |
| Fixed | Display | 1920×1080 windowed, VSync off | |

At 120 buildings the scene has 9 750 rigid bodies and 23 520 joints.

**Why one factor at a time.** A full factorial design over six parameters with two or three levels and two loads would need several thousand runs. Changing one parameter at a time from a common Baseline keeps the session to 250 runs (about 2 hours 40 minutes) and still shows the effect of every parameter.

**Why some values stay fixed.** The element granularity and the four building types define the load per building; the number of buildings already varies the load, and finer elements would only rescale it. Solver type and broadphase are engine options outside this study.

### 2.4 Adding objects

Load scenes are generated, not hand-edited. The editor command **Tools ▸ Earthquake ▸ Build Load Scenes** (`LoadSceneBuilder`) opens the base scene, places N buildings of each type through the `FrameBuildingSpawner` generator, sets the runner and saves `Load_004` … `Load_120` into the build list. A new load level is one number in an array. **Set Up Optimizations** (`OptimizationsSetup`) writes the list of experiment conditions into the scene, and a new parameter level is one line in that list. **Build Measurement Player** (`MeasurementBuild`) always builds the same development player. All three commands also run headless from the command line, so the whole experiment can be rebuilt without opening the editor.

### 2.5 Automation and run order

`ExperimentRunner` drives every run without input. It starts the logger, waits 2 s, starts the shake, waits for it to end plus 10 s, writes the CSV and reloads the scene.

`OptimizationSwitchboard` decides what the next run is. For each scene it builds a schedule of every (condition, run) pair that applies at that load and shuffles it with a fixed seed, so the order can be repeated but no condition always runs early or late in the session. After each reload it restores the project physics settings, resets every body's solver iterations and sleep threshold, enables the optimization components of the condition and applies its parameter level (`ParameterOverrides`). One build therefore runs all 250 runs and writes files such as `Load_120_Iter12_run3.csv`.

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

- **Settings (`PhysicsSettingsOverride`).** Changes four values at once; the parameter sweep (Section 5.5) measures each of them alone:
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
| Total Used Memory | `ProfilerRecorder` on the Profiler counter | memory as a system resource |
| Governor level | `PhysicsBudgetGovernor` | when the governor acts |
| All Physics-category markers, player-loop markers, physics counters, memory counters | `ProfilerRecorderHandle.GetAvailable` + `ProfilerRecorder` (profiling pass) | where the time goes |
| Binary Profiler captures (`.raw`) | `Profiler.logFile`, `enableBinaryLog` | inspection in the Profiler window |

`PhysicsMetricsLogger` keeps all rows in memory and writes once at the end of a run, so no disk I/O happens during measured frames. Every timing describes the previous completed frame, because profiler and frame-timing data are final only after a frame ends.

### 4.2 Profiler use

The Profiler was used in three ways:

1. **Live in the Editor.** Early on it showed that the expensive frames are `Physics.Simulate`.
2. **Through `ProfilerRecorder` in every measurement run.** This provides the `Physics.Simulate` and memory columns.
3. **In a scripted profiling pass.** Started with `TermProject.exe -profile`, it records every frame of one run per scene and condition (50 runs, including the parameter sweep). Each frame has about 50 Physics-category markers, among them `Physics.RunSimulationStage`, `Physics.PublishResultsStage` and the PhysX internals `PxsContext.contactManagerDiscreteUpdate` and `PxsDynamics.parallelSolver`. It also records physics counters (contacts) and memory counters. Baseline and All at 80 and 120 buildings also wrote binary captures that the Profiler window can open.

*[Figure to add: Profiler window, Timeline view of one 120-building Baseline frame during the shake from `Load_120_Baseline.raw`, showing about 11 `FixedUpdate.PhysicsFixedUpdate` blocks in one frame.]*

The scripted pass turns the Profiler from a screenshot of one frame into numbers for every frame, scene and condition. The pass adds overhead, so it explains where the time goes, while FPS results come from the normal runs. Its frame times agree with them (120 buildings, Baseline shake: 274 ms vs 263 ms).

### 4.3 Protocol

- **Player.** Standalone development build. A release player does not record the `Physics.Simulate` marker: the first baseline had −1 in every row. Script debugging and the profiler connection are off, and every condition carries the same small overhead.
- **Machine.** Intel Core i7-13650HX (14 cores, 20 threads), NVIDIA GeForce RTX 5070 Laptop GPU, 24 GB RAM, Windows 11 Pro, "Best performance" power mode, on mains power.
- **Conditions.** Unity Editor, Hub, browser and other programs closed, OneDrive stopped.
- **Repetitions.** 5 runs per cell. Collapse is not deterministic, so single runs differ.
- **Order.** Shuffled per scene with a fixed seed (Section 2.5). Runs drift slower during a session as the machine heats up; with a fixed order that drift would bias whichever conditions run last.
- **Cleaning.** The first second of each run (scene-load hitch) is dropped. GPU times of 0 (not ready yet, about a quarter of frames) and above 1 000 ms are dropped. The latter is a corrupt value near 2⁶⁴ ns, consistent with an unsigned wrap-around of two GPU timestamps (5 of 209 411 frames in an earlier session).
- **Aggregation.** Each run is averaged per phase. Tables and charts show the **median of the 5 runs**, and error bars show the range from the slowest to the fastest run. One outlying run moves a mean but not a median.

---

## 5. Results

### 5.1 The baseline breaks at a cliff

![FPS vs load](../Analysis/out/fps_vs_load_shake.png)
*Figure 1. FPS during the shake vs number of buildings (median of 5 runs, log scale, range as error bars).*

| Buildings | 4 | 20 | 40 | 80 | 120 |
|---|---|---|---|---|---|
| Baseline FPS (shake) | 680 | 449 | 296 | 68 | **3.8** |
| `Physics.Simulate` ms per frame | 0.0 | 0.3 | 0.8 | 8.3 | 203 |
| Physics steps per frame | 0.1 | 0.1 | 0.2 | 0.7 | **11.1** |
| CPU frame time (ms) | 1.5 | 2.2 | 3.4 | 14.6 | 247 |
| GPU frame time (ms) | 0.5 | 0.6 | 0.7 | 2.9 | 6.3 |
| Intact joints at shake start | 646 | 3 216 | 6 437 | 12 871 | 19 282 |

From 4 to 80 buildings FPS falls smoothly. Between 80 and 120 it falls by a factor of 18, far below the 30 FPS line. The breaking point is the 120-building level. An earlier release build and an earlier development-build session gave the same shape (774 / 552 / 341 / 79 / 5.6 FPS and 581 / 448 / 282 / 78 / 4.3 FPS).

![Steps per frame](../Analysis/out/steps_vs_load_shake.png)
*Figure 2. Physics steps per frame during the shake. Baseline jumps to about 11 steps per frame at 120 buildings: the spiral of death.*

### 5.2 Why the cliff: one step costs more than it simulates

![Per-step cost](../Analysis/out/profile/profiler_per_step_Baseline.png)
*Figure 3. Real time to compute one 20 ms physics step (Baseline, shake), split by Profiler stage.*

The profiling pass measures the real time of one physics step:

| Buildings | 4 | 20 | 40 | 80 | 120 |
|---|---|---|---|---|---|
| ms per step | 0.8 | 3.0 | 7.5 | 15.8 | 23.4 |
| ms per step per building | 0.20 | 0.15 | 0.19 | 0.20 | 0.19 |

**Cost per step.** The cost per step grows about linearly with the load. Nothing explodes in the physics itself.

**The 20 ms line.** At 80 buildings a step (15.8 ms) still fits inside the 20 ms it simulates, so the loop keeps up with less than one step per frame. At 120 buildings a step needs 23.4 ms. Every frame then owes more game time than it can simulate, the next frame runs more catch-up steps, and the loop climbs until the Maximum Allowed Timestep stops it at about 11 steps per frame.

**Conclusion.** The cliff is the moment the per-step cost crosses the fixed timestep. This is the textbook condition of the spiral of death [7, 11], here shown with measured numbers.

**Amplification.** The spiral also amplifies small changes. Over the five Baseline runs at 120 buildings, one step varied by only 4 % (17.6–18.3 ms in `Physics.Simulate`), but steps per frame varied from 10.0 to 11.9 and frame time from 229 to 281 ms.

### 5.3 Where the frame time goes

![Frame breakdown](../Analysis/out/profile/profiler_stages_shake_120.png)
*Figure 4. Profiler breakdown of a frame during the shake, 120 buildings (profiling pass).*

At 120 buildings in the Baseline shake, a frame of the profiling pass takes 274 ms:

- about 11 physics steps;
- per step: `Physics.RunSimulationStage` 18.8 ms (80 %) and `Physics.PublishResultsStage` 4.6 ms (20 %);
- `PrepareSimulationStage` and our FixedUpdate scripts below 0.15 ms;
- rendering, scripts and present together about 5 ms.

**PublishResultsStage.** This stage is almost entirely `Physics.ReadTransforms` / `Physics.UpdateRigidbodies`: copying each simulated pose back to its Transform. It explains the roughly 5 ms per step that the `Physics.Simulate` marker alone missed in the first analysis. It grows with the number of bodies (1.6 / 3.3 / 4.6 ms per step at 40 / 80 / 120 buildings). It still takes 2.4 ms per step with debris freeze after the shake, when only about 500 bodies are awake, because frozen kinematic bodies are still visited.

**Inside `PxScene.simulate`.** The PhysX markers show which work dominates. Values are CPU time summed over the worker threads, per step, 120 buildings, shake:

| PhysX marker | Work | Baseline | All |
|---|---|---|---|
| `PxsContext.contactManagerDiscreteUpdate` | contact generation (narrowphase) | 30.5 ms | 38.1 ms |
| `PxsDynamics.parallelSolver` | constraint solver (joints and contacts) | 33.1 ms | 24.4 ms |
| `PxsDynamics.createFinalizeContacts` | contact finalisation | 15.6 ms | 22.2 ms |
| `BpSAP.updateWork` | broadphase | 4.8 ms | 7.7 ms |

The sums are larger than the wall time of a step because PhysX spreads a step over several cores. Contacts and joints, not the number of bodies alone, drive the cost: All keeps more structure intact (Section 5.7), so it has twice as many contact pairs (7 400 against 3 400 narrowphase touches) and more contact work, but a cheaper solver with 4 iterations.

![CPU and GPU](../Analysis/out/cpu_gpu_shake_120.png)
*Figure 5. CPU and GPU frame time during the shake, 120 buildings.*

**CPU, not GPU.** CPU frame time reaches 247 ms in the Baseline shake while GPU time stays at 3.6–6.4 ms in every condition, and below 9 ms in every cell of the experiment. The challenge is purely a CPU/physics problem.

### 5.4 Memory

![Memory vs load](../Analysis/out/profile/memory_vs_load.png)
*Figure 6. Total Used Memory after the shake (profiling pass).*

In the measurement runs (median of 5), Total Used Memory after the shake grows from 378 MB (4 buildings) to 418, 472, 572 and 658 MB (120), about 2.3 MB per building between 40 and 120. The optimizations change time, not the number of objects, so memory differs by less than 1 % between conditions at the same load. Memory is therefore not the limiting resource; CPU time is.

### 5.5 Parameter sweep: what moves the breaking point

![Sweep FPS](../Analysis/out/sweep_fps.png)
*Figure 7. FPS during the shake when one parameter is changed from the project value (large marker), at 80 and 120 buildings (median of 5 runs, range as error bars, log scale).*

FPS in each phase at 120 buildings (median of 5 runs), with steps per frame in the shake:

| Parameter | Level | Intact FPS | Shake FPS | After FPS | Shake steps/frame |
|---|---|---|---|---|---|
| — | **Baseline** | 68 | **3.8** | 9.5 | 11.1 |
| Fixed timestep | 0.01 s | 4.3 | 1.6 | 1.8 | 31.7 |
| | 0.03 s | 120 | **26.2** | 43 | 1.3 |
| Maximum Allowed Timestep | 0.1 s | 63 | **8.9** | 15 | 4.7 |
| Solver iterations | 2 | 54 | 4.0 | **2.8** | 10.2 |
| | 12 | 112 | 4.1 | **14.4** | 10.6 |
| Sleep threshold | 0.05 | 77 | 3.9 | 9.9 | 11.1 |
| Joint break force | ×0.5 | 47 | 4.0 | 10.1 | 10.9 |
| | ×2 | 93 | 4.2 | 10.3 | 10.3 |
| Shake amplitude | 0.25 m | 64 | 6.2 | 5.7 | 7.0 |
| | 1.0 m | 64 | 3.5 | 18.1 | 12.4 |

At 80 buildings the Baseline shake runs at 68 FPS. Only the fixed timestep moves it far: 0.01 s gives 3.7 FPS with 21.8 steps per frame, so a 10 ms step alone starts the spiral of death one load level earlier; 0.03 s gives 121 FPS. All other parameters stay within 62–72 FPS.

![Sweep per step](../Analysis/out/profile/profiler_sweep_per_step_120.png)
*Figure 8. Profiler view of the sweep: real time of one physics step per parameter level, 120 buildings, shake (profiling pass, one run per level; * = project value).*

**Steps, not step cost.** The Profiler shows why. One step costs 20–27 ms at every level of every parameter (Figure 8), so no parameter makes the simulation itself much cheaper. What changes FPS is the number of steps per frame:

- **The fixed timestep** sets how many steps one second of game time needs. 0.03 s needs a third fewer steps than 0.02 s; at 120 buildings one 0.03 s step (27 ms) is now cheaper than the game time it simulates, so the spiral never starts. A 0.01 s step costs 20 ms against the 10 ms it simulates, so the loop spirals up to the cap of 0.333 / 0.01 ≈ 33 steps per frame.
- **The Maximum Allowed Timestep** does not stop the spiral but caps it: at most 0.1 s of game time per frame means at most 5 steps instead of 16. FPS more than doubles at 120 buildings and nothing changes at 80, where there is no spiral. The price is visible: the 15 s shake took 17.8 s of wall time, because the game runs slower than real time while the cap holds it.
- **Solver iterations** barely change the step during the shake (Figure 8), because contact generation, not the solver, is the largest part of a step (Section 5.3). Their effect appears outside the shake:
    - At rest, 12 iterations let the standing buildings settle and fall asleep (6 400 of 9 750 bodies awake instead of 9 700), and intact FPS rises from 68 to 112.
    - After the shake, the loop has to climb down from the spiral. With 2 iterations a step on the jittering piles costs 16.5 ms, so close to the 20 ms it simulates that the loop does not recover (16.7 steps per frame, 2.8 FPS). With 12 iterations a step costs 13.8 ms and the loop recovers sooner (3.5 steps per frame, 14.4 FPS).
    - Fewer iterations therefore do not make this scene cheaper; outside the shake they make it more expensive.
- **The sleep threshold** only matters where bodies are still: at rest 8 200 instead of 9 700 bodies stay awake (77 against 68 FPS). During the shake every body moves, so it has no effect there.
- **The shake amplitude** sets how much moves: a 0.25 m shake needs 7 instead of 11 steps per frame (6.2 FPS), a 1.0 m shake 12.4 (3.5 FPS). After the shake the order reverses (5.7 and 18.1 FPS against 9.5). The after phase measures how fast the loop recovers from the spiral, and a 1.0 m shake leaves less standing structure (1 272 instead of 1 505 joints); the exact cause was not measured further.
- **The joint break force** hardly changes the shake cost, but it changes the scene at rest: with ×0.5 the weak joints break under gravity and the intact phase drops to 47 FPS; with ×2 almost nothing breaks at rest (Section 6.1).

![Sweep joints](../Analysis/out/sweep_jointsLeftPct.png)
*Figure 9. Joints still intact at the end of the run, in % of all joints, when one parameter is changed (median of 5 runs).*

**Speed changes the collapse.** Figure 9 shows the other side of each parameter. At 120 buildings:

- fixed timestep 0.01 / 0.02 / 0.03 s leaves 1.1 / 6.4 / 12.0 % of the joints intact;
- solver iterations 2 / 6 / 12 leave 12.7 / 6.4 / 3.9 %.

Less solver work per simulated second (a longer step or fewer iterations) makes the joints softer. They see smaller peak forces and fewer of them reach their break force, so the buildings collapse less. The curves for 80 and 120 buildings lie on top of each other: this is a property of the simulation, not of the load. The Maximum Allowed Timestep and the sleep threshold leave the collapse unchanged (6.0–6.4 %).

### 5.6 Effect of the optimizations

![FPS per phase](../Analysis/out/fps_by_phase_120.png)
*Figure 10. FPS per phase at 120 buildings (median of 5 runs, range as error bars).*

At 120 buildings (median of 5 runs):

| Condition | Intact FPS | Shake FPS | After FPS | Shake steps/frame | Shake CPU ms | Shake p95 frame ms |
|---|---|---|---|---|---|---|
| Baseline | 68 | 3.8 | 9.5 | 11.1 | 247 | 422 |
| Settings | 113 | 22.4 | 40.7 | 1.5 | 44 | 89 |
| WakeOnDemand | **218** | 3.5 | 10.8 | 12.4 | 271 | 420 |
| DebrisFreezer | 66 | 3.7 | **158** | 11.4 | 250 | 420 |
| BudgetGovernor | 49 | **32.3** | 38.1 | 1.1 | 31 | 33 |
| All | **230** | 30.1 | 49.5 | 1.0 | 33 | 49 |

Each optimization works in the phase it targets:

- **Wake on demand** removes all awake bodies at rest (0 instead of 9 657) and triples intact FPS.
- **Debris freeze** cuts awake bodies after the shake from 9 697 to 584 and multiplies after-phase FPS by 17.
- **The governor and the cheaper settings** stop the spiral, from 11 to about 1–1.5 steps per frame. The governor holds the frame at its 33 ms budget with a 95th percentile of 33 ms, the steadiest frame time of all conditions. Section 5.5 shows that most of the gain of `Settings` comes from its 0.03 s timestep (26.2 FPS alone) and its 0.1 s Maximum Allowed Timestep (8.9 FPS alone).
- **All** is the only condition that is good in every phase.

![Frame time timeline](../Analysis/out/timeline_120.png)
*Figure 11. Frame time over one run at 120 buildings (run 1 of each condition, log scale).*

At low load (4–40 buildings) physics takes at most about 1 ms per frame and the differences are small. Settings and All are still about 15 % faster at 40 buildings (338 and 342 against 296 FPS), because a 0.03 s step needs a third fewer steps. The governor, wake on demand and debris freeze stay within the run-to-run range of the Baseline there, since the governor never acts at about 3 ms per frame against its 33 ms budget.

### 5.7 Fidelity: how much the buildings collapse

![Joints](../Analysis/out/joints_120.png)
*Figure 12. Intact joints at shake start and at the end of the run, 120 buildings.*

![Counters timeline](../Analysis/out/profile/profiler_counters_120.png)
*Figure 13. Awake bodies, contact pairs (Profiler "Narrowphase Touches") and intact joints over one run, 120 buildings, Baseline vs All.*

The optimizations do not only change cost, they change the collapse. Joints left at the end of the run at 120 buildings:

| Condition | Joints at end |
|---|---|
| Baseline | 1 505 |
| Settings | 3 439 (2.3×) |
| BudgetGovernor | 2 912 (1.9×) |
| All | 2 741 (1.8×) |
| DebrisFreezer | 1 023 (0.7×) |

Settings and the governor lower solver iterations and lengthen the effective step, so joints become softer and fewer reach their break force (Section 5.5). Debris freeze has the opposite effect (1 023 joints). A likely cause is that frozen bodies become immovable kinematic supports, so the debris that still moves breaks more of the joints that remain; this was not measured directly.

More intact structure means more constraints and more contact pairs per step. During the shake All has about twice the narrowphase touches of the Baseline, and one of its steps costs 30.9 ms against 23.4 ms. All still wins because it takes one step per frame instead of eleven. A game choosing these settings accepts a less violent collapse as part of the price.

---

## 6. Discussion

### 6.1 Buildings lose joints at rest

Before the shake, every load level loses about 18 % of its joints (120 buildings: 23 520 → 19 282). Because jointed elements do not collide, all gravity load runs through the joints. The likely causes are:

- **Walls draw load.** The walls, joined to columns and the beam below, act as stiff panels and draw load from the stories above, and their 90–120 N joints break first.
- **Solver error.** The iterative solver does not resolve a 10-story joint chain exactly, so joint forces spike above their static values.
- **Low10 columns.** The lowest column joints of Low10 carry about 9 × 46 kg × 9.81 / 4 ≈ 1 015 N against their 1 000 N limit.

The break-force sweep confirms that the joints are simply overloaded at rest. With every break force doubled, 22 554 of 23 520 joints are still intact when the shake starts; with half the force only 11 807 are. When buildings sleep (WakeOnDemand, All) no joint breaks at rest (23 520 / 23 520). The loss therefore comes from simulating standing buildings, the same instability Red Faction's team describes for stress-based destruction [1]. It was kept on purpose as a finding, so "intact" means "before the shake".

### 6.2 An optimization can move cost to another phase

**Wake on demand.** It is the best optimization at rest but slightly worse than the Baseline in the shake (3.5 against 3.8 FPS, 12.4 against 11.1 steps per frame). Because no joint breaks at rest, the shake starts with 23 520 instead of about 19 300 joints. The heavier structure deepens the spiral.

**Debris freeze inside All.** It works less well there: 6 341 bodies are still awake after the shake, against 584 with the freezer alone. With 4 solver iterations, a longer step and more intact joints, the piles keep moving above the 0.1 m/s freeze limit for longer.

**The governor at rest.** The scene-load hitch (a frame of about 550 ms) pushes the governor to level 2 before the shake. At 120 buildings one step at rest costs about 15 ms, so the frame then stays near the 20 ms step-down threshold, and the governor stays at level 1–2 for most of the intact phase. Intact FPS falls to 49 against 68 for the Baseline. A governor needs to ignore load hitches, or its thresholds must leave a wider gap.

**Lesson.** Optimizations interact with each other and with the phase, and must be measured per phase and in combination.

### 6.3 Capping steps trades time for frame rate

**What the cap does.** By capping steps per frame, the governor and a lower Maximum Allowed Timestep stop simulating real time. The 15 s shake took 21.5 s of wall time with the governor and 17.8 s with a 0.1 s Maximum Allowed Timestep, against 16.9 s for the Baseline and 15.0 s with a 0.03 s step.

**Trade-off.** This is the trade Fiedler recommends — slow motion is better than spiralling [11] — but it is visible to the player. A longer fixed step avoids the slow motion, but changes the collapse (Section 5.5).

### 6.4 Measurement issues found and fixed

**Per-body settings leaked between conditions.** A Rigidbody copies `Physics.defaultSolverIterations` and `Physics.sleepThreshold` when it is created. The scene's bodies are created before the switchboard restores the project defaults, so in an earlier session the first run after `Settings` or `All` started with their 4 iterations and 0.05 sleep threshold. The switchboard now resets every body before each run and logs when it has to (for example, "326 bodies had another condition's solver or sleep values" in `Load_004`). All results in this report come from the corrected session.

### 6.5 Limitations

- **One factor at a time.** The sweep does not measure interactions between parameters, for example a short step combined with more iterations.
- **One run per cell in the profiling pass.** The pass also adds overhead, so its absolute times, including Figure 8, are only indicative.
- **Odd Profiler counters.** The "Dynamic Bodies" counter reports 19 500 at 120 buildings while our own count is 9 750, and "Active Constraints" reports values in the hundreds of millions. Our own counters were used instead.
- **Absolute values between sessions.** These differ by 5–20 %, so only conditions measured in the same session are compared.

---

## 7. Changes from the Phase I plan and future work

**Changes from Phase I:**

- **Load levels.** 4/20/40/80/120 buildings instead of 1/4/9/16/25: the cost only becomes visible at higher counts.
- **Building generation.** Buildings are fixed prefabs placed by an editor generator. Only the experiment variables need to be parameters, and a fixed layout is equally repeatable.
- **Metrics.** CPU and GPU frame time and memory were added, as the brief asks for system resources.
- **Parameter sweep.** Break force is varied in a one-factor-at-a-time sweep together with timestep, solver iterations, Maximum Allowed Timestep, sleep threshold and shake amplitude, at the two loads around the breaking point, instead of a separate break-force experiment.
- **Budget governor.** It caps physics steps per frame instead of freezing distant debris.
- **Debris freeze timing.** It runs only after the shake.
- **Measurement player.** It is a development build, because a release player does not record the physics marker.

**Future work:**

- **Joint sparsification:** fewer, stronger joints per element, which attacks the solver cost directly.
- **Particle debris:** small fragments as GPU particles instead of bodies.
- **Chunk merging:** standing buildings as a few merged bodies that split only when a joint breaks, which attacks the body count and the ~5 ms per step spent writing poses back.
- **Interactions:** a small factorial design around the best single settings (0.03 s step, 0.1 s cap, 12 iterations).

---

## 8. Conclusion

Real-time collapse in Unity is a CPU physics problem whose cost per step grows linearly with the structure, but whose frame time collapses as soon as one step costs more than the fixed timestep. In this scene that happens between 80 and 120 buildings (15.8 → 23.4 ms per 20 ms step), turning 68 FPS into 3.8 FPS.

The Profiler shows that 80 % of a step is the PhysX simulation, mainly contact generation and the constraint solver, and 20 % is copying poses back to Transforms. Memory and GPU are not limiting. The parameter sweep shows that the fixed timestep and the Maximum Allowed Timestep control the spiral, because they set the number of steps per frame, while no parameter changes the cost of one step much. Each of the four optimizations fixes one phase. Their combination keeps the 120-building scene near 30 FPS in the shake and above 49 FPS elsewhere. The gains are not free: a longer step or fewer solver iterations make the collapse less destructive, and a step cap makes it run in slow motion, so the choice is a trade between frame rate and fidelity. Fewer solver iterations are not even a gain here, because they slow down the scene at rest and after the shake.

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
| Generate load scenes and conditions | Unity: Tools ▸ Earthquake ▸ Set Up Optimizations (also rebuilds the load scenes), or `Unity.exe -batchmode -quit -projectPath <TermProject> -executeMethod OptimizationsSetup.SetUp` |
| Build the player | Tools ▸ Earthquake ▸ Build Measurement Player, or `Unity.exe -batchmode -quit -projectPath <TermProject> -executeMethod MeasurementBuild.Build` |
| Measurement runs (250, about 2 h 40 min) | `Builds/TermProject.exe` → `Builds/Results/*.csv` |
| Profiling pass (50, about 25 min) | `Builds/TermProject.exe -profile` → `Builds/Results/Profile/` |
| Charts and tables | `uv run Analysis/analyze.py Builds/Results Analysis/out` and `uv run Analysis/profile_breakdown.py Builds/Results/Profile Analysis/out/profile` |
