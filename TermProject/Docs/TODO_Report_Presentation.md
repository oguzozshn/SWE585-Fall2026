# To explain in the report and the presentation

## Grading rubric: check every part of the work against it

| Criterion | Weight | What is asked | Status (7 Dec) | Gap |
|---|---|---|---|---|
| Rationale | 15 % | Why the challenge matters in game programming; case analysis from forums, blogs, papers | Argument written (Phase I); sources collected 7 Dec (see "Rationale: sources and case analysis") | Reddit case and Battlefield 4 Levolution links still missing |
| Experiment Design | 35 % | Scene shows the behaviour; all relevant parameters chosen and variable; enough objects easily added; optimizations included | Scene and phases ✓; load 4–120 ✓; generator + Build Load Scenes ✓; 4 optimizations as switchable conditions ✓ | `Settings` changes 4 parameters at once, so their effects cannot be separated. Break force, solver iterations and shake strength are fixed: say why |
| Performance Evaluation | 30 % | Metrics, methods/tools, **effective Profiler use**, challenge shown numerically in system resources | FPS, CPU, GPU, Physics.Simulate, steps, awake bodies, joints; own logger + ProfilerRecorder + FrameTimingManager; 150 + 25 runs Profiling pass done 7 Dec (all scenes and conditions, ~50 markers + counters + memory, 4 `.raw` captures; see "Profiling pass"). Remaining: a Profiler window screenshot from a `.raw` capture for the slides; memory only from the profiling pass so far |
| Report | 20 % | Figures and tables showing the effect of the parameters on the challenge; technical explanation of the results | 8 charts + summary and joints tables from `analyze.py` (7 Dec: log-scale FPS, per phase, steps per frame, frame breakdown, joints); explanations collected in this file | Per-parameter charts wait for the split `Settings` re-measurement |

### Plan to close the gaps (decided 7 Dec)

**Before the presentation (Wed 9 Dec):**
1. Better charts in `analyze.py`:
   - log-scale FPS vs load;
   - FPS per phase and condition;
   - steps per frame vs load (spiral of death);
   - frame time split into Physics.Simulate and the rest;
   - joints at shake start and end (collapse fidelity).
2. Rationale sources: forum, blog and paper references for the case analysis.
3. ~~Profiler captures of `Load_120`~~ Done 7 Dec as a scripted profiling pass over every scene and condition (see "Profiling pass"). The hidden ~5 ms per step is `Physics.PublishResultsStage`.
4. Slides.

**After the presentation, for the report (22 Dec):**
5. One improved re-measurement, run overnight:
   - the logger also writes memory and the governor level;
   - the condition order is shuffled between runs, to remove the warm-up bias;
   - `Settings` is split into its 4 parameters (fixed timestep, max allowed timestep, solver iterations, sleep threshold), so each parameter's effect is shown.
6. Write the report and send the updated plan to the instructor.

Each item: what to say, and why it happened, so the reason is not lost before the report (due 22 Dec) and the presentation (Wed 9 Dec).

## Rationale: sources and case analysis (collected 7 Dec)

**Argument for the rationale slide / report section:** large-scale destruction is a selling point of many games, but every collapsed building turns into many simulated rigid bodies and joints. The cost grows with the number of awake bodies and intact joints, and a fixed-timestep loop turns an overrun into a "spiral of death". Studios answer this with budgets, sleeping, simplified structural models or by moving the work to a server. Our experiment reproduces the same problem and the same family of answers in Unity/PhysX.

Each source below: what it says (paraphrased) and which of our results it supports.

