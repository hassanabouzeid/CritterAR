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
| v0.2 | First device test; tune speeds, jump, climb; fix any tracking/occlusion issues |
| v0.3 | Shadow catcher so Sprout casts shadows on real surfaces; light estimation |
| v0.4 | Sprout modelled and rigged in Blender; animations (idle, walk, run, jump, climb, spin) |
| v0.5 | Sound effects, haptics, particle puffs on land/climb |
| v1.0 | Polish, TestFlight |
| Later | Enemies, collectibles, goals; more creatures; Android; glasses |

## Open questions

- Does the LiDAR mesh stay accurate enough at table-top scale for small ledges (books, cups)?
- Should Sprout be able to grab vertical surfaces (wall-climb), or ledges only?

## v0.4 — rockets, sound, new HUD

- **LAND fixed.** It used to need ground within ~31 cm (real) below the hover-tug and silently did nothing
  higher up. Now it works from up to ~7.5 m: the craft descends quickly, then slows for touchdown. When it
  can't be used, the pill dims and tapping it explains why ("Fly over a surface to land").
- **Rocket.** The foam pellet is replaced by a rocket ~1.1 units long (Bulkbot is 1.36). It launches slowly,
  accelerates, and explodes on the first real surface (AR plane or LiDAR mesh) or prop it touches. The blast
  throws crates around. 1.1 s reload, shown as a ring on the ROCKET button. Works on foot and from the craft.
- **HUD.** Icon buttons with labels, an orange primary action per mode (JUMP / UP), press feedback, floating
  joystick (touch anywhere lower-left), BOARD/LAND pill that breathes when usable, hint pill that hides
  when empty, compact top bar.
- **Sound + haptics.** 14 synthesised effects (tools/make_sfx.py) plus iPhone haptic taps; the hover-tug
  hums, with pitch following its speed.

## v0.5 — Blender models
Bulkbot, the rocket ("Barrel Buster") and a cartoon explosion (star burst, fireball, smoke) modelled in
Blender (`Art/Blender/*.blend`, exported to `Assets/CritterAR/Art/Models`). The setup script uses the models
and falls back to primitives if a file is missing.

## v0.6 — retro palette, cartoon shader, hover ship
- **Palette:** red, blue, white, yellow and black everywhere (characters, ship, rocket, crates, HUD), slightly
  warm and softened like 1970s cel paint. Shared `Retro_*` materials; the Blender materials use the same names.
- **Look:** `CritterAR/RetroToon` shader: two-tone cel shading, crisp highlight, soft rim, ink outline.
- **Hover ship** replaces the fan tub: sleek anti-gravity hull with glowing pads, a hinged glass canopy and
  futuristic crescent wings. `ShipRig` animates them:
  - canopy opens when BOARD is tapped, closes once Bulkbot is in; opens again to let him out; closed when idle;
  - wings slide into the hull while UP or DOWN is held, out otherwise.
- New sounds: canopy (servo + hiss), wings (slide + clunk).
