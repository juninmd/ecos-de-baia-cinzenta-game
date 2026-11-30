---
name: unity-headless-ci
description: |
  Drive the Unity editor without a human: import, compile, run EditMode/PlayMode tests, build players and read the result from logs. Use for batchmode commands, GameCI workflows, license activation failures, or when a pipeline step hangs with no output. Trigger on 'run Unity tests in CI', 'batchmode exits 0 but nothing built', 'Machine bindings dont match', 'unity-builder skipped', 'parse EditMode results'. Not unity-version-upgrade (changing editor versions) or unity-build-targets (per-platform build settings).
---

# Unity Headless CI

## Purpose

A command a machine can run that ends with a trustworthy verdict: compiled, tests passed, player built — or a log line that says exactly why not.

**Not this skill:** the upgrade itself (`unity-version-upgrade`), or what a platform build should contain (`unity-build-targets`).

## Preflight

```bash
command -v Unity || ls "/c/Program Files/Unity/Hub/Editor"/*/Editor/Unity.exe
cat ProjectSettings/ProjectVersion.txt                 # the editor must match
ls "$LOCALAPPDATA/Unity/Editor/Editor.log" 2>/dev/null  # GUI runs, different from -logFile
```

## Workflow

1. **Always give it a log file** and a known-good project path: `-logFile <abs path>`. Without it you lose the reason.
2. **Pick the job:** import/compile (`-batchmode -quit`), tests (`-runTests -testPlatform EditMode|PlayMode -testResults <xml>`), build (`-executeMethod <Class.Method> -buildTarget <Target>`).
3. **Wait on the process, not the launcher.** Unity's bootstrapper spawns a child and exits; `Start-Process -Wait`, `&` and `$LASTEXITCODE` can return before the work is done. Poll for `Unity.exe` (or the log's final marker) and give up after a bounded timeout.
4. **Read the verdict from the log**, then from the artifact: `Exiting batchmode successfully now!`, `Scripts have compiler errors.`, `Build Finished, Result: Success.`, and `test-run` totals in the XML.
5. **Fail loud on a skipped build.** A workflow that "skips" because a secret is missing is green and lying; make the skip an explicit warning with a link to the setup doc, and state in the PR that CI did not build.

## License

- `Unity_lic.ulf` is bound to the machine that generated it (`MachineBindings`). On a runner it fails with `Machine bindings don't match`.
- Online activation needs `UNITY_EMAIL` + `UNITY_PASSWORD` (plus serial or license file). A Google/SSO account has no password — use a dedicated account with email + password.
- Gate the Unity jobs on those secrets so the pipeline does not fail on someone else's account problem, and print one warning that names the missing secret.

## Gotchas

- `-batchmode` alone does not quit; without `-quit` the runner waits until the timeout.
- `-nographics` is fine for import and tests, but anything that renders (screenshots, URP shader compilation checks, play-mode camera tests) needs the graphics device. If a rendering test goes black, remove the flag first.
- Running two editors on the same project corrupts `Library/` and leaves `.git/index.lock`-style stalls; serialize jobs, never parallelise the same project.
- Unity writes `Library/` on every run. Cache it in CI keyed by `Packages/**` + `ProjectSettings/**`, and cache LFS separately.
- A missing optional engine module fails only the runtime assembly, and only when that code compiles — see `unity-project-hygiene`.
- The editor exit code is `0` for "ran and quit", including builds it decided to skip. Parse the log line, do not trust the code alone.
- Install the Linux editor in containers, but the `unityci/editor:<version>-<module>-<tag>` image must exist for the exact version; versions released days ago may lag.

## Verify

```bash
# import + compile
"$UNITY" -batchmode -quit -accept-apiupdate -projectPath "$PWD" -logFile "$PWD/compile.log"
rg --count ': error CS' compile.log; rg 'Exiting batchmode successfully now' compile.log

# tests (EditMode)
"$UNITY" -batchmode -projectPath "$PWD" -runTests -testPlatform EditMode -testResults "$PWD/results.xml" -logFile "$PWD/tests.log"
python -c "import xml.etree.ElementTree as E;r=E.parse('results.xml').getroot();print(r.get('total'),r.get('passed'),r.get('failed'))"

# build
"$UNITY" -batchmode -projectPath "$PWD" -executeMethod My.Editor.Build.CLI -buildTarget StandaloneWindows64 -logFile "$PWD/build.log"
rg 'Build Finished, Result: Success' build.log
```
