# CritterAR — design notes

## Goal of v1

Prove that a small character can live convincingly in a real room: it stands on real surfaces,
falls off edges, climbs onto real objects, is hidden by real objects, and is fun to steer.
Endless free play, no fail state.

## Key decisions

| Decision | Choice | Why |
| --- | --- | --- |
| Character | Original creature "Sprout", swappable prefab | Pokémon characters are Nintendo/The Pokémon Company IP; an official model could slot in later under licence. |
| Spawn trigger | Tap a detected horizontal surface | Works anywhere, no printed markers. |
| Real-world collision | AR planes (all iPhones) + LiDAR scene mesh (Pro iPhones) | Planes give tables and floors; the mesh gives the shape of objects to climb. |
| Scale | XR Origin scaled ×8 (`WorldScale`) | Creature is authored ~1 unit tall so PhysX and tuning behave; it appears ~12 cm tall. Gravity scaled to match. |
| Movement | Kinematic `CharacterController` + custom gravity | Platformer-style control: no tipping or sliding, precise jumps. |
| Climbing | Ledge detection (wall ray + top ray + headroom check), works mid-jump | Lets Sprout climb books, boxes and chair seats; a jump extends the reach. |
| Controls | Virtual joystick + JUMP/RUN/SPIN, camera-relative | Familiar console layout; gamepad and keyboard also supported. |
| Occlusion | `AROcclusionManager`, environment depth (LiDAR) | Real objects hide Sprout. |
| Render pipeline | Built-in | Simplest setup for AR Foundation on iOS; URP can come later for better shading. |

## How the pieces connect

```
AR Session
XR Origin (scaled ×8: WorldScale)
 ├─ ARPlaneManager ──► AR Plane prefab (MeshCollider)        ─┐
 ├─ Meshing: ARMeshManager ──► AR Mesh Chunk (MeshCollider)  ─┼─► the physical world
 ├─ ARRaycastManager ◄── ARPlacementController (tap to place) │
 ├─ EnvironmentManager (scan visibility, lowest floor)        │
 └─ Camera: ARCameraManager, AROcclusionManager               │
Sprout (prefab, Ignore Raycast layer)                         │
 ├─ CharacterController ◄────────────────────────────────────┘
 ├─ CritterMotor  (move, run, jump, gravity, ledge climb, fall reset)
 └─ CritterAnimator (procedural squash/bob/lean/spin; Animator params if rigged)
Game: GameController (flow + HUD) ── CritterInputHub (joystick/buttons/gamepad/keyboard → motor)
```

## Tuning (game units; 1 unit ≈ 12.5 cm real at scale 8)

| Parameter | Default | Real-world feel |
| --- | --- | --- |
| Walk / run speed | 1.8 / 3.8 u/s | ~22 / 48 cm/s |
| Jump height | 1.3 u | ~16 cm |
| Max climb height | 1.2 u | ~15 cm (a book stack; more with a jump) |
| Gravity feel | 0.6 | slightly floaty, toy-like |

## Roadmap

| Version | Scope |
| --- | --- |
| v0.1 | Scaffold (this): placement, physics, climbing, controls, placeholder creature |
| v0.2 | Beta-test fixes: hidden scan overlay (no flicker), landscape, photo button, LiDAR density 1.0, ground tilt + bump feel, smoothed occlusion |
| v0.3 | Shadow catcher so Sprout casts shadows on real surfaces; light estimation |
| v0.4 | Sprout modelled and rigged in Blender; animations (idle, walk, run, jump, climb, spin) |
| v0.5 | Sound effects, haptics, particle puffs on land/climb |
| v1.0 | Polish, TestFlight |
| Later | Enemies, collectibles, goals; more creatures; Android; glasses |

## v0.1 device test notes (21 Dec 2026)

- Compiled and ran first time on iPhone 17 Pro.
- Flicker and a green overlay: caused by the debug scan overlay (on by default) and by
  `ARPlaneMeshVisualizer` re-enabling plane renderers on every tracking change. Fixed in v0.2.
- Requests: landscape mode, screen capture, more sensitive ground (feel a carpet edge).
- A door that was opened stayed solid: ARKit keeps vertical planes and its LiDAR mesh is tuned for static
  scenes. v0.2 detects horizontal planes only and adds a Refresh button that rebuilds the LiDAR mesh.

## Open questions

- Automatic refresh: detect when the creature is blocked by geometry the live depth no longer sees
  (compare against the environment depth image) and clear just that mesh chunk.

- Does the LiDAR mesh stay accurate enough at table-top scale for small ledges (books, cups)?
- Should Sprout be able to grab vertical surfaces (wall-climb), or ledges only?
