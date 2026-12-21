# CritterAR

An augmented-reality game for iPhone: scan a room, tap a table, and a small creature called
**Sprout** comes to life on it. Drive Sprout with a joystick: walk, run, jump, climb onto real
objects, hop down off the table and explore the floor. Real surfaces are physical, and real objects
hide Sprout when it walks behind them.

Version 1 is endless free play. Enemies, collectibles and goals come later.

Sprout is an original character. The character slot is a swappable prefab, so a licensed model
can replace it later without touching gameplay code.

## Status

- **v0.1** ran on iPhone 17 Pro on the first build (21 Dec 2026).
- **v0.2 (beta test):** scan overlay hidden by default (fixes the green overlay / flicker), steadier
  occlusion, portrait + landscape, Photo button (saves to Photos), finer LiDAR mesh and ground feel
  (Sprout tilts with the surface and reacts to small bumps such as a rug edge).

## Stack

| Part | Version |
| --- | --- |
| Unity | 6000.3.28f1 (6.3 LTS), built-in render pipeline |
| AR Foundation / Apple ARKit XR Plugin | 6.2.0 |
| Input System / uGUI | 1.20.1 / 2.0.0 |
| Xcode | 26.5 |
| Test device | iPhone 17 Pro (LiDAR) |

## Repository layout

```
CritterAR-Unity/                    Unity project
  Assets/CritterAR/
    Scripts/AR/                     WorldScale, placement, environment colliders
    Scripts/Character/              CritterMotor (physics), CritterAnimator
    Scripts/Controls/               joystick, buttons, input hub (touch + gamepad + keyboard)
    Scripts/Game/                   GameController (game flow, HUD)
    Editor/                         one-click setup menu, Xcode 26 workaround
    Art/Materials/  Art/Models/     generated materials; exported creature models (FBX/GLB)
    Prefabs/  Scenes/  Audio/
art-source/                         Blender files (.blend) - source of the creature
docs/                               design, test notes
Builds/                             Xcode exports (not committed)
```

## Setup

1. Open `CritterAR-Unity` in Unity Hub with **6000.3.28f1**. First import takes a few minutes.
2. Menu **CritterAR → 1. Configure Project**. Accept the restart prompt if Unity asks, then run it once more.
3. Menu **CritterAR → 2. Build Game Scene**.
4. **File → Build Profiles → iOS → Build** into a new folder under `Builds/`.
5. Open `Unity-iPhone.xcworkspace` (or `.xcodeproj` if there is no workspace), choose your
   Personal Team under Signing & Capabilities, select the iPhone and **Run**.

## Controls

| Action | Touch | Gamepad | Editor keyboard |
| --- | --- | --- | --- |
| Move (camera-relative) | Left joystick | Left stick | WASD |
| Run (toggle on touch) | RUN | Right trigger / L1 | Left Shift |
| Jump | JUMP | A / Cross | Space |
| Spin | SPIN | X / Square | E |
| Climb | Push into a ledge, or jump at a higher one | | |
| Move Sprout elsewhere | Re-place, then tap a surface | | |
| Show/hide the scanned surfaces (debug) | Scan | | |
| Take a photo (saved to Photos, HUD hidden) | Photo | | |
| Rescan after the room changed (door opened, chair moved) | Refresh | | |

## Known issues and workarounds

- **Xcode 26 linker assertion** `(it != _dylibToOrdinal.end())`: the ARKit plug-in adds `-ld64`.
  `Editor/RemoveLd64Flag.cs` strips it after every export.
- **Free Apple ID signing** expires after 7 days; re-run from Xcode.
- First launch on a new phone: Settings → General → VPN & Device Management → trust the
  developer certificate (needs internet; turn off VPN/DNS filters).
