---
name: unity-cinemachine-cameras
description: |
  Build third-person, cutscene and look-on camera rigs with Cinemachine, including priorities, blends and follow targets driven by code. Use for follow cameras, camera jitter, cutscene handoff, or blends resetting after a hit. Trigger on 'Cinemachine', 'third person camera', 'camera blends back too fast', 'cutscene camera', 'camera follows a Rigidbody and jitters'. Not unity-scene-authoring (scene structure) or unity-performance-budget (frame cost).
---

# Cinemachine Cameras

## Purpose

One live camera, predictable handoffs, no jitter. Done means: the intended camera is live at every moment, and every transition is a blend you chose.

**Not this skill:** how the scene is built (`unity-scene-authoring`) or what the frame costs (`unity-performance-budget`).

## Preflight

```bash
rg -n 'Cinemachine' Packages/manifest.json                            # package version
rg -n 'using Unity\.Cinemachine' Assets --glob '*.cs' | head            # v3+ namespace
rg -n 'CinemachineBrain|CinemachineCamera|ThirdPersonFollow' Assets --glob '*.cs'
```

Read the installed package's `CHANGELOG.md` before using a member: names changed across major versions (`CinemachineVirtualCamera` → `CinemachineCamera`, `Depth` → `Priority`, `CinemachineBody` components renamed). The package number follows the editor version in current releases (`6.6.0` on Unity 6.6), so a bigger number is not automatically a breaking API.

## Workflow

1. **Brain on the render camera.** Exactly one `CinemachineBrain` on the `Main Camera`. No brain, no camera: everything else is inert.
2. **One `CinemachineCamera` per intent** (explore, combat, cutscene), each with its own follow target and body component (`CinemachineThirdPersonFollow` for over-the-shoulder).
3. **Select with `Priority`**, the highest wins. Do not enable/disable cameras per frame: flip priorities and let the brain blend.
4. **Choose the blend once**: `brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1.2f)` for general use, and a per-camera blend only when a shot needs a different feel.
5. **Drive it from code through a rig**, not by scattering references: a `CameraTargetRig` that copies player rotation, and a component that raises the cutscene camera's priority while the cutscene plays and restores it after.
6. **Test the handoff in Play mode**: log `brain.ActiveVirtualCamera` at each transition instead of eyeballing it.

## Gotchas

- Following a `Rigidbody` transform directly makes the camera jitter: follow a rig that moves in `LateUpdate`, or let the body component interpolate.
- `Time.timeScale = 0` freezes Cinemachine too; a pause menu that must keep the camera alive needs an explicit unscaled update.
- A cutscene that forgets to restore `Priority` leaves the gameplay camera dead for the rest of the scene — always restore in a `finally`-style path.
- Two cameras at the same `Priority` make the winner undefined; give every camera a distinct value.
- `CinemachineThirdPersonFollow` fights a head-look script that writes the same transform: one owner per rotation.
- Camera references wired by a scene builder must be assigned before the first frame, or the brain reports no active camera and the view stays on the default.
- Adding Cinemachine to a runtime asmdef requires `Unity.Cinemachine` in `references`; the Editor assembly needs it too if inspectors or builders touch it.

## Verify

```csharp
// Play mode probe: the live camera must be the one you expect at each step.
Debug.Log($"[Cam] {brain.ActiveVirtualCamera?.Name} p={cam.Priority}");
```

```bash
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults r.xml -logFile t.log
```
Then play the scene: walk, enter the cutscene, take a hit, and confirm the camera returns to the explore rig without a snap.
