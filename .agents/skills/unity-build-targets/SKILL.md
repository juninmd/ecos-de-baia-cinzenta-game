---
name: unity-build-targets
description: |
  Ship player builds from one method per platform, with the compression, scripting backend and hosting that target actually needs. Use for Windows/WebGL builds, GitHub Pages hosting, build size regressions, or a web build that fails to load. Trigger on 'build WebGL for Pages', 'web build shows decompression error', 'build from command line', 'player size too big', 'IL2CPP vs Mono'. Not unity-headless-ci (how to invoke and read the run) or unity-performance-budget (runtime cost).
---

# Build Targets

## Purpose

One command per platform that produces a bootable artifact with the target's real constraints encoded in code. Done means: the artifact exists at a known path and starts on the target without manual settings.

**Not this skill:** invoking and parsing the headless run (`unity-headless-ci`) or measuring the frame (`unity-performance-budget`).

## Preflight

```bash
rg -n 'CompressionFormat|decompressionFallback|scriptingBackend|IL2CPP|ManagedStrippingLevel' Assets ProjectSettings --glob '*.cs' --glob '*.asset'
rg -n 'buildTarget|buildMethod|targetPlatform' .github/workflows/*.yml
rg -n 'EditorUserBuildSettings|BuildPipeline.BuildPlayer' Assets --glob '*.cs'
```

## Platform contract

| Target | Must be set in code | Failure if forgotten |
|---|---|---|
| Standalone Windows | scene list, product/company name, Mono or IL2CPP | ships the Editor's stale scene list |
| WebGL | `WebGLCompressionFormat.Gzip` + `decompressionFallback = true` for hosts without `Content-Encoding` headers (GitHub Pages) | browser fails with "Unable to parse Build/….framework.js.gz" |
| WebGL | no background threads, no `System.Threading` | runtime exception in the player only |
| Any | a `BuildFromCommandLine`-style method that reads `-buildTarget` and `-customBuildPath` | CI cannot reuse the menu item |

## Workflow

1. **Two entry points, one implementation**: `[MenuItem]` for humans, a static method for the CLI; both call the same `Build(BuildTarget, path)`.
2. **Set platform settings inside that method** (`PlayerSettings.WebGL.compressionFormat`, `decompressionFallback`, `SetScriptingBackend`), so the artifact does not depend on who pressed Build.
3. **Keep the output path stable** (`Builds/<Target>/`), ignored by Git, and assert the artifact exists after the build.
4. **Boot the artifact once.** A successful build log is not a running game: launch the player with a smoke flag, or serve the WebGL folder over HTTP and load it.
5. **Host the web build where its compression works.** Static hosts without custom headers need the fallback decompression path; anything else silently breaks only in the browser.
6. **Publish the artifact from CI**, not from a laptop, so the version and the build come from the same commit.

## Gotchas

- A build that reports success but produces no executable usually ran with an empty scene list or a build target that is not installed — check `Builds/<Target>` before trusting the log.
- IL2CPP builds need that module installed for the target; the Editor falls back or errors late, inside the player build step.
- IL2CPP roughly triples build time and changes crash behaviour; do not switch backends to chase a size problem you have not measured.
- WebGL cannot start threads: code that compiles fine fails at runtime with "threads are not supported".
- GitHub Pages serves `.gz`/`.br` without `Content-Encoding`, so default Brotli builds fail; either enable the fallback or disable compression, then verify by loading the deployed URL, not `file://`.
- `Builds/` in Git means every artifact binary is a merge conflict; keep it ignored and ship via release assets.
- A player launched with a screenshot/demo flag (`-ecosTour`-style) is the cheapest end-to-end check: it exercises scene load, input bootstrap and rendering in one run.

## Verify

```bash
Unity.exe -batchmode -projectPath . -executeMethod My.Editor.Build.CLI -buildTarget StandaloneWindows64 -logFile b.log
rg 'Build Finished, Result: Success' b.log && ls -l Builds/Windows/*.exe
# boot check (headless-ish): the player must exit 0 and write its artifacts
"Builds/Windows/Game.exe" -smoke -logFile player.log; echo $?; rg -i 'exception' player.log
# web: serve and open, never file://
python -m http.server 8080 --directory Builds/WebGL
```
