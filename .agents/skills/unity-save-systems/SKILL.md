---
name: unity-save-systems
description: |
  Design save data, checkpoints and schema migrations that survive updates, corrupt files and platform quirks. Use for save/load, autosave checkpoints, versioned save schemas, or saves that vanish in a WebGL build. Trigger on 'save game', 'checkpoint system', 'save file corrupted after update', 'JsonUtility dictionary', 'save lost on refresh'. Not unity-scene-authoring (scene content) or unity-build-targets (platform builds).
---

# Save Data and Checkpoints

## Purpose

A save that loads on the next build and fails safely. Done means: an old file loads through a migration, a truncated file falls back to the last good state, and the format is testable without opening a scene.

**Not this skill:** where the level comes from (`unity-scene-authoring`) or how it is built (`unity-build-targets`).

## Preflight

```bash
rg -n 'persistentDataPath|JsonUtility|File\.WriteAll|PlayerPrefs' Assets --glob '*.cs'
rg --files -g '*Save*.cs' -g '*Checkpoint*.cs' Assets
rg -n 'Save' Assets/**/*Tests*.cs
```

## Design

| Concern | Rule |
|---|---|
| Location | `Application.persistentDataPath`, one file per slot; `PlayerPrefs` for settings only |
| Format | `JsonUtility` for flat data; add Newtonsoft when you need dictionaries or polymorphism |
| Version | integer `schemaVersion` field first, plus a migration function per version step |
| Identity | stable string ids for entities; never serialize scene object references or `InstanceID` |
| Write | write to `<file>.tmp`, flush, then atomically replace the real file |
| Failure | unreadable or newer-than-build file → load last good slot and report, never throw into gameplay |

## Workflow

1. **Define the DTO in the domain layer** with only primitives and lists; add `schemaVersion` from day one.
2. **Migrate on load, in steps**: `while (data.schemaVersion < Current) MigrateOneStep(ref data);`. A migration that skips versions is a bug waiting for a real player.
3. **Write atomically** (temp + replace) and keep the previous file as a `.bak` before the first write of the session.
4. **Snapshot at checkpoints, not every frame**: a checkpoint records the minimal state and the id of where the player stood; restoring re-enters through that id.
5. **Test the format, not the scene**: EditMode tests for round-trip, default values, migration from the previous version and corrupt input.
6. **Flush on platforms that need it**: WebGL keeps the filesystem in IndexedDB; after writing, force a sync or the tab refresh loses the save.

## Gotchas

- `JsonUtility` silently drops dictionaries, interfaces and polymorphic fields: the save "works" and loads empty.
- `Application.persistentDataPath` differs per platform and per build id; never log or compare absolute paths across machines.
- Writing directly over the target corrupts the save when the process dies mid-write; temp + replace is the whole fix.
- If the schema version is higher than the build knows, refuse and keep the file — do not overwrite it with defaults.
- Saving a `Transform` position without the region/scene id restores the player inside a wall after a level edit.
- WebGL: `File.WriteAllText` succeeds and the browser may still drop it; call `PlayerPrefs.Save()`/`JS_FileSystem_Sync` after writes at checkpoint boundaries.
- Autosave on a timer inside `OnDestroy` loses the last minutes on a crash; save on the event that matters.

## Verify

```bash
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults r.xml -logFile t.log
rg -n 'SaveData' Assets/**/*Tests*.cs          # round-trip + migration + corrupt cases
```
Load a save written by the previous build, then a hand-truncated file, and confirm the game starts at the last checkpoint instead of failing.