### Industry cases (games)
- **Red Faction: Guerrilla — Luke Schneider, GDC 2009, "Those who seek destruction, find Luke"** ([Game Developer summary](https://www.gamedeveloper.com/design/gdc-2009---day-5-4---those-who-seek-destruction-find-luke)).
  - Buildings with few supports must collapse; a stress model made destruction feel real but made instability and "self-destruction" a constant fight for the team.
  - **Supports:** our at-rest joint loss (buildings break under their own weight before the shake). It is a known problem of stress-based destruction, not only our bug.
- **Star Wars: The Force Unleashed — Parker & O'Brien, "Real-Time Deformation and Fracture in a Game Environment", SCA 2009** ([Eurographics DL](https://diglib.eg.org/handle/10.2312/14973), DOI 10.1145/1599470.1599492).
  - A shipped console game; fracture had to be robust to any player input and fast enough for real time, with artist controls. The paper shares the practical tricks academic papers usually leave out.
  - **Supports:** destruction cost is a real production problem; fidelity is traded for speed.
- **NVIDIA — Müller, Chentanez & Kim, "Real Time Dynamic Fracture with Volumetric Approximate Convex Decompositions", SIGGRAPH 2013** (ACM TOG 32(4), article 115).
  - Pre-fractured pieces and local fracture patterns so large objects can break in real time.
  - **Supports:** our pre-fractured design (buildings are already split into elements held by joints) is the standard real-time approach.
- **Teardown (Tuxedo Labs, Dennis Gustafsson)** ([80.lv interview](https://80.lv/articles/teardown-developer-breaks-down-multiplayer-and-voxel-destruction-tech), [PC Gamer review](https://www.pcgamer.com/teardown-review/)).
  - Whole game built around destruction with a custom voxel physics engine; separated pieces become new simulated bodies.
  - Trade-off: no structural stability model, so a building can hang on one voxel.
  - **Supports:** studios drop structural fidelity to keep the simulation fast. Same trade-off we see: `Settings` and the governor keep more joints intact (less collapse) to keep FPS.
- **The Finals (Embark Studios)** ([PC Gamer](https://pcgamer.com/i-almost-dont-believe-the-destructibility-in-this-fps-is-real), [Meet the Makers: Movement](https://thefinals.wiki/wiki/Meet_The_Makers%CB%90_Movement)).
  - Destruction runs on the server, not on clients; a structural "strain" system plus general physics for debris.
  - Reviewers note maps stay fairly small and contained.
  - **Supports:** destruction is expensive enough that a studio moved it off the player's machine and limited map size. Our "load" parameter (number of buildings) is the same lever.
- **Battlefield 6 (EA / DICE, 2025)** ([EA article](https://www.ea.com/en/news/how-battlefield-6-redefined-destruction)).
  - The Frostbite team changed the engine so destruction runs smoothly on all platforms; result described as a balance of fidelity, performance and gameplay.
  - **Supports:** a AAA series treats destruction as a performance budget, not only a visual feature.

### Engine documentation
- **Unity Manual, "Set fixed timestep to optimize physics simulation frequency"** (Unity 6000.0) ([link](https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/physics-optimization/cpu/frequency)).
  - If a frame takes longer than one fixed step, Unity runs several physics steps in that frame; this raises frame time and causes even more steps. Unity calls it the "spiral of doom".
  - Maximum Allowed Timestep caps physics time per frame; physics then looks slowed down.
  - **Supports:** our steps-per-frame chart (Baseline jumps to ~10 steps per frame at 120 buildings) and two of our optimizations (`Settings` lowers the max allowed timestep to 0.1 s; the governor caps it further).
- **Unity Manual, "Use Rigidbody sleeping to improve physics performance"** ([link](https://docs.unity.com/en-us/engine/current/manual/physics-section/physics-overview/physics-optimization/cpu/rigidbody-sleeping)).
  - Sleeping can drastically reduce CPU load when many objects are at rest; a sleeping body is left out of the simulation until a collision or force wakes it. Do not call `WakeUp` without need.
  - **Supports:** `WakeOnDemand` (intact phase 71 → 191 FPS) and `DebrisFreezer` (after phase 14.3 → 154 FPS).
- **NVIDIA PhysX SDK, "Rigid Body Dynamics" → Sleeping** ([link](https://nvidia-omniverse.github.io/PhysX/physx/latest/docs/RigidBodyDynamics.html)).
  - A body sleeps when its kinetic energy stays below a threshold for some time (a wake counter runs down). Touching an awake actor wakes a body. Kinematic actors affect bodies they touch or are jointed to.
  - **Supports:** our finding that the freshly loaded kinematic ground wakes the jointed buildings, and why one collapsing building wakes its neighbours.
- **NVIDIA PhysX SDK 5.4, "Best Practices Guide"** ([link](https://nvidia-omniverse.github.io/PhysX/physx/5.4.0/docs/BestPractices.html)).
  - "Well of despair": after a spike, catch-up substeps keep the frame below target. Fixes: drop time after spikes, simplify the scene, reduce object count and iteration counts.
  - Jointed objects become unstable with few solver iterations; more iterations or smaller steps help.
  - Final performance should be checked in release builds.
  - **Supports:** the governor (drops time and lowers iterations under load); the fidelity cost of fewer solver iterations; and our note that we measure in a development build only because a release build hides the `Physics.Simulate` marker.
- **Glenn Fiedler, "Fix Your Timestep!", Gaffer On Games, 2004** ([link](https://gafferongames.com/post/fix_your_timestep/)).
  - The classic description of the spiral of death: if simulating X seconds takes more than X seconds, the loop falls further behind. Fix: keep headroom or clamp the steps per frame; slow motion under load is better than spiralling.
  - **Supports:** the theory behind the cliff between 80 and 120 buildings and behind the budget governor.

### Developer forums (case analysis)
- **Unity forum, "Building made of many rigidbodies"** ([link](https://forum.unity.com/threads/building-made-of-many-rigidbodies.474210/)).
  - A building of about 150 wall fragments ran at 20–30 FPS on Android because the bodies never slept; one player hit woke the whole building and FPS fell again.
  - Replies: fewer, larger fragments; merge meshes.
  - **Supports:** same behaviour as our scene: awake bodies drive the cost, and one impact wakes the whole jointed structure. "Merge meshes" is our future-work chunk merging.
- **Unity Discussions, "Physics performance regression in Unity 2022.3.8 and onwards"** ([link](https://discussions.unity.com/t/physics-performance-regression-in-unity-2022-3-8-and-onwards/929843)).
  - Stutter when physics exceeds the frame time and runs up to the Maximum Allowed Timestep.
  - **Supports:** the spiral of death is a problem developers hit in practice, not only in theory.
- **Unity Discussions, "Constraining bricks on house with FixedJoint"** ([link](https://discussions.unity.com/t/constraining-bricks-on-house-with-fixedjoint/498604)) and Unity's Spotlight team blog on collision performance ([link](https://blog.unity.com/technology/spotlight-team-best-practices-collision-performance-optimization)).
  - Developers build houses from FixedJoint-connected pieces; Unity advises thinking hard about how many joints and Rigidbodies are really needed.
  - **Supports:** our per-step cost follows the number of intact joints; joint sparsification is future work.

### Still to do for the rationale
- The Phase I text mentioned a Reddit case and Battlefield 4 "Levolution": find the exact links again or drop them.
- Read the full Red Faction GDC slides on GDC Vault if a direct performance number is wanted.

## Scene design

### 2 cm gaps between building elements
- **Say:** every column, beam, slab and wall is placed with a 2 cm gap to its neighbours.
- **Why:**
  - **No initial overlap.** Even with exact sizes, floating-point error can make colliders overlap by a few millimetres. PhysX pushes overlapping bodies apart with a strong impulse on the first step, so a building would "explode" or break joints before the shake.
  - **No extra contact pairs at rest.** PhysX starts generating contacts when colliders are within the contact offset (about 1 cm). Without a gap, neighbouring elements that are not jointed (for example a wall touching a slab) would create contact pairs while standing, which adds cost and jitter.
- **Side effect:** non-jointed neighbours cannot lean on each other, so the gravity load goes through the joints only.
  - Jointed pairs never collide anyway (`enableCollision = false`), so the gap is not what puts the load on the joints between them.

## Findings

### Buildings lose about 18 % of their joints at rest
- **Say:** before the shake starts, every load level loses about 18 % of its joints. In the first baseline:
  - `Load_004`: 784 → 644
  - `Load_120`: 23 520 → 19 269
- **Why (likely):**
  - Jointed elements do not collide, so all gravity load is carried by joints.
  - The frame is redundant: a story's weight can go down through the column–column joints (1000 N) or through the walls.
  - Walls are joined to both columns and the beam below, so they act as stiff panels and draw load from the stories above. Their weak joints (90–120 N) break first.
  - The iterative solver (6 iterations) does not solve a 10-story joint chain exactly, so joint forces spike above their static values.
  - Also, in Low10 the lower column–column joints carry about 9 × 46 kg × 9.81 / 4 ≈ 1 015 N against a 1 000 N limit.
- **Decision:** kept as a finding on purpose, not fixed. The "intact" phase therefore means "before the shake", not "no broken joints".
- **Not yet checked:** a diagnostic script that counts the broken joints by type (wall–column, column–column, ...) would confirm the cause.

### A freshly loaded kinematic ground wakes the sleeping buildings
- **Say:** wake on demand first failed. In `Load_020` the buildings stayed awake and lost joints like the baseline. In `Load_004` it sometimes worked: all asleep and no joint lost at rest.
- **Why (measured with `SleepProbe`, `Load_020`):**
  - `Sleep()` works: all 1625 bodies are asleep in the same frame.
  - After the first physics step all of them are awake again. No joint has broken yet.
  - The kinematic ground counts as awake for its first two steps after the scene loads, because PhysX starts every new body awake for a short time. It is jointed to every building (4 column joints each), so it wakes them all.
  - From step 3 the ground sleeps, but the buildings are awake by then, and their joints start breaking.
- **Fix:** `WakeOnDemand` repeats `Sleep()` before each physics step until the ground is asleep (2–3 steps). No joint breaks during those steps.
- **Also shows:** when buildings stay asleep at rest, they lose no joints (`Load_004`: 784/784). The at-rest joint loss comes from simulating the standing buildings.

### The breaking point is a cliff, not a slope
- **Say:** shake-phase results of the baseline (development build, 5 runs, first second dropped):

  | Buildings | 4 | 20 | 40 | 80 | 120 |
  |---|---|---|---|---|---|
  | FPS (± sd) | 662 ± 9 | 448 ± 16 | 299 ± 5 | 85 ± 5 | 4.7 ± 0.5 |
  | Physics.Simulate (ms/frame) | 0.0 | 0.3 | 0.9 | 6.9 | 166.9 |
  | Physics steps per frame | 0.1 | 0.1 | 0.2 | 0.6 | 9.7 |

  At 120 buildings physics takes about 78 % of the 215 ms frame. GPU time stays around 1 ms at every load, so the problem is CPU-bound. The release build gave the same shape (774 / 552 / 341 / 79 / 5.6 FPS). Breaking point (shake FPS < 30): `Load_120`.
- **Why:** this is the spiral of death.
  - Once one physics step takes longer than the fixed timestep (20 ms), Unity runs extra steps in the next frame to catch up. That frame gets even slower, and so on.
  - The cap is Maximum Allowed Timestep 0.333 s, which allows up to about 16 steps per frame.
- **Possible addition:** a 100-building level would show where between 80 and 120 the cliff starts.

### M3 results at 120 buildings (development build, median of 5 runs, `Analysis/out/summary.csv`)

| Condition | Intact FPS | Shake FPS | After FPS | Shake physics ms | Shake steps/frame |
|---|---|---|---|---|---|
| Baseline | 71 | 4.3 | 14.3 | 181 | 10.4 |
| Settings | 106 | 21.2 | 40.0 | 35 | 1.6 |
| WakeOnDemand | 191 | 3.3 | 3.8 | 233 | 12.5 |
| DebrisFreezer | 65 | 4.0 | 154 | 193 | 11.0 |
| BudgetGovernor | 63 | 31.5 | 37.4 | 23 | 1.1 |
| All | 212 | 28.5 | 57.4 | 26 | 1.0 |

- **Median, not mean (decided 7 Dec).** Runs drift during a session: the machine heats up, so later runs are slower (baseline shake physics at 120 buildings: 152, 168, 181, 190, 188 ms). One outlying run moves the mean but not the median, so every table and chart uses the median of the 5 runs, and error bars show the range (slowest to fastest run). The median does not remove the order effect between conditions (Baseline always runs first); the shuffled re-measurement after the presentation removes it.

- **Say:**
  - Each optimization works in the phase it targets. Wake on demand helps the intact phase (71 → 191 FPS, 0 awake bodies). Debris freeze helps the after phase (14.3 → 154 FPS). The governor and the cheaper settings help the shake phase (4.3 → 31.5 and 21.2 FPS) by stopping the spiral of death (10 → about 1 step per frame).
  - Only "All" is good in every phase.
  - The governor holds the frame at the 33 ms budget. The price is a slower simulation: run 1 lasted about 37 s instead of 28 s.
- **Why wake on demand makes the shake worse (3.3 vs 4.3 FPS) and the after phase much worse (3.8 vs 14.3 FPS):**
  - With sleeping buildings, no joint breaks at rest. The shake starts with 23 520 intact joints instead of about 19 100.
  - More joints and more standing mass to solve make the shake heavier.
  - The spiral of death then lasts past the end of the shake.
  - Lesson: an optimization that saves cost in one phase can move the cost to a later phase.
- **Why debris freeze does nothing during the shake:** by design it starts only after the shake ends. Its shake physics time (median 193 ms) looks higher than the baseline's (median 181 ms), but that is a warm-up effect, not a freezer effect:
  - Baseline runs at 120 buildings: 152, 168, 181, 190, 188 ms, rising with each run.
  - Debris freeze runs: 190, 188, 193, 193, 193 ms.
  - The baseline's last three runs average about 186 ms.
  - The baseline is always the first condition per scene, so its first runs ran on a cooler, faster CPU.
- **Method weakness to state:** conditions always run in the same order (Baseline first, All last), so warm-up and thermal state mix with the condition effect.
  - Decided: the median for the current data (see above); the condition order is shuffled in the re-measurement after the presentation.
- **Low loads (4–40 buildings) show no meaningful differences:**
  - Physics takes ≤ 1 ms there. FPS above 250 is dominated by other per-frame costs and noise.
  - Some conditions look slower there, for example the governor at 40 buildings: 244 vs 271 FPS.
    - This is run-to-run noise, not a governor effect. The governor's own runs range from 210 to 289 FPS and the baseline's from 238 to 290. With 5 runs each the difference is not significant (t ≈ 1.5).
    - The governor is also idle there: frames take about 4 ms against a 33 ms budget, so it never raises its level during the shake. Its per-frame cost is a few arithmetic operations.
  - But a small governor overhead looks real at other loads:
    - At 20 buildings, all 5 governor runs (343–363 FPS) are below all 5 baseline runs (440–458). That is about +0.6 ms per frame. "All", which includes the governor, is also slow there (about 373 FPS), while "Settings" alone is fast (464).
    - It also shows in the intact phase at 80 and 120 buildings: 120 intact 61 vs 72 FPS, physics 8.1 vs 6.4 ms.
    - The cause is not known. A possible lead: the scene-load hitch pushes the governor to level 1, so it sets `solverIterations` on every body and later sets it back. Check this before claiming anything.
  - Possible improvement: log the governor level in the CSV, to prove when it acts.
- **GPU stays at 1–8 ms everywhere:** the problem is CPU/physics-bound.

### Consistency audit of the 150 M3 runs (7 Dec)

1. **Baseline warms up at high load.**
   - At 120 buildings the baseline shake frame time rises run by run: 194, 217, 235, 247, 244 ms. Run 1 at 80 buildings is also 23 % faster than runs 2–5.
   - Every other condition is flat within a few percent.
   - Effect: the baseline mean (227 ms) is too optimistic. Its settled value is about 245 ms.
   - Debris freeze (250 ms) and the baseline are therefore the same in the shake.
2. **`physicsMs` (the Physics.Simulate marker) is not the whole physics cost.**
   - In the 120-building shake, frame time minus `physicsMs` is 51.5 ms for the baseline, against 9 ms for the governor and for "All".
   - This "other" time grows with steps per frame: about 5 ms per extra step.
   - Likely cause: per-step work outside the Simulate marker, such as writing back about 9 750 body transforms, joint-break and contact callbacks, and FixedUpdate scripts.
   - So the CPU frame time is the honest total, and `physicsMs` underestimates the physics share.
3. **Absolute values differ between sessions.**
   - The M3 baseline is 5–20 % slower than the M2 baseline at most loads; it is the same at 20 buildings. M3 ran 70 minutes continuously, M2 ran 12 minutes.
   - Compare conditions only within one session. Do not mix M2 and M3 numbers.
4. **Cheaper settings make each step more expensive.**
   - With the `Settings` condition, one shake step costs 22.6 ms against 17.4 ms in the baseline. "All" costs 25.9 ms per step.
   - They still win because they take far fewer steps (1.5 against 10 per frame).
   - Possible cause, not checked: a 0.03 s step moves bodies further per step, so contact generation does more work.
5. **Debris freeze works much less inside "All".**
   - At 120 buildings, about 6 200 bodies are still awake after the shake, against 570 with the freezer alone.
   - Likely cause, not checked: fewer solver iterations (4 from the settings, 2 at governor level 1) leave the piles jittering above the 0.1 m/s freeze limit.
6. **The governor slows the simulation.** The 15 s shake took 22 s of wall time with the governor, 17.4 s with "All", 15 s with the settings alone (no 0.333 s cap reached).
7. **Single outliers** (one run far from the other four), likely the non-deterministic collapse:
   - 120 WakeOnDemand after-phase run 5: 82 ms against about 289 ms;
   - a few intact-phase spikes at low load from load hitches.
8. **The first logged row can already miss joints.** At 120 buildings the first row shows 23 290 instead of 23 520 for one baseline run, because joints break inside the first, long frame before the logger writes.
9. **Expected behaviour confirmed:**
   - 0 awake bodies at rest with WakeOnDemand and "All";
   - no joint lost at rest with WakeOnDemand and "All";
   - 750 physics steps per shake at 0.02 s and 500 at 0.03 s;
   - only 4 missing CPU timings in 150 runs.

**Follow-up investigation of the audit points (7 Dec, from the CSVs):**
- **Warm-up (point 1) is a small slowdown amplified by the spiral of death.**
  - At 120 buildings the cost of one baseline shake step rises only 3 % over the five runs (17.1 → 17.7 ms).
  - Steps per frame rise from 8.9 to 10.9.
  - In the spiral, a slightly slower step makes the frame longer, which makes Unity run more catch-up steps in the next frame. So small CPU state changes cause large frame-time changes.
  - Report this as a property of the spiral, not only as noise.
- **The time outside Physics.Simulate (point 2) is about 4.6–5.4 ms per step at 120 buildings and 2.2–2.8 ms per step at 80.**
  - It grows with the total number of bodies (6 500 → 9 750), not with the awake ones: debris freeze, with only about 900 awake bodies, has the same 5 ms per step.
  - So it is per-step engine work over every Rigidbody, probably the transform sync and callbacks around each step.
  - Identified by the profiling pass (7 Dec): it is `Physics.PublishResultsStage` → `Physics.ReadTransforms` / `Physics.UpdateRigidbodies` (writing the simulated poses back to the Transforms). See "Profiling pass".
- **Per-step cost follows the amount of intact structure (point 4).** Joints left at the end of the run (mean of 5) and shake cost per step at 120:

  | Condition | Joints at end | Cost per step |
  |---|---|---|
  | Baseline | 1 594 | 17.4 ms |
  | DebrisFreezer | 997 | 17.4 ms |
  | WakeOnDemand | 1 529, but 23 520 at shake start | 18.6 ms |
  | BudgetGovernor | 2 908 | 20.8 ms |
  | Settings | 3 445 | 22.6 ms |
  | All | 2 693 | 26 ms |

  - Fewer solver iterations and a longer timestep make joints softer, so fewer of them break: the buildings collapse less.
  - More intact joints means more constraints to solve per step.
  - So Settings, the governor and "All" change the collapse result, not only the cost. This is a fidelity trade-off to state.
  - The earlier "contact generation" guess is not needed.
- **Freezer inside "All" (point 5): the pile settles much more slowly.** Awake bodies in the 10 s after the shake, at 120 buildings, one value per second:
  - freezer alone: 9 710 → 4 631 → 2 374 → … → 90;
  - "All": 9 741 → 9 261 → 8 561 → … → 4 550, falling only slowly;
  - `Settings` alone: about 9 711 the whole time, nothing settles.
  - With 4 solver iterations, a 0.03 s step and more intact joints, the debris keeps moving above the 0.1 m/s freeze limit for longer.
- **The governor's apparent overhead at 20 buildings is session drift, not the governor.**
  - At 20 buildings, the median intact frame time jumps during the debris-freeze runs: 1.66, 1.86, 1.85, 1.95, 2.25 ms. The freezer is not active in the intact phase, so it runs the same code as the baseline.
  - The jump stays for the governor runs (about 2.1 ms) and the "All" runs (about 2.3 ms).
  - There were no frames over 33 ms there, so the governor never acted.
  - The machine got slower during that block: a background task or thermal state.
  - This also explains the 120-building intact gap (governor 61 against baseline 72 FPS; debris freeze, inactive there, is also lower at 66).

**Analysis options (to decide):**
- report the median instead of the mean;
- or drop each group's first run;
- and state the fixed condition order as a limitation.

## Profiling pass (7 Dec): where the frame time goes

**How:** `ProfilerBreakdownLogger` (new class) runs when the player starts with `TermProject.exe -profile`. It uses the Profiler API (`ProfilerRecorderHandle.GetAvailable` + `ProfilerRecorder`) to record, every frame, every marker of the Physics category, the main player loop markers, the physics counters and the memory counters. One run per scene and condition (30 runs, ~15 min). Output: `Builds/Results/Profile/*_markers.csv`, analysed by `Analysis/profile_breakdown.py` → `Analysis/out/profile/`. Baseline and All at 80 and 120 buildings also wrote binary Profiler captures (`.raw`, 0.35–0.63 GB each) that the Unity Profiler window can open.
- **Why scripted, not screenshots:** a screenshot shows one frame of one run; the scripted pass gives the same Profiler data as numbers for every frame, scene and condition, so it can be charted and compared. The `.raw` files are still there for a Profiler window screenshot.
- **Caveat:** the recorders and the `.raw` capture add overhead, and there is one run per cell. Use this pass to explain where the time goes; FPS results stay from the 150 normal runs. Frame times agree closely anyway (120 Baseline shake: 233 ms here vs 227 ms in the normal runs).

**Findings:**
- **One physics step at 120 buildings costs more real time than it simulates — the exact condition of the spiral of death.** Baseline, shake, ms per 20 ms step: 4 → 0.8, 20 → 3.0, 40 → 6.4, 80 → 14.4, **120 → 23.1**. At 80 a step fits inside 20 ms, so the loop keeps up (0.75 steps per frame). At 120 it does not, so every frame owes more steps than the last one, up to the Maximum Allowed Timestep (≈ 10 steps per frame). Chart: `profiler_per_step_Baseline.png`. **This explains the cliff between 80 and 120 numerically.**
- **The cost per step grows about linearly with the number of buildings** (0.15–0.20 ms per building per step). The cliff does not come from a super-linear physics cost; it comes from crossing the 20 ms line.
- **Split of one step at 120 (Baseline, shake):** `Physics.Simulate` (= `Physics.RunSimulationStage` = `PxScene.simulate`) 18.8 ms (81 %); `Physics.PublishResultsStage` 4.3 ms (19 %); `PrepareSimulationStage` and our FixedUpdate scripts < 0.15 ms.
- **The hidden ~5 ms per step is `Physics.PublishResultsStage`**, almost all of it `Physics.ReadTransforms` / `Physics.UpdateRigidbodies`: copying every body's simulated pose back to its Transform. It scales with the number of bodies (1.3 ms at 40, 2.6 at 80, 4.3 at 120) and stays at 2.3 ms per step with debris freeze, where only ~800 bodies are awake: kinematic (frozen) bodies are still visited.
- **Inside `PxScene.simulate` (PhysX worker threads, CPU time summed over threads, 120 All, shake, per step):** contact generation `PxsContext.contactManagerDiscreteUpdate` ≈ 36 ms, the constraint solver `PxsDynamics.parallelSolver` ≈ 26 ms, contact finalisation `createFinalizeContacts` ≈ 22 ms, broadphase `BpSAP.updateWork` ≈ 8 ms. More CPU time than the 27 ms wall time, because PhysX spreads the step over several cores. Contacts and the solver (joints + contacts) dominate. (These internal markers only became available after the Profiler was enabled for the first `.raw` capture, so they are missing for the runs before `Load_080_All`.)
- **During the shake, "All" has more contact pairs than Baseline** (≈ 7 000–9 500 vs ≈ 3 000–4 600 narrowphase touches): its buildings stay up longer (more intact joints, more standing elements touching), which is why its per-step cost (31.9 ms) is higher than Baseline's; it still wins because it takes about 1 step per frame instead of 10. Chart: `profiler_counters_120.png`.
- **Rest of the frame is small at 120:** rendering, scripts and present add only ≈ 5 ms; the challenge is CPU physics, not GPU (GPU time stays 2–5 ms, see `cpu_gpu_shake_120.png`).
- **Memory grows with load:** Total Used Memory after the shake ≈ 330 → 425 → 470 → 595 → 670 MB for 4 → 120 buildings, about 2.5 MB per building between 40 and 120. The optimizations barely change memory (they change time, not the number of objects). Baseline and Settings at 4 buildings read lower (≈ 330 vs 395 MB) only because they ran first, before later scene loads and the profiler grew the heap. Chart: `memory_vs_load.png`.
- **Counter oddities to mention or avoid:** the Profiler's "Dynamic Bodies" reports 19 500 at 120 while our own count is 9 750 bodies (it seems to count each body twice), and "Active Constraints" reports hundreds of millions. The charts therefore use our own body count.

## Measurement method

### Measurements use a development build
- **Say:** the measurement player is a development build, without script debugging and without a profiler connection.
- **Why:** a release player does not record the `Physics.Simulate` profiler marker. The first baseline had `physicsMs = -1` in every row. The development build adds a small overhead, and every condition carries the same overhead, so comparisons stay fair.

### A few GPU frame times are corrupt
- **Say:** the analysis drops frames where `gpuMs` is 0 or larger than 1000 ms.
- **Why:**
  - `FrameTimingManager` returns 0 when the GPU time of that frame is not ready yet, which happened in about a quarter of the frames.
  - In 5 of 209 411 frames it returned a corrupt value of billions of milliseconds.
  - Likely cause: GPU time is the difference of two GPU timestamps. When the end timestamp is missing or smaller than the start, the negative difference wraps around in an unsigned 64-bit integer.
    - The example value, 1.67 × 10¹³ ms, has the same magnitude as 2⁶⁴ ns = 1.84 × 10¹³ ms.
    - It appeared in a 117 ms frame of the 120-building shake.
  - Neither is a real measurement.

### Controlled measurement conditions
- **Say:** each measurement run is made under the same machine conditions:
  - Unity Editor, Unity Hub and other programs closed;
  - OneDrive sync paused;
  - power mode "Best performance";
  - windowed 1920×1080, VSync off;
  - 5 runs per scene, started by the automatic runner.
- **Why:** background programs and CPU frequency changes would add noise that is not caused by the experiment parameters.

### Parameter sweep: one factor at a time, shuffled run order (decided 7 Dec)
- **Say:**
  - The six optimization conditions run at every load, 5 runs each.
  - At 80 and 120 buildings, ten parameter conditions also run. Each one changes one parameter from the project value, and Baseline is the middle level:
    - fixed timestep 0.01 / **0.02** / 0.03 s;
    - solver iterations 2 / **6** / 12;
    - maximum allowed timestep 0.1 / **0.333** s;
    - sleep threshold **0.005** / 0.05;
    - joint break force ×0.5 / **×1** / ×2;
    - shake amplitude 0.25 / **0.5** / 1.0 m.
  - Within each scene, all (condition, run) pairs run in a shuffled order with a fixed seed (`OptimizationSwitchboard`).
  - Code: `ParameterOverrides` applies the levels. The conditions are set in `Tools/Earthquake/Set Up Optimizations`.
- **Why:**
  - The old `Settings` condition changed four parameters together. That shows the combined gain, not which parameter causes it. The rubric asks for every relevant parameter to be varied.
  - One factor at a time keeps the run count manageable: 250 runs instead of a full factorial design.
  - Runs drift slower during a session as the machine heats up. In the M3 order, every condition ran in one fixed block, so the drift biased the late conditions. Shuffling spreads the drift over all conditions.
- **Fixed on purpose (say why):**
  - Element granularity and building types stay fixed. They define the load per building, and the building count already varies the load.
  - Solver type and broadphase type stay at the project values; they are not part of this sweep.

### Parameter sweep results (7 Dec, 250 runs, shuffled, median of 5)
- Data: `Builds/Results` (the M3 runs are in `Builds/Results_M3`; the M3 charts are in git at commit 2843798). Charts: `Analysis/out/sweep_*.png`, `Analysis/out/profile/profiler_sweep_per_step_*.png`. Table: `Analysis/out/sweep_summary.csv`.
- Shake FPS at 120 buildings (80 in brackets); Baseline 3.8 (68):
  - fixed timestep 0.01 → 1.6 (3.7), 0.03 → 26.2 (121). At 80 buildings a 10 ms step alone starts the spiral of death: 21.8 steps per frame.
  - maximum allowed timestep 0.1 → 8.9 (68). It caps the catch-up steps (4.7 instead of 11.1 per frame). No effect at 80, where there is no spiral.
  - solver iterations 2 / 12 → 4.0 / 4.1; sleep threshold 0.05 → 3.9; break force ×0.5 / ×2 → 4.0 / 4.2: no real effect on FPS.
  - shake amplitude 0.25 → 6.2, 1.0 → 3.5: a weaker earthquake moves fewer bodies, so it costs less.
- Optimizations at 120: BudgetGovernor 32.3, All 30.1, Settings 22.4, WakeOnDemand 3.4, DebrisFreezer 3.7 (the last two only act outside the shake).
- **Explain (Profiler):** one physics step costs about 23 ms at 120 buildings for every parameter level (`profiler_sweep_per_step_120.png`). The parameters change the number of steps per frame, not the cost of a step. Even 2 → 12 solver iterations changes a step by only a few ms, because contact generation (narrowphase), not the solver, dominates the step.
- **Explain (behaviour trade-off):** the cheaper settings also change the collapse. Joints intact at the end (120 buildings): timestep 0.01 / 0.02 / 0.03 → 1.1 / 6.4 / 12.0 %; solver iterations 2 / 6 / 12 → 12.7 / 6.4 / 3.9 %. Less solver work per simulated second makes the joints softer, so they see smaller forces and break less. A faster setting is therefore not free: the buildings collapse less.
- **Explain (break force):** at ×2 almost no joints break at rest (120: 22 554 of 23 520 intact when the shake starts, against 19 282 at ×1). This supports the explanation of the 18 % loss at rest: the weak wall and beam joints are overloaded by gravity alone.
- **Caveat for the maximum allowed timestep:** capping the steps makes the simulation run slower than real time (slow motion) while the load is too high. The FPS gain is paid in simulated time.

### Per-body solver and sleep values leaked between conditions (found 7 Dec, fixed)
- **Say:** in the M3 runs, the first run after a `Settings` or `All` condition started with that condition's per-body values: 4 solver iterations and a 0.05 sleep threshold, instead of 6 and 0.005.
  - In M3 this hit run 1 of `WakeOnDemand` (after `Settings`) and run 1 of the next scene's `Baseline` (after `All`).
  - The switchboard now resets every body to the project values before each run.
- **Why:**
  - A Rigidbody copies `Physics.defaultSolverIterations` and `Physics.sleepThreshold` when it is created.
  - The scene's bodies are created before the switchboard's `Awake` restores the global defaults. So they still get the previous condition's values.
  - The new player logs every reset ("326 bodies had another condition's solver or sleep values" in Load_004). The line appears only right after `Settings` and `All`.
- **Effect:** only 1 of the 5 runs per affected cell was affected, and the tables use the median, so the M3 numbers barely move. The shuffled re-measurement does not have this problem.

## Solution options considered (presentation slide + report section)

Show the whole option space first, then why four were chosen.

**How games avoid or reduce the cost (from the Phase I research):**
- **Pre-baked or scripted collapse** (e.g. Battlefield 4 "Levolution"). No simulation cost, but the collapse looks the same every time.
- **Small-scale real-time destruction only** (walls and small objects). Keeps the body count low.
- **Own engine or server-side simulation** (Teardown, The Finals). Not plain Unity PhysX.
- **Custom voxel physics:** the Reddit mobile-game developer left PhysX and still got about 30 FPS with the CPU at full load.
- **Inside the engine:**
  - pre-fractured clusters;
  - bodies that sleep until hit;
  - debris lifetimes;
  - particles for small fragments.

**Optimizations evaluated for this project, ranked by effort:**

| # | Option | Effort | Targets | Decision |
|---|---|---|---|---|
| 0 | Cheaper physics settings (timestep, max steps per frame, solver iterations, sleep threshold) | minutes | every phase | done (`Settings`) |
| 1 | Wake on demand | ~1 h | intact | done (`WakeOnDemand`) |
| 2 | Debris freeze / cleanup | 2–3 h | after | done (`DebrisFreezer`) |
| 3 | Physics budget governor | 3–4 h | shake | done (`BudgetGovernor`, step cap instead of freezing distant debris) |
| 4 | Joint sparsification | 3–4 h, prefab work | every phase | future work |
| 5 | Particle debris | ~1 day | shake, after; moves cost to the GPU | future work |
| 6 | Chunk merging (clusters that split on break) | 2+ days, high risk | intact, early shake | future work |

**Why 0–3:** they are cheap, each targets a different phase, and together they cover the whole run. 4–6 change the building model or need runtime re-jointing, which did not fit before the presentation.

**At-rest joint loss options** (also considered, kept as a finding instead):
- raise break forces;
- more solver iterations;
- unbreakable joints for the first seconds;
- sleeping buildings (this is what WakeOnDemand does, and it removes the loss);
- a custom joint that does not break in compression.

## Changes from the Phase I plan (also send to the instructor before the final)

- **Buildings are hand-modelled prefabs placed by an editor generator, not a parametric spawner.** Only the experiment variables need to be parameters; a fixed layout is simpler and equally repeatable.
- **Load levels are 4/20/40/80/120 buildings, not 1/4/9/16/25.** The cost only becomes visible at higher counts.
- **CPU and GPU frame time were added to the measurements.** The brief asks for CPU and GPU usage.
- **The break force and solver iteration sweeps became optional.** The main variables are load and optimizations on/off.
- **Optimizations done:** physics settings, wake on demand, debris freeze, budget governor.
  - Joint sparsification, particle debris and chunk merging are future work if there is no time left.
- **The budget governor caps physics steps per frame instead of freezing distant debris.** Debris frozen during the shake would hang in the air while the ground moves.
- **Debris freeze runs only after the shake.** While the ground moves, nothing on it is still.
