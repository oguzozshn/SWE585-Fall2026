# SWE 585 — Homework 3: Maze Escape

A third-person 3D maze escape game built with **Unity 6000.3.25f1** for SWE 585 (Fall 2026).

![Level layout](Docs/map-layout.png)

## Screenshots

| Overview | Player start |
| --- | --- |
| ![Overview](Docs/hero-overview.png) | ![Player start](Docs/game-start.png) |

| Key chamber and spike trap | Exit door and flame vent |
| --- | --- |
| ![Key chamber](Docs/key-room.png) | ![Exit door](Docs/exit-door.png) |

## Quick start

1. Open the `HomeWork3/MazeEscape` folder with Unity Hub using editor version **6000.3.25f1**.
2. Open `Assets/Scenes/MazeEscape.unity` (it is already registered in Build Settings).
3. Press **Play**.

## Controls

| Input | Action |
| --- | --- |
| `W A S D` / arrow keys | Move the player (camera relative) |
| Right mouse drag | Orbit the third-person camera |
| Mouse wheel | Zoom the camera in / out |
| `M` or the HUD button | Toggle the background music |
| `R` | Return the key to its starting chamber if it gets wedged in a corner |

## Game world

The game takes place on a walled stone maze on a grassy plateau. The maze has two main branches:
one leads to the golden key chamber through a deadly spike trap, the other leads to the exit door
through a flame vent and two patrolling guards. The key must be pushed all the way from its
chamber to the exit door.

```
#################
#...#K....#.....D
###.#.#.###.#.#.#
#.#.........#...#
#.#.#.###.###.#.#
#...#.......#.#.#
#.#.#########.#.#
#.#.....#.....#.#
#.#####.#.#####.#
#P..#.....#.#...#
#.#.#.###.#.#.###
#.#.......#.....#
#################

P = player start   K = key   D = door   # = wall
```

## Game objects and mechanics

### Player

- A capsule-shaped physics character controlled with a `Rigidbody` (rotation frozen). Movement is
  camera relative: the character walks in the direction the camera faces.
- The visual model is built from primitives (body, head, arms, legs and a cone hat) and turns to
  face the walking direction. A small bob animation plays while moving.
- The player is unarmed: touching an active trap or getting too close to a guard ends the round.

### Golden key

- A 0.9 m cube with a `Rigidbody`, a `BoxCollider` and a low-friction physics material, so it
  slides and tumbles realistically under forces, gravity and collisions.
- The player pushes the key simply by walking into it. The key glows with a pulsing point light so
  it can be found inside the maze.
- The key never gets picked up; it has to be shoved through the corridors. If it ever gets wedged
  into a tight corner, pressing `R` returns it to the starting chamber, so the round can always be
  completed.

### Exit door

- A wooden door frame at the far side of the maze with a red "locked" light.
- `KeyDoor.OnCollisionEnter` checks whether the colliding object belongs to the key. When the key
  hits the door, the door opens with a coroutine (the hinge swings), the light turns green and
  `GameManager.Win()` ends the round.
- The door is a normal collider (not a trigger), so the key physically collides with it.

### Spike trap

- A 4x4 grid of metal spikes on a base plate, placed in the only corridor into the key chamber.
- `SpikeTrap` runs a coroutine cycle: hidden -> warning blink -> spikes rise -> spikes exposed ->
  spikes sink. The kill trigger stays enabled but only kills while the spikes are up.
- The player has to wait for the spikes to sink before crossing on the way in and on the way out
  with the key.

### Flame vent

- A floor vent with three flame cones on the route to the exit door.
- `FlameTrap` runs a coroutine cycle: idle -> warning flicker -> flames grow -> flames on ->
  flames shrink. The flames block the corridor while active, and the kill trigger only kills
  during the active phase.

### Guards

- Two guards walk back and forth between fixed waypoints using a `GuardPatrol` coroutine.
- A red disc on the ground shows the danger radius. If the player gets inside the radius the
  guard catches them and the round ends.
- Guards patrol the long east-west corridor and the corridor turn that the key has to be pushed
  through, so the player has to time their movement around them.

### Background music

- A looping background track (original, generated procedurally for this project) plays through
  an `AudioSource`.
