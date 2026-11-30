---
name: unity-asmdef-boundaries
description: |
  Lay out assemblies inside a Unity project: one asmdef per feature, editor-only and test assemblies, and the reference edges between them. Use when compile times grow, a script cannot see a type, tests cannot reference runtime code, or an editor API leaks into a player build. Trigger on 'type or namespace not found in Unity', 'asmdef reference', 'editor script in build', 'tests cant see my classes', 'split assemblies'. Not unity-project-hygiene (versioning and modules) or unity-headless-ci (running the tests).
---

# Assembly Boundaries in Unity

## Purpose

Small, layered assemblies with explicit edges. Done means: any type is reachable from exactly one place, an editor API cannot reach the player, and a feature change recompiles only its own assembly.

**Not this skill:** what goes into Git (`unity-project-hygiene`) or how tests are executed (`unity-headless-ci`).

## Preflight

```bash
rg -l '"name":' Assets --glob '*.asmdef'
cat Assets/**/Scripts/*.asmdef
rg -n 'unity' Assets/**/*.asmdef | head -n 20   # external package references
```

For each asmdef record: `name`, `rootNamespace`, `references`, `includePlatforms`, and whether it is `autoReferenced`.

## Layering

| Layer | Assembly | May reference |
|---|---|---|
| Domain rules (no `UnityEngine` where possible) | `Game.Domain` | nothing |
| Runtime systems (player, combat, save, UI) | `Game.Runtime` | Domain, packages it truly uses |
| Editor tooling (builders, inspectors, menu items) | `Game.Editor` with `includePlatforms: ["Editor"]` | Runtime, Domain, `UnityEditor` |
| Tests | `Game.Tests.EditMode` / `.PlayMode` | the layer under test + `UnityEngine.TestRunner`, `UnityEditor.TestRunner` |

Edges point one way. Runtime never references Editor; a test assembly never becomes a dependency of runtime code.

## Workflow

1. **Split by feature, not by file type.** `Combat`, `Save`, `Investigation` each get an assembly when they have an API; a single `Scripts` assembly is fine until it is not.
2. **Make the reference list explicit and minimal.** Every reference is a compile dependency; `autoReferenced: true` on everything defeats the split.
3. **Name the namespace to match the assembly** (`rootNamespace`), so a type path predicts its assembly.
4. **Keep editor code in an Editor assembly** with `includePlatforms: ["Editor"]`; `#if UNITY_EDITOR` inside runtime code is a smell that hides the boundary.
5. **Reference test frameworks from test assemblies only** (`UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` precompiled reference), and mark them `includePlatforms: ["Editor"]` for EditMode.
6. **Prove the build still links.** A split that compiles in the Editor can still fail the player build if an editor-only API slipped into runtime code.

## Gotchas

- `The type or namespace name 'X' could not be found` after adding a file is usually a missing asmdef reference, not a missing `using`.
- Engine modules are not free: a runtime assembly gets only the modules the project declares, while Editor and test assemblies get all of them. `ScreenCapture`, `ImageConversion` and friends need their `com.unity.modules.*` package — see `unity-project-hygiene`.
- A cyclic reference cannot be fixed in code; extract the shared type into a third assembly both can reference.
- `Assembly-CSharp` (scripts outside any folder with an asmdef) references every `autoReferenced` asmdef and is referenced by none: anything placed there is permanently coupled.
- Test assemblies that reference a runtime assembly must also reference its package dependencies, or the test compile fails with a type-visibility error that points at the wrong file.
- Moving a `.cs` between assemblies changes no code but reorders initialization: `RuntimeInitializeOnLoadMethod` and static state now live in a different assembly load order.

## Verify

```bash
# player must build without editor assemblies
Unity.exe -batchmode -projectPath . -executeMethod <Build>.CLI -buildTarget StandaloneWindows64 -logFile build.log
rg ': error CS|error CS' build.log
# tests must still see runtime code
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults r.xml -logFile t.log
rg -n '"references"' Assets/**/*.asmdef    # every edge justified
```
