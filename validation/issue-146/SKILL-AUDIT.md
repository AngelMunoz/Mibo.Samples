# Issue #146 stack: skill and directive audit

Audit date: 2026-12-18. Stack state: PRs #147, #148, #149 in stack #150. Top commit: `2bd6123`. Working tree is clean.

This is a fact report. No stack code changed in this audit.

## How the audit was done

I checked the stack diff (`main..feat/146-agent-bridge`, 52 files, +7054/-1308) against:

- `Mibo/AGENTS.md`
- `Mibo/.agents/skills/fsharp-performance-types`
- `Mibo/.agents/skills/fsharp-idiom-review`
- `Mibo/.agents/skills/fsharp-function-parameters`
- `Mibo/.agents/skills/fsharp-failure-paths`
- `Mibo/.agents/skills/fsharp-combinators-and-denesting`
- `Mibo/.agents/skills/fsharp-module-shape`
- `Mibo/.agents/skills/fsharp-signature-files`
- The remaining skills in `Mibo/.agents/skills`.

Three read-only agents audited the input layer, AgentBridge, and the hosts/renderers. I verified counts and key claims with git and the built test suites.

## Hard facts by feedback area

| Area | Fact | Status |
| --- | --- | --- |
| Added `private` annotations | 0 added lines contain `private` in the stack diff. | Clean after commits `7bf6e9a`, `24018b6`, `2bd6123`. |
| XML docs in `.fs` | 218 added `///` lines across 13 `.fs` files. | Violates the new docs rule. |
| Internal types in `.fsi` | 27 internal declarations, including 11 internal types. | Not consumer API. Mostly host plumbing. Some exposure is unnecessary or test-only. |
| Module shape | `AgentServer` is 1775 lines (1632–3406). `InputOverlay` is 365 lines (110–474). `createService` holds the polling loop in an object expression. | Violates `fsharp-module-shape`. |
| Hot-path collections | `InputMapper.createService` and `buildActions` update F# `Set`/`Map` in per-frame loops. One rewrite exists only as an uncommitted prototype. | Violates `fsharp-performance-types` and AGENTS.md. |
| Function parameters | Many new functions exceed three curried parameters or tuple arity. Examples: 10-argument `PostProcessDrain.apply`, 8-argument `buildActions`, 6-argument `AgentServer.UpdateStats`, 6-argument `CompleteStep`. | Violates `fsharp-function-parameters`. |
| Failure paths | Startup parsing raises instead of returning `Result`. Several validators return `Result<_, string>`. Broad exception catches exist. | Violates `fsharp-failure-paths` and `fsharp-idiom-review` #11. |
| Nested matches | `AgentInput.parseOp`, `handleConnection`, and `parseHead` nest `match`/`bind` pyramids. | Violates `fsharp-combinators-and-denesting`. |
| Tests for new features | No tests reference `AgentBridge`, `AgentServer`, `AgentOptions`, `withAgent`, `InputOverlay`, `OffscreenScreenshot`, or `useRenderTargetScreenshots`. | Major coverage gap. |
| Build and tests | Mibo: 1662 passed, 1 skipped. Visual suites: 6/6 each. Samples: 388 passed. | Green. |

## XML documentation counts

Added `///` lines in `.fs` files:

| File | Lines |
| --- | ---: |
| `src/Mibo.Core/InputOverlay.fs` | 104 |
| `src/Mibo.Core/AgentBridge.fs` | 34 |
| `src/Mibo.Core/Input.fs` | 20 |
| `src/Mibo.MonoGame/Diagnostics.fs` | 17 |
| `src/Mibo.Mvu/Elmish.Program.fs` | 11 |
| `src/Mibo.Raylib/Diagnostics.fs` | 9 |
| `src/Mibo.Core/InputMapper.fs` | 8 |
| `src/Mibo.Adaptive.Mibo/AdaptiveProgram.fs` | 6 |
| `src/Mibo.Adaptive.Mibo/Adaptive.Headless.fs` | 4 |
| `src/Mibo.Core/GameConfig.fs` | 2 |
| `src/Mibo.Mvu/Elmish.ProgramTypes.fs` | 1 |
| `src/Mibo.Raylib.VisualTests/VisualSmokeTests.fs` | 1 |
| `src/Mibo.MonoGame.VisualTests/VisualSmokeTests.fs` | 1 |

