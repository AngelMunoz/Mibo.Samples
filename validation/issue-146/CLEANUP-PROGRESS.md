# Issue #146 stack cleanup progress

State: review feedback is applied and pushed. Stack top is `cae13a7`. PRs #147, #148, #149 are updated. No force push was used.

## Completed

### Bottom layer, screenshot capture

- Commit `65180da`.
- Added public `Mibo.Diagnostics.ScreenshotPng` record. `captureScreenshotPng` and `OffscreenScreenshot.CapturePng` return the record.
- Replaced the tuple size return of `captureScreenshotToStream` with a hidden record.
- Changed the screenshot helper parameters to tuples.
- Fixed the Raylib PNG failure path so the native PNG pointer is freed when encoding fails.
- Removed all added XML docs from `.fs` files. Docs are in `.fsi` files.
- Updated the two screenshot visual tests to use the new record.

### Middle layer, input

- Commit `b8d6707`, merged as `826a70e`.
- Refactored `InputMapper` to plain update functions over mutable `HashSet`/`Dictionary` state. `createService` is a light wrapper. `attachDeltas` uses the same builder.
- Removed `InputMapperDeltas`, `buildActions`, and the internal test-only builder exposure.
- Refactored `InputOverlay` from a 365-line class to an internal interface, module functions over a hidden state record, and a light `create` factory.
- Added an enqueue/dispose gate so `TryEnqueue` cannot succeed after disposal.
- Removed the 2 `parseTests` unit cases from `Mibo.Core.Tests`.
- Removed the 5 internal `buildActions` cases from `SharedTests`.
- Removed all added XML docs from `.fs` files.

### Top layer, hosts and bridge

- Merge commit `dd1dcd1`.
- Removed all 58 remaining added XML docs from `.fs` files.
- Updated hosts for the new `InputOverlay.create` and `ScreenshotPng` APIs.
- Fixed the 2D post-process path in `Renderer2D.fs` so it restores the active offscreen screenshot target after a post-process pass. Commit `fe0c2d9`.
- Replaced the 10 arguments of `PostProcessDrain.apply` with a hidden `PostProcessDrainArgs` record.
- Kept `currentOffscreenTarget` internal in the signature file. Other files in `Mibo.MonoGame` need it; F# hides values omitted from the file signature from the whole assembly.

### Round 2

- Commit `01166b2`: gated the MonoGame offscreen screenshot path on pending screenshots or a profiler request; the request queues now drain at draw start. Changed host helpers to tuple parameters; replaced `serverQuit`/`profilerSnapshot` matches with `ValueOption` combinators.
- Commit `5e57e7f`: refactored `OffscreenScreenshot` from a class into an internal interface, hidden state record, module functions, and a light `create` factory. Fixed profiler frame balance on the MonoGame MVU quit path. Replaced `String.IsNullOrEmpty` directory narrowing with explicit null/empty matching.
- Added one windowless public-path use-case test for `AdaptiveHeadless.Initialize`: it exposes the first frame before `Step`, is idempotent, and the first `Step` advances the initialized frame.

### AgentBridge cleanup

- Commit `b1a4cd8`, merged as `c80377c`.
- `AgentServer` is now a 94-line facade over `IAgentServer`, hidden state, module functions, and a `create` factory.
- `handleConnection` dropped from 928 to 143 lines. Route handlers, header validation, and dispatch are separate functions.
- Added validation API: `AgentOptions.validate` and `AgentOptions.errorMessage`. `parsePort` and `resolveWith` return typed results. Invalid startup input is reported to stderr and leaves the bridge inactive.
- Added typed failure modes (`AgentOptionsError`, `ScreenshotPathError`, `ScreenshotWriteError`, `AgentQueryError`, `AgentInputError`).
- Port fallback catches only `SocketError.AddressAlreadyInUse`. Reparse, decode, and atomic write catches are narrowed.
- `AgentInput.parseOp` and `AgentHttp.parseHead` now use a small result builder.
- Removed `resolveWith`, `AgentStepResult`, `AgentStepReply`, and `ScreenshotReply` from the signature file.
- Commit `3d49b94`: changed the host-facing constructor, `UpdateStats`, `CompleteStep`, and `CompleteScreenshots` to take internal records. Hosts updated.

