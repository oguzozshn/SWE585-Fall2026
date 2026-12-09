# Yapılacaklar — to do before the final report (due 22 Dec)

Gaps against the grading rubric after the 250-run session (7 Dec). The report source is `Docs/Report_Draft.md`.

## 1. Scene screenshots — Experiment Design (35 %)

The rubric asks about "the quality of the setting and scene", but the report has no picture of the scene.

- [ ] Open `Assets/Scenes/Load_120.unity` and press Play.
- [ ] Take two screenshots: before the shake (standing buildings) and in the middle of the shake (buildings breaking). A third one at 4 buildings (`Load_004`) shows the load range.
- [ ] Save them as `Docs/img/scene_120_intact.png`, `Docs/img/scene_120_shake.png` (and `Docs/img/scene_004.png`).
- [ ] In `Report_Draft.md`, Section 2.1, replace the line *"[Figure to add: screenshot of the 120-building scene before and during the shake.]"* with:

  ```markdown
  ![Scene before the shake](img/scene_120_intact.png)
  *Figure X. The 120-building scene before the shake.*

  ![Scene during the shake](img/scene_120_shake.png)
  *Figure X. The same scene in the middle of the shake.*
  ```

## 2. Profiler window screenshot — Performance Evaluation (30 %)

The rubric asks "how effective is the profiler used". The numbers are in the report, but the Profiler window itself is not shown.

- [ ] Unity → Window → Analysis → Profiler.
- [ ] Profiler toolbar → Load → `Builds/Results/Profile/Load_120_Baseline.raw`.
- [ ] Pick a frame in the middle of the shake (a tall CPU spike, about 250–300 ms).
- [ ] Switch the lower pane to **Timeline**. The frame shows about 11 `FixedUpdate.PhysicsFixedUpdate` blocks one after the other: the spiral of death in one picture.
- [ ] Screenshot → `Docs/img/profiler_timeline_120.png`.
- [ ] Optional second shot: the same frame in **Hierarchy** view, sorted by Total, with `Physics.Simulate` and `Physics.PublishResultsStage` expanded.
- [ ] Optional comparison: open `Load_120_All.raw`, a shake frame shows only 1 physics step.
- [ ] In `Report_Draft.md`, Section 4.2, replace the line *"[Figure to add: Profiler window, Timeline view …]"* with the image and a caption.

## 3. Reddit link — Rationale (15 %)

- [ ] Section 1.2, last paragraph: find the link to the Unity developer whose collapsing apartment blocks forced a custom voxel engine (it was in the Phase I document), and replace *"[link to be added]"* with it, adding it to the reference list.
- [ ] If it cannot be found: delete that sentence.

## 4. "Why it matters" paragraph — Rationale (15 %)

- [ ] Add a short paragraph at the end of Section 1.1: a game has 16.7 ms per frame at 60 FPS and 33.3 ms at 30 FPS, and physics shares that CPU time with gameplay scripts, animation, AI and render preparation. Our 120-building scene needs 23 ms for one physics step alone, so even one step per frame would leave no time for anything else. Destruction is a feature that breaks the budget exactly at the moment the player is watching.

## 5. Reasons for the fixed physics settings — Experiment Design (35 %)

- [ ] Section 2.3, "Why some values stay fixed": add one sentence each for
  - **collision detection mode** (discrete): continuous detection prevents tunnelling of fast small bodies; our elements are large and slow compared to the step, so it would add cost without changing the collapse;
  - **contact offset** (0.01 m): it is tied to the 2 cm gaps between elements (Section 2.1), so changing it would change the building model itself;
  - **solver type** (PGS) and **broadphase** (sweep and prune): project-wide engine choices in Project Settings ▸ Physics (`m_SolverType: 0`, `m_BroadphaseType: 0`), not tuning parameters of the scene; comparing physics engine configurations is outside this study.

## 6. Length and format

- [ ] Check whether the course gives a page limit. The PDF is now 20 pages.
- [ ] If it must be shorter: move Appendix A, the reference URLs and Figures 11 and 13 out first.
- [ ] Renumber the figures after adding the screenshots.

## 7. After the edits

- [ ] Ask Claude to regenerate `Report_Draft.pdf` (the render script is not in the repository).
- [ ] Commit the report and the images.

## 8. Instructor e-mail (before the final submission)

- [ ] Send Atay Özgövde the updated plan and the reasons for the changes. The list is in Section 7 of the report ("Changes from the Phase I plan"). Claude can draft the e-mail.

## 9. Housekeeping

- [ ] Turn OneDrive sync back on. `Builds/Results/Profile` (about 1.9 GB of `.raw` files) will start to sync; exclude the `Builds` folder from OneDrive if that is not wanted.
