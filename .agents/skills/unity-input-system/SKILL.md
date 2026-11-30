---
name: unity-input-system
description: |
  Structure input with the Input System package: action assets, a single facade the gameplay reads, rebinding and device support. Use for movement, combat buttons, gamepad support, or input that breaks after a player settings change. Trigger on 'Input System vs legacy input', 'Keyboard.current is null', 'keyboard does nothing in build', 'add gamepad support', 'rebind keys'. Not unity-asmdef-boundaries (assembly wiring) or unity-cinemachine-cameras (camera feel).
---

# Unity Input System

## Purpose

Gameplay asks for intents, not devices. Done means: the same action works from keyboard, mouse and gamepad, and every consumer reads it from one place.

**Not this skill:** assembly references (`unity-asmdef-boundaries`) or camera response (`unity-cinemachine-cameras`).

## Preflight

```bash
rg -n 'inputsystem' Packages/manifest.json
rg -n 'activeInputHandler' ProjectSettings/ProjectSettings.asset    # 1 legacy, 2 new, 3 both
rg -n 'UnityEngine\.InputSystem|Input\.Get' Assets --glob '*.cs' | head -n 20
rg --files -g '*.inputactions' Assets
```

`activeInputHandler: 2` means only the new backend runs: any `Input.GetAxis` left in the code throws at runtime, not at compile time.

## Workflow

1. **One facade.** A single class (e.g. `GameInput`) owns the `InputActionAsset` and exposes intents: `Move`, `Attack`, `Dodge`, `Interact`, `ToggleDossier`. Gameplay code never imports `UnityEngine.InputSystem`.
2. **Actions asset for anything the player can change.** Map bindings live in `.inputactions` (keyboard+mouse, gamepad), so a rebind or a new device is a data change.
3. **Polling for developer keys only.** `Keyboard.current?.f1Key.wasPressedThisFrame` is acceptable for a debug overlay; it is not a control scheme.
4. **Subscribe in `OnEnable`, unsubscribe in `OnDisable`**, and enable/disable the whole asset with the same lifecycle as the object that reads it.
5. **Rebinding through the API**, not by editing JSON: `action.PerformInteractiveRebinding().OnComplete(...).Start()`, and persist overrides with `SaveBindingOverridesAsJson`.
6. **Test with a fake.** PlayMode tests use `InputTestFixture` (or a hand-written `IGameInput`), so CI never depends on a real device.

## Gotchas

- `Keyboard.current` is `null` in `-batchmode` and on machines with no keyboard device reported; always `?.` and treat missing input as "no input", never as an exception.
- Adding a script that uses the new backend to an asmdef requires `Unity.InputSystem` in `references`; the compile error points at the `using`, not at the asmdef.
- Pinned `com.unity.inputsystem` 1.11.x does not compile on Unity 6.6 (`TreeViewState`/`TreeViewItem` became generic); bump to the editor's recommended version.
- Reading input in `FixedUpdate` misses presses between physics steps: sample in `Update`, buffer the intent, consume it in `FixedUpdate`.
- A UI button and an action bound to the same click both fire; UI input module and gameplay actions must not share a control path silently.
- Actions enabled in two places double-fire callbacks; ownership belongs to the facade alone.

## Verify

```csharp
// Guarded sampling: legal in batchmode and in the player.
if (Keyboard.current is { } kb && kb.f1Key.wasPressedThisFrame) ToggleHelp();
```

```bash
Unity.exe -batchmode -projectPath . -runTests -testPlatform PlayMode -testResults r.xml -logFile t.log
```
Then play with keyboard, mouse and a gamepad and confirm one intent per control, with no double-trigger from UI.