### Round 3

- Commit `12f4242`: added two windowless public-path use cases for `AgentOptions.validate` and `AgentOptions.errorMessage`. They cover valid defaults, explicit valid options, all invalid options at once, and readable messages.

### Round 4

- Commit `6f9cff3`: `captureScreenshotPng` and `OffscreenScreenshot.CapturePng` now return `Result<ScreenshotPng, ScreenshotError>`.
- Added `ScreenshotError` (`InvalidSize`, `NoTarget`, `EncodeFailed`) and `ScreenshotError.message`.
- The four hosts fail screenshot waiters with the error message. The profiler path falls back to the existing file capture.
- Updated both visual screenshot tests to handle the result.

### Round 5

- Commit `3352227`: `OffscreenScreenshot.BeginDraw` returns `Result<unit, ScreenshotError>`. An invalid back-buffer size returns `InvalidSize` instead of `invalidOp`. The MonoGame hosts skip the offscreen target on this error.

### Round 6

- Commit `6706307`: host startup cleanup now covers initialization and agent startup.
- MonoGame hosts wrap loop/runner initialization and agent server startup in `try/with`. On failure, they dispose the partial server and call the host cleanup.
- Raylib hosts wrap loop initialization and agent server startup in `try/with`. On failure, they dispose the server, overlay, renderers, runner/loop, assets, and audio, then close the window.
- The server is stored before `StartListening`, so a listen failure also disposes it.
- MonoGame cleanup clears renderers and service options after disposal, so a later framework dispose does not repeat them.

### Round 7

- Commit `b1113d7`: removed the per-frame `runOneStep`, `capturePng`, and `captureToPath` closures from both MonoGame hosts.
- `RunOneStep`, `CapturePng`, and `CaptureToPath` are now hidden class members. They are omitted from `Runtime.fsi`, so the public surface does not change.

### Round 8

- Commit `c266341`: hoisted the Raylib MVU and Adaptive `runOneStep` closures out of the frame loop. They now allocate once per host run instead of once per frame.

### Round 9

- Propagated the final screenshot Result API to the bottom branch: commit `d5c4b82`.
- Merged bottom into middle: `4ec33c9`.
- Merged middle into top: `b284bdc`.
- Pushed all three branches fast-forward with `git push origin`:
  - `feat/146-screenshot-capture`: `7bf6e9a..d5c4b82`
  - `feat/146-input-overlay`: `24018b6..4ec33c9`
  - `feat/146-agent-bridge`: `2bd6123..b284bdc`
- Stack #150 now shows the updated commits for PRs #147, #148, and #149.

### Round 10

- Commit `5fde5dc`: extracted `AgentHost.serverQuit`, `AgentHost.profilerSnapshot`, and `AgentHost.writePngFile` into `Mibo.Core`. All four hosts use them.
- Pushed `feat/146-agent-bridge`: `b284bdc..5fde5dc`.

### Round 11

- Commit `319e111` (middle commit `2a626f1`, merge `36860b6`): `InputMapper` now caches a structural trigger-to-actions dictionary.
- Press and release event paths use dictionary lookup instead of `Map.tryFind`. The lookup rebuilds only when the map reference changes.
- Pushed `feat/146-input-overlay`: `4ec33c9..2a626f1` and `feat/146-agent-bridge`: `5fde5dc..36860b6`.

### Round 12

- Commit `83b52bf`: shared host control draining and agent failure handling are now `AgentHost.drainControls` and `AgentHost.failAgent`.
- All four hosts use cached control records with pause, resume, and begin-step callbacks.
- Pushed `feat/146-agent-bridge`: `36860b6..83b52bf`.

### Review feedback round

