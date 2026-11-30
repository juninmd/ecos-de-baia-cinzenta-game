---
name: unity-project-hygiene
description: |
  Keep a Unity project reproducible across clones, machines and CI: version pin, manifest modules, .meta coverage, LFS and ignore rules. Use when the editor opens with missing scripts, references break after a clone, packages warn about missing modules, or the repo shows phantom diffs. Trigger on 'Unity reimported everything', 'prefab references lost', 'missing .meta', 'ProjectVersion mismatch', 'CS0103 ScreenCapture'. Not unity-version-upgrade (moving to a new editor version) or unity-headless-ci (running Unity unattended).
---

# Unity Project Hygiene

## Purpose

A clone that opens with the same GUIDs, the same modules and the same editor. Done means: `git status` is clean right after opening the editor except for deliberately generated assets.

**Not this skill:** choosing a new editor version (`unity-version-upgrade`), or running Unity in a pipeline (`unity-headless-ci`).

## Preflight

```bash
git status --short
cat ProjectSettings/ProjectVersion.txt          # source of truth for the editor version
rg -n '"com\.unity\.modules' Packages/manifest.json
rg -n 'targetPlatform|target' .github/workflows/*.yml | head -n 20
comm -13 <(git ls-files 'Assets/**/*.meta' | sed 's/\.meta$//' | sort) <(git ls-files 'Assets/**' | grep -v '\.meta$' | sort) | head
```

The last command lists tracked assets with no tracked `.meta` — every line is a GUID that will change on the next clone.

## Workflow

1. **Pin one version everywhere.** `ProjectSettings/ProjectVersion.txt`, `UNITY_VERSION` in every workflow, and the editor opened by every developer must match. A mismatch silently upgrades the project on CI.
2. **Declare the engine modules the code uses.** `Packages/manifest.json` must list a `com.unity.modules.*` package for each optional engine module the project touches. A module DLL that exists on disk is not a reference.
3. **Version every `.meta`.** Missing `.meta` files mean new GUIDs per clone: scenes and prefabs lose references, and CI builds a different project than the developer.
4. **Ignore generated state.** `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `Builds/`, `*.csproj`, `*.sln`, `*.slnx`, `*.pidb.meta`. Nothing else belongs there.
5. **Write down one binary policy.** This repo commits binaries directly ([`docs/ASSETS.md`](../../../docs/ASSETS.md)); LFS is the alternative for projects where the bandwidth pays off. Mixing both — LFS rules in `.gitattributes` with no LFS in CI — costs a fetch per clone and gains nothing.
6. **Verify on a fresh clone.** `git clone --depth 1` + open the editor + `git status --short` must not show tracked file modifications.

## Gotchas

- `The name 'ScreenCapture' does not exist in the current context` (CS0103) means the *module package* is missing from `manifest.json`, not that the class was removed. Add `"com.unity.modules.screencapture": "1.0.0"`.
- The runtime assembly receives a restricted module set, while editor and test assemblies receive everything. A missing module fails only in the runtime asmdef — check the generated `Library/Bee/artifacts/**/<Assembly>.rsp` to confirm which modules were referenced.
- Opening the editor rewrites machine-local settings (`cloudProjectId`, `graphicsJobs`, quality `antiAliasing`, lights colour temperature). These are noise, not work: revert them instead of committing them.
- A project that builds scenes from an editor script rewrites fileIDs on every run, so the scene never stays commit-clean. Do not fight it by committing every regeneration — record the rule in the repo and revert before a release commit.
- `git add -A` on a repo holding hundreds of megabytes of binaries can block for minutes and leaves a stale `index.lock` if the process is interrupted. Stage by pathspec (`git add -- ':(glob)**/*.meta'`) and commit small pathspecs.

## Verify

```bash
git ls-files 'Assets/**' | grep -v '\.meta$' | sed 's/$/.meta/' | while read m; do git ls-files --error-unmatch "$m" >/dev/null 2>&1 || echo "sem meta: $m"; done
git status --short                                   # after opening the editor
rg -n 'UNITY_VERSION' .github/workflows/*.yml        # must equal ProjectVersion.txt
```
