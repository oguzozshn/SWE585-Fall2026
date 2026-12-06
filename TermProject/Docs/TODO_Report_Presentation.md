# To explain in the report and the presentation

Each item: what to say, and why it happened, so the reason is not lost before the report (due 22 Dec) and the presentation (Wed 9 Dec).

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

## Changes from the Phase I plan (also send to the instructor before the final)

- **Buildings are hand-modelled prefabs placed by an editor generator, not a parametric spawner.** Only the experiment variables need to be parameters; a fixed layout is simpler and equally repeatable.
- **Load levels are 4/20/40/80/120 buildings, not 1/4/9/16/25.** The cost only becomes visible at higher counts.
- **CPU and GPU frame time were added to the measurements.** The brief asks for CPU and GPU usage.
- **The break force and solver iteration sweeps became optional.** The main variables are load and optimizations on/off.
- **Optimizations done:** physics settings, wake on demand, debris freeze, budget governor.
  - Joint sparsification, particle debris and chunk merging are future work if there is no time left.
- **The budget governor caps physics steps per frame instead of freezing distant debris.** Debris frozen during the shake would hang in the air while the ground moves.
- **Debris freeze runs only after the shake.** While the ground moves, nothing on it is still.