- Bottom PR #147 (`a433fe4`):
  - `ScreenshotPng` is `[<Struct>]`.
  - `ScreenshotError.message` is `let inline` / `val inline`.
  - `withScreenImage` is `let inline` with an `[<InlineIfLambda>]` callback.
- Middle PR #148 (`e76f4fa`):
  - Replaced `Pending`, `Disposed`, and `MousePosition` refs with mutable fields.
  - Inlined `triggerKeyboard`.
  - Removed the empty array and zero analog module bindings. The zero analog lives in state.
  - Removed the six event stream proxy functions. Object members return `state.*.Publish` directly.
- Top PR #149 (`cae13a7`):
  - Renamed `withAgentWith` to `withAgentOptions`.
  - Made `AgentResult.Builder` members inline and renamed the builder value to `agentResult`.
  - Removed branching match guards. Kept only the `parsePort` range guard.
  - Made `scanPort` module-level, tail-recursive, and `[<TailCall>]` checked.
  - Replaced startup console output with a host-supplied log callback.
  - Split path validation, atomic write, header parsing, and other large functions into helpers.
  - Changed JSON writer helpers to partial application and pipelines; inlined small helpers.
  - Replaced query `ResizeArray`/`Split`/`Substring` parsing with pooled buffers and spans.
  - Replaced tuple `TryGetValue` matches with byref lookups.
  - Removed all AgentBridge locks and refs. Driver lease state uses reference CAS; the `Log` sink contract requires a thread-safe callback.
  - Removed `Task.Run`. Connection work and screenshot writes use cancellation-aware async paths with shutdown and disconnect tokens.
  - Made `GET /llms.txt` unauthenticated static guidance. It tells agents to read the token from stdout or a safe file sink and to start the game as a background task when needed.
  - Added public-path tests for the auth split, query parsing, and shutdown.

## Verification

- `dotnet build Mibo/Mibo.slnx --no-restore`: success.
- `dotnet test Mibo/Mibo.slnx --configuration Debug --no-restore`: 1657 passed, 1 skipped, 0 failed.
- Bottom branch after propagation: tests pass; MonoGame and Raylib visual tests 6/6 each.
- Top branch after merge: 1653 passed, 1 skipped, 0 failed.
- `dotnet build Mibo.Samples.slnx --no-restore`: success.
- `dotnet build Platformer/Raylib --no-restore`: success.
- Raylib Platformer agent validation: 30 frames captured, frame range 60..1800, simulated time 29999.88 ms, quit 202.
- Added `private` lines in the stack diff: 0.
- Added XML doc lines in `.fs` files of the stack diff: 0.
- Visual tests: MonoGame 6/6 passed and Raylib 6/6 passed after the API change.
- Visual tests after round 4: MonoGame 6/6 and Raylib 6/6 passed.
- Raylib Platformer agent validation after round 4: 30 frames captured, frame range 60..1800, quit 202.
- Raylib Platformer agent validation after round 6: 30 frames captured, frame range 60..1800, quit 202.
- Raylib Platformer agent validation after round 8: 30 frames captured, frame range 60..1800, quit 202.
- Raylib Platformer agent validation after round 10: 30 frames captured, frame range 60..1800, quit 202.
- Raylib Platformer agent validation after the review round: 30 frames captured, quit 202.
- Agent tests: 2 windowless public validation cases plus the Adaptive Initialize use case.
- Windowed use-case coverage: the two screenshot visual tests and the 30-frame Platformer agent validation.

## Audit correction

The claim that `AdaptiveHeadless.Frame` can be default before the first `Step` is false. `ensureInitialized` already forces the first frame on `main` at `Adaptive.Headless.fs:175-176`, and the new `Initialize` calls `ensureInitialized`. The first-frame audit item is not a defect.

## Remaining work

- Host screenshot draining and stats publishing loops stay near one another. Their state is host-specific; the shared commands and failure handling are extracted.
- No separate windowed test project was added. The Platformer agent validation and screenshot visual tests are the windowed use-case evidence.