Some docs are duplicated in `.fsi`. Some are missing from `.fsi` (for example, `attachDeltas`). The two visual test files have no `.fsi`.

## Internal surface

The stack adds 27 internal declarations in `.fsi` files. They include 11 internal types:

- AgentBridge: `AgentStartup`, `AgentStepResult`, `AgentStepReply`, `StepRequest`, `AgentControlMsg`, `ScreenshotReply`, `ScreenshotWaiter`, `AgentServer`.
- Input: `InputOverlayOp`, `InputOverlay`.
- MonoGame diagnostics: `OffscreenScreenshot`.

These types do not flow to package consumers. They are `internal` and the host assemblies use `InternalsVisibleTo`. They are not test-only types: the hosts and AgentBridge use them for cross-assembly plumbing.

Other internal exposures are weaker:

- `InputMapperDeltas.buildActions` is used only by `SharedTests` (10 call sites). It is not used by another production assembly.
- `currentOffscreenTarget` is used only inside `Mibo.MonoGame`. It does not need a `.fsi` entry.
- `useRenderTargetScreenshots` is public, but only the two MonoGame host assemblies call it.
- `AgentBridge.fsi` exposes workflow types and members that no other project or test uses: `resolveWith`, `AgentStepResult`, `AgentStepReply`, `ScreenshotReply`, and several `StepRequest` and `ScreenshotWaiter` members.

The new code has no test-only internal types. The main test gap is that no new test covers the new public or host behavior.

## Module shape

Violations from the audits:

- `src/Mibo.Core/AgentBridge.fs:1632-3406`: `AgentServer` is a 1775-line class that holds state, routing, auth, parsing, and lifecycle logic. There is no `IAgentServer` contract and no `create` factory. `handleConnection` alone is about 928 lines.
- `src/Mibo.Core/InputOverlay.fs:110-474`: `InputOverlay` holds all overlay logic in its constructor and members. There are no plain module functions and no light `create` wrapper.
- `src/Mibo.Core/InputMapper.fs:220-289`: `createService` contains the polling algorithm in its object expression. It duplicates the builder used by delta subscriptions.
- `src/Mibo.MonoGame/Diagnostics.fs`: `OffscreenScreenshot` owns target, batch, blit, and capture logic in a class.
- The four hosts duplicate helper logic: control draining, screenshot draining, stats publishing, PNG writing, and failure cleanup. The copies have already diverged.

## Performance facts

Benchmark input: 64 key actions, 16 combos, 4 mouse actions, 4 gamepad actions, 26 keys. Release build. Median of 15 timed calls after 10 warm calls. The harness is temporary and is not in the stack.

| Code | Bytes per call | Median time |
| --- | ---: | --- |
| `createService.Update` (current stack) | 103,632 B | 82.9–132.3 µs |
| `buildActions` (current stack) | 101,424 B | 64.1–109.6 µs |
| `createService.Update`, mutable prototype | 71,408 B | 114.3–138.2 µs |
| `buildActionsCore`, mutable prototype | 75,896 B | 134.3–149.8 µs |
| legacy `buildActions` boundary, prototype | 112,632 B | 177.8–192.4 µs |

The prototype reduced allocations by about 31% for `createService.Update` and 25% for `buildActionsCore`. Timing did not show a stable win. Most remaining bytes come from the immutable `Set`/`Map` fields that `ActionState` requires. The prototype was reverted and is not in the stack.

A second audit harness with a smaller 16-action map reported 7,928 B and 4.94 µs before, and 3,629 B and 2.83 µs with scratch reuse and no combo-state dictionary. That change also needs behavioral verification.

## Highest-impact audit findings

### Correctness and failure paths

