---
name: unity-scene-authoring
description: |
  Decide between hand-authored scenes, prefabs and a script that builds the scene, and keep the result reviewable in Git. Use for procedural level or prototype builders, scenes that churn on every run, prefab variants, or wiring references from code. Trigger on 'scene keeps changing in git', 'build the scene from script', 'PrototypeSceneBuilder', 'missing prefab reference after reopen', 'scene is 1000 lines'. Not unity-asmdef-boundaries (assembly layout) or unity-cinemachine-cameras (camera rigs inside the scene).
---

# Unity Scene Authoring

## Purpose

One source of truth per scene. Done means: reopening the project, rebuilding, and running the scene produce the same objects and the same references.

**Not this skill:** which assembly the builder lives in (`unity-asmdef-boundaries`), or how the cameras behave (`unity-cinemachine-cameras`).

## Preflight

```bash
rg -n 'MenuItem|EditorSceneManager|SaveScene|InitializeOnLoad' Assets --glob '*.cs' | head -n 30
git log --oneline -5 -- Assets/**/*.unity
git diff --stat -- '*.unity'      # a scene that always shows a diff is generated
```

## Decision

| Situation | Author it as | Why |
|---|---|---|
| Level or prototype with repeatable structure | Editor script that builds the scene | reviewable as C#, regenerable, no 4000-line YAML diff |
| Hand-tuned art placement, lighting, one-off set dressing | Committed scene edited in the Editor | the human judgment is the artifact |
| Reusable object | Prefab (+ variants) | one GUID, many instances, prefab overrides are diffable |
| Tunable numbers (speeds, damage, timings) | `ScriptableObject` assets | diffable data, no scene churn |

A generated scene and a hand-edited copy of it must never coexist: pick one, and make the builder refuse to run over a scene it did not generate (marker component or name convention).

## Workflow

1. **Write the builder as an editor tool** with a `[MenuItem]` for humans and a static `Build()` for the build pipeline, both calling the same function.
2. **Create into an empty scene and save it explicitly**: `EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)` then `SaveScene(scene, path)`. Never build into whatever is open.
3. **Make it idempotent and deterministic**: seed every random range, derive names from data, avoid `Instantiate` without parent, and never depend on selection or the last opened scene.
4. **Wire references in one place**: build the object graph, then assign serialized fields (`cam.Follow = target`), rather than hoping the user drags and drops.
5. **Call it from the build.** A player build that starts from a stale committed scene ships stale content: run the builder at the start of the build method.
6. **Keep the runtime scene free of editor-only types.** Builder code goes to an Editor assembly (`#if UNITY_EDITOR` is a fallback, not a design).

## Gotchas

- Unity assigns a new `fileID` to every object a script creates, so a generated scene is a different file after each run. That is not drift to reconcile: it is why the scene should be treated as an artifact, and why `git checkout -- scene.unity` is a normal cleanup.
- Prefabs and materials created by a builder are ordinary assets with GUIDs; if they are not committed, the next run recreates them with new GUIDs and every reference in the scene breaks.
- `EditorSceneManager.MarkSceneDirty` + `SaveScene` inside a build method fights the build pipeline; build the scene, save it once, then start the build.
- A builder that reads the previous scene compounds state: run it twice and objects duplicate. Guard with an empty-scene start or a marker check.
- Generated scene YAML is huge and unreviewable: a PR touching 1000 scene lines is a red flag, a PR touching 30 builder lines is reviewable.
- `AssetDatabase.Refresh()` inside the builder can trigger a domain reload and kill the build; save assets after the graph is complete instead of refreshing per object.

## Verify

```bash
# build the scene twice and compare object counts, not bytes
Unity.exe -batchmode -quit -projectPath . -executeMethod My.Editor.SceneBuilder.Build -logFile build1.log
Unity.exe -batchmode -quit -projectPath . -executeMethod My.Editor.SceneBuilder.Build -logFile build2.log
rg -n 'objects|criados|created' build1.log build2.log
```
Then open the scene in the Editor, press Play, and confirm every reference resolves (no `Missing (Component)` in the Inspector).
