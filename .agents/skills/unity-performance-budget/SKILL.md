---
name: unity-performance-budget
description: |
  Measure before optimizing Unity runtime cost: frame budget, draw calls, GC allocations and memory ceilings, with a profiler-backed before/after. Use for frame drops, GC spikes, mobile/WebGL memory limits, or an optimization nobody can prove. Trigger on 'game stutters', 'FPS drops', 'draw calls too high', 'GC alloc every frame', 'WebGL out of memory'. Not unity-build-targets (artifact size and platform settings) or unity-headless-ci (running the build).
---

# Performance Budget

## Purpose

A number, a budget, and a measured delta. Done means: the metric moved and the frame time improved on the same scene, same build, same hardware.

**Not this skill:** artifact size and platform switches (`unity-build-targets`) or how the build is run (`unity-headless-ci`).

## Preflight

```bash
rg -n 'Camera\.main|GetComponent|FindObjects|GameObject\.Find|string\.Format|\+ "' Assets --glob '*.cs' | head -n 30
rg -n 'ProfilerRecorder|Profiler\.Begin|FrameTimingManager' Assets --glob '*.cs'
```

Record the baseline before touching code: build target, resolution, scene, hardware, and the numbers you will compare.

## Budget table

| Metric | Interactive 60 fps | Where it comes from |
|---|---|---|
| Frame time | ≤ 16.6 ms CPU and GPU | Profiler CPU/GPU modules, not the FPS counter |
| GC allocation in steady state | 0 B/frame | Profiler GC Alloc column, per frame |
| Draw calls | ≤ 150 for a prototype scene | Frame Debugger / Rendering stats |
| SetPass calls | ≤ 50 | Rendering stats |
| WebGL memory | ≤ 1.5 GB total, headroom for the browser | Memory Profiler, browser task manager |
| Physics | ≤ 1 ms with the scene's rigidbodies awake | Profiler Physics module |

## Workflow

1. **Fix the measurement**: one scene, one build, fixed resolution, profiler on a release-quality build (`Development Build` off for final numbers).
2. **Find the top cost**, not the most visible one: sort the profiler by total ms and self ms, and read GC Alloc per frame.
3. **Attack the allocation first** when the spike is periodic: boxed iterators, string concatenation in a HUD, `new` in `Update`, lambdas capturing locals.
4. **Attack batching second** when the cost is per-object: shared materials, GPU instancing, SRP batcher-compatible shaders, static batching for non-moving geometry.
5. **Attack overdraw third** for fill-rate pain: layered transparent particles (rain, fog, decals) are the usual culprits on integrated GPUs and WebGL.
6. **Re-measure with the same setup** and keep the before/after numbers in the PR.

## Gotchas

- `Camera.main` in `Update` does a tag lookup every frame; cache it.
- `FindObjectsByType<T>(FindObjectsInactive, FindObjectsSortMode)` is obsolete on Unity 6.6: pass no sort mode, and keep the call out of per-frame paths.
- A `foreach` over a `List<T>` is free, over a `Dictionary` allocates an enumerator; on a per-frame path use a cached array or index loop.
- `Debug.Log` in a hot path is not free even when the console filters it: the string is built first.
- Transparent rain/fog layers typically cost more fill rate than the whole scene geometry; shrinking particle size or count beats shader micro-optimization.
- WebGL has no threads and a hard memory ceiling: pooling matters more than any CPU micro-optimization, and one unbounded texture cache is enough to crash the tab.
- Optimizing without a baseline produces a rewrite and no evidence: if you cannot show before/after, you did not optimize.

## Verify

```csharp
// Keep a cheap in-game probe for the number you promised.
var rec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
Debug.Log($"[Perf] drawCalls={rec.LastValue} frameMs={Time.deltaTime * 1000f:0.0}");
```

Then compare the same scene before and after: frame time, GC Alloc per frame, draw calls, memory. Attach both numbers to the change.