1. `Mibo.MonoGame/Graphics2D/Renderer2D.fs:2289`: post-process `finally` resets to the back buffer. This undoes the new Vulkan screenshot target after a 2D post-process pass.
2. `Mibo.Core/AgentBridge.fs:32-39`, `1670-1678`: invalid `AgentOptions` values throw or silently clamp. `parsePort` and `resolveWith` throw on bad flags/environment values.
3. `Mibo.Adaptive.Mibo/Adaptive.Headless.fs:243-247` and the two adaptive hosts: with `StartPaused`, the hosts can draw `runner.Frame` before the first `Step`. That frame is not guaranteed valid.
4. Startup work outside cleanup guards: `Initialize`, `new AgentServer`, and audio/window setup can throw and skip disposal.
5. `Mibo.Raylib/Diagnostics.fs:73-84`: a failed PNG export throws before a `try/finally` releases the native pointer.
6. `Mibo.Core/InputOverlay.fs:404-430`: `TryEnqueue` can return `true` after `Dispose` clears the queue. It cannot distinguish null, empty, full, or disposed failures.

### API size and parameter shape

1. Function-parameter violations: `PostProcessDrain.apply` (10 args), `buildActions` (8 args), `AgentJson.writeStats` (8), `AgentServer.UpdateStats` (6), `CompleteStep` (6), `CompleteScreenshots` (5), `AgentServer` constructor (4). Several helpers are curried without partial-application call sites.
2. `captureScreenshotPng` returns `struct (byte[] * int * int)`. The same applies to the new internal capture helpers. A record is the better shape.
3. `parseRequestLine` returns four strings in a `Result`. `driverLease` stores a triple. Records would name those values.
4. `AgentBridge` has several `Result<_, string>` parsers (`AgentPaths`, `AgentQuery`, `AgentInput`). `StepError` and `ScreenshotError` also carry raw strings. The audit recommends typed error unions.

### Performance and hot paths

1. `InputMapper.createService` and `buildActions` still use mutable `Set`/`Map` updates. This is the issue that started the review.
2. `runOneStep` is a local closure inside `Update`/`while` in all four hosts. It captures per-frame state and allocates each frame.
3. `capturePng` and `captureToPath` are closures created every `Draw` in the two MonoGame hosts.
4. Vulkan captures use an offscreen target and blit every frame when the bridge or profiler exists. This includes frames with no screenshot request.
5. `Map.tryFind` is called in the `buildActions` pressed/released loops. Each hit allocates `Some`.
6. Action-keyed `HashSet`/`Dictionary` prototypes use default .NET equality. That differs from `Set` structural equality for array keys.

### Code shape and tests

1. `AgentServer.handleConnection` is a large nested function. It mixes auth, parsing, routing, and responses.
2. `AgentInput.parseOp` nests six `optionalAnalog` binds in the gamepad axis branch.
3. `InputOverlay.mouseClick` repeats nested `ValueOption` matches.
4. `AgentServer` and `InputOverlay` do not follow the service-module pattern. They are not light wrappers.
5. Tests cover `ActionState.mergeEdges`, parsing, and screenshot output. Tests do not cover the bridge endpoints, SSE, driver lease, overlays, or Vulkan screenshot path.

## Recommended order to tackle the stack

Do not merge the current PRs yet.

1. **Input layer first**: complete the InputMapper rewrite. Use mutable `HashSet`/`Dictionary` for per-frame state, convert once at the end. Move the builder into plain module functions. Make `createService` a light wrapper. Replace internal test hooks with public-behavior tests. Measure.
2. **Docs and surface**: remove the 218 XML doc lines from `.fs`. Add the missing docs to `.fsi`. Hide unused internals. Shrink `AgentBridge.fsi`. Keep only cross-assembly internals that hosts require.
3. **Correctness fixes**: fix the post-process target reset, startup cleanup, adaptive initial frame, input-overlay disposal race, and Raylib PNG cleanup.
4. **Host cleanup**: remove per-frame closures, gate Vulkan capture on pending screenshots, fix duplicated helpers, and replace tuple-heavy host calls with records.
5. **AgentBridge refactor**: split the server into an interface, module functions, and a `create` factory. Use typed errors and records. Flatten route parsing. Then add tests.
6. **Final validation**: rerun 1662+ tests, visual suites, samples, and the 30-frame validation. Re-run the allocation benchmark for input paths.

If the stack must stay reviewable, make these separate commits per layer. The first two layers can be done without changing host behavior. The AgentBridge module-shape refactor is the largest change and should be its own review item.