- It can be toggled with the `M` key or the on-screen **Music** button.

## Rules and win / lose conditions

- **Win:** push the golden key into the exit door. The key must physically collide with the door
  panel (`OnCollisionEnter`).
- **Lose:** touch an active spike trap, touch an active flame vent, or get too close to a guard.
- On win or death the game freezes and the end panel appears with **Play Again** and **Quit**
  buttons (bonus requirement), plus the elapsed time.
- There is no time limit; the timer is only for bragging rights.
- If the key gets stuck in a dead end, `R` resets its position.

## Assignment requirement coverage

| Requirement | Implementation |
| --- | --- |
| Third-person 3D maze platform with at least two paths | 17 x 13 cell maze with loops and two main branches (key route and exit route) |
| Player can move | `PlayerController` — Rigidbody, camera-relative WASD movement |
| Player can push the key | Key is a physics cube with low-friction collider and `Rigidbody` |
| Game ends when key and door collide | `KeyDoor.OnCollisionEnter` -> `GameManager.Win()` |
| Trap exists and moves periodically | `SpikeTrap` and `FlameTrap` coroutine cycles |
| Trap and guard can kill the player | `GameManager.KillPlayer` from trap triggers and guard proximity check |
| Background music (toggleable) | Looping `AudioSource`, `M` key and HUD button |
| Guard exists and moves periodically | `GuardPatrol` coroutine between waypoints + proximity kill |
| Coroutines and collision detection | Coroutines in traps, guards, door and end screen; `OnCollisionEnter` on the door and `OnTriggerStay` on traps |
| Game mechanics document | This README |

## Bonus features

- **+10% — another round GUI:** the end panel appears on both win and death with **Play Again**
  and **Quit** buttons (plus the round time).
- **+10% — Unity Asset Store assets:** not claimed. All visuals are primitive-based models with
  procedurally generated textures, and the music is generated from scratch, so the project has no
  third-party asset dependencies.

## Project structure

```
HomeWork3/
  MazeEscape/                  Unity project
    Assets/
      Audio/BackgroundMusic.wav
      Editor/MazeSceneBuilder.cs        Builds the scene from code
      Editor/MazePreviewCapture.cs      Renders documentation screenshots
      Editor/MazeSceneValidator.cs      Checks all serialized references
      Editor/MazePlayModeSmokeTest.cs   Play-mode check for traps, guards and the win path
      Editor/MazeDeathSmokeTest.cs      Play-mode check for the trap kill path
      Generated/                        Generated materials, textures, meshes
      Scenes/MazeEscape.unity
      Scripts/
        GameManager.cs
        PlayerController.cs
        ThirdPersonCamera.cs
        KeyObject.cs
        KeyDoor.cs
        SpikeTrap.cs
        FlameTrap.cs
        GuardPatrol.cs
        MusicManager.cs
        HudController.cs
  Docs/                        Documentation images
  README.md
```

## Rebuilding the scene (optional)

The scene is generated by an editor script so it can be reproduced:

- `Maze Escape > Rebuild Demo Scene` — rebuilds the maze, objects, UI and lighting.
- `Maze Escape > Validate Scene` — verifies that every serialized reference is wired.
- `Maze Escape > Capture Preview Images` — re-renders the images in `Docs/`.

The headless play-mode checks can be run from the command line:

```powershell
Unity.exe -batchmode -projectPath "<repo>/HomeWork3/MazeEscape" `
  -executeMethod MazeEscape.EditorTools.MazePlayModeSmokeTest.Run -logFile smoke.log

Unity.exe -batchmode -projectPath "<repo>/HomeWork3/MazeEscape" `
  -executeMethod MazeEscape.EditorTools.MazeDeathSmokeTest.Run -logFile death.log
```

## Video

The submission video (under 3 minutes) shows the game scene and demonstrates each grading item:

1. The maze layout (aerial camera / player start).
2. Movement and the spike trap cycle in the key chamber.
3. Pushing the key and the guards on the route.
4. The flame vent cycle and the key colliding with the door (win).
5. Music toggle and the end panel with **Play Again** / **Quit**.
6. A death by trap and by guard, showing the same end panel.
