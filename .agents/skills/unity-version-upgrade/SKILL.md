---
name: unity-version-upgrade
description: |
  Move a Unity project to a newer editor version without silently breaking packages, CI or the player. Use when bumping ProjectVersion.txt, opening a project made in an older editor, or when a package fails to compile after an editor update. Trigger on 'upgrade Unity', 'bump 6000.0 to 6000.x', 'TreeViewState obsolete error', 'project made in another version', 'serializedVersion changed'. Not unity-project-hygiene (day-to-day repo rules) or unity-headless-ci (running the editor unattended).
---

# Unity Version Upgrade

## Purpose

A project that opens, compiles, tests and builds on the new editor, with every version reference consistent. Done means: tests green, a player built, and the diff explained line by line.

**Not this skill:** keeping an already-migrated project clean (`unity-project-hygiene`), or the headless invocations themselves (`unity-headless-ci`).

## Preflight

```bash
cat ProjectSettings/ProjectVersion.txt                  # from-version + changeset
ls "/c/Program Files/Unity/Hub/Editor"                  # editors actually installed (Windows)
cat Packages/manifest.json
rg -n 'UNITY_VERSION' .github/workflows/*.yml           # must move with ProjectVersion.txt
```

Then read the target editor's recommended package versions — they are the compatibility contract:

```powershell
$m = Get-Content "C:\Program Files\Unity\Hub\Editor\<VER>\Editor\Data\Resources\PackageManager\Editor\manifest.json" -Raw | ConvertFrom-Json
$m.packages.PSObject.Properties | Where-Object { $_.Name -like 'com.unity.*' } | ForEach-Object { "{0} = {1}" -f $_.Name, $_.Value.version }
```

Before promising CI, confirm a container image exists for the target version (`unityci/editor` tags, or the game-ci matrix your workflow uses). A version the CI image does not have turns a green branch red.

## Workflow

1. **Pin the target.** Write `ProjectVersion.txt` with `m_EditorVersion` and `m_EditorVersionWithRevision: <version> (<changeset>)`; take the changeset from the official release page.
2. **Align packages first.** Set every package to the version the target editor recommends. Old pins are the usual cause of the next failure.
3. **Import headless and read the compiler output.** `Unity.exe -batchmode -quit -accept-apiupdate -projectPath . -logFile upgrade.log`. Package assemblies compile before project code, so fix package errors before believing a project error.
4. **Fix project code.** Convert obsolete APIs the new editor flags (see Gotchas) and keep the behaviour, not the signature.
5. **Re-serialize deliberately.** The editor rewrites `ProjectSettings/*`, URP assets and prefabs. Review that diff; revert machine-local noise.
6. **Prove it.** EditMode tests, a Windows build, and a smoke run of the player. A compile is not a game.
7. **Move every reference together.** `ProjectVersion.txt`, workflow `UNITY_VERSION`, README and build docs in one commit.

## Gotchas

- In a cross-stream jump (`6000.0` → `6000.6`) the editor is not LTS: assume API churn and read the release notes' "Changes" section before starting.
- Pinned `com.unity.inputsystem` 1.11.x does not compile on Unity 6.6: `TreeViewState`/`TreeViewItem` became generic (`CS0619`). Bump the package; do not patch `Library/PackageCache`.
- `Library/PackageCache` errors are never the project's code. Editing them is deleting evidence — fix the pin.
- `-batchmode -quit` exits `0` on success and writes `Exiting batchmode successfully now!`; a failed compile writes `Scripts have compiler errors.` and exits `1`. Check the log, not only the exit code.
- The editor writes new `serializedVersion` values and new fields into `ProjectSettings/*`. That is expected; unreviewed, it also re-stamps `cloudProjectId` and quality settings that belong to one machine.
- Upgrading does not fix missing `.meta` files: assets versioned without them keep regenerating GUIDs. Fix that in the same pass or the migration diff is unreviewable.
- Once the editor is open on the project it rewrites tracked settings on focus. Do migration commits from a batchmode-only window, or revert noise before staging.

## Verify

```bash
# compile + import
Unity.exe -batchmode -quit -accept-apiupdate -projectPath . -logFile up.log && rg -c ': error CS' up.log
# behaviour
Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults results.xml -logFile tests.log
Unity.exe -batchmode -projectPath . -executeMethod <BuildClass>.BuildFromCommandLine -buildTarget StandaloneWindows64 -logFile build.log
rg -n 'Build Finished, Result: Success' build.log
git diff --stat                                              # explain every file
rg -n 'UNITY_VERSION' .github/workflows/*.yml && cat ProjectSettings/ProjectVersion.txt
```
