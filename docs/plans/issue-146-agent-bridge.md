# Mibo Issue #146 Implementation Plan

**Status:** Draft for review. No implementation is started.

**Date:** 2026-12-18

**Plan target:** `AngelMunoz/Mibo` `main` at `e723e3b`. The `Mibo.Samples` submodule is at `e723e3b`, and `Mibo.Samples` is at `068a54b`.

**Proposal:** [Mibo issue #146](https://github.com/AngelMunoz/Mibo/issues/146), including the body and its one comment.

## 1. Review summary

Issue #146 proposes two deliverables. Deliverable A is an optional loopback HTTP/SSE agent bridge for the four windowed hosts. Deliverable B is the `5nwv` MonoGame DesktopGL screenshot fix. Both are feasible with current code and .NET 10 BCL types. The plan needs no new NuGet package.

The proposal uses base commit `514c217`. Current `main` is `e723e3b`, eight commits ahead. The gap includes `#145` signature files, net10-only targets, CPM, the .NET 11 SDK, formatting, and template changes. This plan uses current `main` and current file paths.

The plan corrects six design areas before code:

1. Signature files and current API shapes.
2. Input snapshot order and mapper ownership.
3. Adaptive and MonoGame host ordering.
4. Screenshot capture reuse and the Raylib batch flush.
5. Step, clock, and shutdown contracts.
6. Strict HTTP parsing, security controls, and resource bounds.

Review section 4 first. It contains six decisions that need approval. Section 6 gives the implementation order.

## 2. Verified baseline

### 2.1 Repository and build facts

- Issue #146 is open. It has one comment and no linked pull request, branch, or commit. No `withAgent`, `AgentBridge`, `InputOverlay`, or screenshot-to-memory API exists at `e723e3b`.
- Mibo has 8 commits after `514c217`. `#145` added `.fsi` signature files across the production libraries. The `net8.0` target is removed. All 21 `src` projects target `net10.0`.
- Both repositories use CPM. Mibo requires SDK `11.0.101`, FSharp.Core `10.0.100`, and `net10.0`. The samples use `net11.0` or `net11.0-windows`. Their Mibo references build across the target boundary.
- No Mibo source package references `Microsoft.Extensions.Logging`. No source project sets `PublishAot`, `PublishTrimmed`, or `EnableTrimAnalyzer`.
- The required BCL APIs exist in `net10.0`: `TcpListener`, `System.Threading.Channels`, `Utf8JsonReader`, `Utf8JsonWriter`, `RandomNumberGenerator.GetHexString`, and `CryptographicOperations.FixedTimeEquals`. `GetHexString(32)` supplies 128 bits.
- Baseline on this Windows 10 x64 machine: `dotnet test Mibo.slnx --configuration Debug --no-restore` passed 1660 tests, skipped 1, and failed 0 across seven suites. `Mibo.MonoGame.VisualTests` passed 5/5 tests in 9.2 s. `Mibo.Raylib.VisualTests` passed 5/5 tests in 6.9 s.
- `dotnet build Mibo.Samples.slnx --no-restore` completed with 0 errors. The five sample test projects passed 388 tests. Ten candidate sample projects built. Candidate sample windows opened and exited with code 0. The samples repository has no CI.
- The two visual test projects are absent from [Mibo.slnx](../../Mibo/Mibo.slnx). Mibo CI excludes them because they need a window and a GPU ([ci.yml](../../Mibo/.github/workflows/ci.yml#L34-L37)).

### 2.2 Current API and file facts

| Area | Verified fact | Current evidence |
| --- | --- | --- |
| Input contract | `IInput` has eight members and no held-state query. | [Input.fsi](../../Mibo/src/Mibo.Core/Input.fsi#L324-L332) |
| Input implementations | Only Raylib and MonoGame implement `IInput`. | [Raylib Input.fs](../../Mibo/src/Mibo.Raylib/Input.fs#L624), [MonoGame Input.fs](../../Mibo/src/Mibo.MonoGame/Input.fs#L648) |
| MonoGame held state | The delta callbacks run before `prevKeyboard`, `prevMouse`, and `prevGamepad` update. A new held query would read the old frame. | [Input.fs](../../Mibo/src/Mibo.MonoGame/Input.fs#L641-L644), [pollKeyboard](../../Mibo/src/Mibo.MonoGame/Input.fs#L369-L375) |
| Input mapper | `buildActions`, `attachDeltas`, and `createService` exist twice, once per backend. The Raylib service polls native pressed/released APIs. The MonoGame service diffs held snapshots. | [Raylib InputMapper.fs](../../Mibo/src/Mibo.Raylib.Mvu/InputMapper.fs#L46-L134), [MonoGame InputMapper.fs](../../Mibo/src/Mibo.MonoGame.Mvu/InputMapper.fs#L47-L196) |
| Compile order | `InputMapper.fs` compiles before `InputServices.fs`, but `attachDeltas` needs `Input.getService`. | [Mibo.Core.fsproj](../../Mibo/src/Mibo.Core/Mibo.Core.fsproj#L50-L55) |
| Program records | `Program` and `AdaptiveProgram` expose `Profiler` but no agent field. | [Elmish.ProgramTypes.fsi](../../Mibo/src/Mibo.Mvu/Elmish.ProgramTypes.fsi#L12-L68), [AdaptiveProgram.fsi](../../Mibo/src/Mibo.Adaptive.Mibo/AdaptiveProgram.fsi#L513-L570) |
| Host entry points | Raylib hosts take `Program`. MonoGame hosts take `MonoGameProgram` or `AdaptiveMonoGameProgram`. | [RaylibGame](../../Mibo/src/Mibo.Raylib.Mvu/Elmish.Runtime.fsi#L15-L16), [MiboGame](../../Mibo/src/Mibo.MonoGame.Mvu/Runtime.fsi#L22-L23), [AdaptiveMonoGameGame](../../Mibo/src/Mibo.MonoGame.Adaptive/Adaptive.Runtime.fsi#L25-L27) |
| Host init | All four hosts create `IInput` before `ServiceRegistrations`. Adaptive hosts build the graph only on the first `Step`. | [Raylib MVU](../../Mibo/src/Mibo.Raylib.Mvu/Elmish.Runtime.fs#L73-L84), [MonoGame MVU](../../Mibo/src/Mibo.MonoGame.Mvu/Runtime.fs#L152-L167), [Raylib Adaptive](../../Mibo/src/Mibo.Raylib.Adaptive/Adaptive.Runtime.fs#L109-L120), [MonoGame Adaptive](../../Mibo/src/Mibo.MonoGame.Adaptive/Adaptive.Runtime.fs#L165-L178) |
| Existing screenshots | `FrameProfiler.RequestScreenshot` and `DrainScreenshot` already implement file capture at the end of draw. | [Diagnostics.fs](../../Mibo/src/Mibo.Core/Diagnostics.fs#L330-L339), [Raylib host](../../Mibo/src/Mibo.Raylib.Mvu/Elmish.Runtime.fs#L131-L138) |
| GameConfig | It has no `Hidden` field. Raylib applies config before `InitWindow`. MonoGame has no hidden-window path. | [GameConfig.fsi](../../Mibo/src/Mibo.Core/GameConfig.fsi#L12-L33), [Raylib Window.fs](../../Mibo/src/Mibo.Raylib/Window.fs#L43-L53) |
| Test sharing | `SharedTests/InputMapperTests.fs` calls `InputMapperDeltas.buildActions`. It compiles into both Raylib.Tests and MonoGame.Tests. | [InputMapperTests.fs](../../Mibo/src/SharedTests/InputMapperTests.fs#L233-L512), [Mibo.MonoGame.Tests.fsproj](../../Mibo/src/Mibo.MonoGame.Tests/Mibo.MonoGame.Tests.fsproj#L25) |

### 2.3 Screenshot facts

- `5nwv` is confirmed with high confidence. MonoGame 3.8.6 flips OpenGL rows inside `PlatformGetBackBufferData` ([source](https://github.com/MonoGame/MonoGame/blob/v3.8.6/MonoGame.Framework/Platform/Graphics/GraphicsDevice.OpenGL.cs#L1365-L1387)). Mibo flips OpenGL rows again at [Diagnostics.fs:35-53](../../Mibo/src/Mibo.MonoGame/Diagnostics.fs#L35-L53).
- A DesktopGL repro produced a vertically mirrored PNG. `GetBackBufferData` returned red at `(64,64)` and green at `(192,192)`. The current `captureScreenshot` wrote dark blue at `(64,64)`, red at `(64,192)`, green at `(192,64)`, and dark blue at `(192,192)`.
- Removing the OpenGL swap fixes DesktopGL. DirectX and native DX12/Vulkan paths do not enter that branch. Source review covers DirectX. The native DX12/Vulkan orientation remains unverified.
- The existing harness already documents that no extra flip is needed ([MonoGameHarness.fs:176-178](../../Mibo/src/Mibo.MonoGame.VisualTests/MonoGameHarness.fs#L176-L178)). Existing visual tests check in-memory readback, not `captureScreenshot`. No test calls either `captureScreenshot`.
- Raylib-cs 8.1.0 exposes `byte* ExportImageToMemory(Image, sbyte*, int*)` and `void MemFree(void*)`. A `.png` extension is required, including the dot. The calls passed an FSI probe.
- Raylib has a second capture defect. Current `captureScreenshot` does not call `Rlgl.DrawRenderBatchActive()`. A probe read the clear color until it flushed the batch. Both the file and memory capture functions must flush before readback.

### 2.4 Host facts that change the design

- `AdaptiveHeadless` initializes only on the first `Step` ([Adaptive.Headless.fs:133-183](../../Mibo/src/Mibo.Adaptive.Mibo/Adaptive.Headless.fs#L133-L183)). A `Step(TimeSpan.Zero)` also runs `Update`, observers, and profiler hooks. It is not a neutral setup call.
- `AdaptiveHeadless` owns `GameTime` and calls `BeginFrame`. A fixed-step `Step` advances time by executed fixed substeps. A host must not add a second clock or call `BeginFrame` again ([Adaptive.Headless.fs:259-365](../../Mibo/src/Mibo.Adaptive.Mibo/Adaptive.Headless.fs#L259-L365)).
- MonoGame calls `Update` several times before one `Draw` during fixed-step catch-up. `Game.Exit()` suppresses `Draw` ([MonoGame Game.cs](https://github.com/MonoGame/MonoGame/blob/v3.8.6/MonoGame.Framework/Game.cs#L49-L51)). A pending step or screenshot must not depend on a suppressed `Draw`.
- `ElmishLoop.TickFrame` owns fixed-step accumulation ([Elmish.Loop.fs:206-242](../../Mibo/src/Mibo.Mvu/Elmish.Loop.fs#L206-L242)). One requested host frame can run zero, one, or many fixed updates.
- Raylib MVU currently uses wall-clock `Raylib.GetTime()` for `TotalTime`. MonoGame MVU uses `gameTime.TotalGameTime`. Adaptive uses its runner clock.
- The four hosts currently call `FrameProfiler` differently. Raylib MVU calls `BeginFrame` and `EndUpdate`. Adaptive lets the runner own those calls. Both call `BeginDraw` and `EndDraw`. The plan must preserve these hooks.

### 2.5 Sample validation facts

- `Platformer`, `Platformer3D`, and `FPSSample` are MVU. `PrimitiveGallery`, `Defli`, and `Defli3D` are Adaptive. `SpaceBattle` is Raylib-only. The canonical MonoGame clients are `MonoDX12` projects. Other MonoGame clients link their sources.
- Use four minimal hosts. Use `PrimitiveGallery/Raylib` for Adaptive Raylib and `PrimitiveGallery/MonoGL` for Adaptive DesktopGL. Use `Platformer/Raylib` for MVU Raylib and `Platformer3D/MonoGL` for MVU DesktopGL.
- All sample `main` functions ignore `argv`. The proposed `Environment.GetCommandLineArgs()` gate still works. Use the `--` separator with `dotnet run`.
- Only `Defli3D` creates a profiler with `CanScreenshot = true`. No sample calls `RequestScreenshot`. A sample run must use a temporary output directory or accept a new screenshot directory.
- Pre-existing rebuild warnings occur in `Defli/Raylib/AuraView.fs` (`FS0009`) and `FPSSample/MonoShared/View.fs` (`FS3391`). They are not caused by this work.

## 3. Required corrections

### 3.1 API and project corrections

1. **Add signature changes.** The issue file map has no `.fsi` edits. Add entries for every new public value and every changed record. Add `.fsi` files for new production files.
2. **Target `net10.0`.** Remove the issue's `net8.0` references.
3. **Fix MonoGame examples.** Apply `withAgent` before `MonoGameProgram.ofProgram` or `AdaptiveMonoGameProgram.ofProgram`.
4. **Move `InputServices.fs` before `InputMapper.fs`, or avoid the later-module call.** Use this order: `Input`, `InputServices`, `InputMapper`, `InputOverlay`, and `AgentBridge`.
5. **Add `Mibo.MonoGame.Tests` to `InternalsVisibleTo`.** Shared tests call the internal mapper helpers. The current list omits that test assembly.
6. **Add `AgentOptions.defaults` and a tri-state port.** An `int` cannot distinguish the default port from an explicitly pinned `17420`.
7. **Use reference records for startup options.** Keep `[<Struct>]` for `AgentLogLevel` and input operations. `AgentOptions` holds strings, options, and a function. It is not a hot-loop value.
8. **Add `--agent-hidden` to the builder path.** Resolve activation before `RaylibWindow.ApplyConfig`, then set `GameConfig.Hidden`. Start the socket only after initialization.
9. **State the AOT position.** No AOT or trimming gate exists. The plan treats manual JSON as reflection-free by design and does not claim a verified AOT publish.

### 3.2 Input corrections

1. **Update MonoGame snapshots before raising deltas.** Otherwise a `KeyboardDelta`, `MouseDelta`, or `GamepadDelta` handler reads held state from the previous frame. Add a regression test for held state inside the delta callback.
2. **Unify `createService` around held-state diffing.** Raylib's current native pressed/released checks cannot observe synthetic input. A unified mapper must derive `Started` and `Released` from snapshot transitions. Document this behavior change for the manual mapper.
3. **Delete or delegate both backend `InputMapperDeltas` modules.** Update the two `.fsi` files and both backend `.fsproj` file lists. Update the shared tests and the adaptive input mapper comments.
4. **Forward all six observables and `SetMouseCapture`.** The overlay must not drop touch, connection, gesture, or mouse capture behavior.
5. **Define overlay event semantics.** Held queries return `hardware OR synthetic`. Delta streams remain per-source. `InputMapper` filters using held state. Document that direct delta subscribers can see overlapping hardware and synthetic events.
6. **Validate a whole input batch before enqueue.** Apply batches atomically. Reserve queue slots with `Interlocked` or a CAS loop. Reject invalid data with 400 and an overflow with 429.
7. **Define tap and release rules.** A tap releases only its own press on the next `Poll`. A later explicit `key_down` for the same key cancels that pending release. `release_all` clears synthetic held state and pending taps after earlier queued operations.
8. **Complete `tryParse` tables.** Cover every non-`Unknown` enum case and the documented aliases. The issue list omits keypad, CapsLock, PrintScreen, ScrollLock, Pause, Menu, and NumLock. Accept `Esc` and `Escape`, and digit aliases `0..9` for `D0..D9`.
9. **Accept the `IInput` break.** Only two implementations exist in the repository. Add the three members to `IInput` and the changelog. External implementations must add them.

### 3.3 Host corrections

1. **Add `AdaptiveHeadless.Initialize()`.** It calls `ensureInitialized()` and `diffSubscriptions()`. Both Adaptive hosts call it before listening. It runs no `Update`, does not count as a frame, and does not call profiler hooks. Do not use `Step(TimeSpan.Zero)` for this.
2. **Defer MonoGame `Exit()`.** Complete the active step and capture in `Draw` before calling `Exit()`. Store active step state in host fields. A second `Update` before `Draw` must not overwrite an active step.
3. **Use `runner.GameTime` in Adaptive hosts.** Do not add a host `simTotalTime`. For MVU hosts, use an accumulated clock only when the agent is active. Keep current timing when it is inactive.
4. **Do not duplicate profiler ownership.** Raylib MVU calls `BeginFrame` once per outer frame. Adaptive lets the runner call it. Keep `EndUpdate`, `BeginDraw`, `EndDraw`, `NoteSlowFrame`, and GPU metrics. Keep resize and `SyncBackBuffer` work on paused frames.
5. **Stop at quit before simulation.** Check the shutdown flag before a normal frame and before each burst step. A quit during a burst must stop quickly. Do not run one more step after a queued quit.
6. **Fail all waiters once on every exit.** Handle window close, `Cmd.Quit`, agent quit, crash, and `Dispose`. Release `stepInFlight` in `finally`. Drain queues and complete or fail pending waiters.
7. **Resync MonoGame input after pause.** A key newly held during pause must not emit a press on resume. Update or discard the baseline before the next `Poll`.
8. **Keep capture before `EndDrawing`/Present.** Merge agent and profiler requests into one capture. Do not add a second readback.
9. **Publish profiler statistics on the game thread.** Store an immutable snapshot in a `Volatile` reference. Never read `FrameProfiler.Snapshot` from an HTTP thread. Report no profiler data until a window completes.
10. **Document the paused-start difference.** MVU runs `Init` but processes queued `Init` messages only on the first `TickFrame`. A paused MVU start draws before those commands run. Adaptive `Initialize()` runs `Init` and the subscription diff but no `Update`. Do not add a hidden setup step.

### 3.4 Step and time corrections

- Define `POST /step?frames=N&dt=S` as `N` host-frame advances with constant `dt`. It is not a promise of `N` fixed simulation updates.
- Set `stepsExecuted` to the number of host frames that actually advanced. It can be less than `N` after quit.
- Define `frame` as completed host simulation frames since start. Paused draws do not increment `frame`.
- Define `totalTimeMs` as host simulation time. For Adaptive, use `runner.GameTime`. For an active MVU agent, use the sum of simulation step elapsed times.
- State the `withFixedStep` rule in `/llms.txt`. One host frame can run zero, one, or many fixed updates. The fixed-step accumulator can survive between calls.
- Do not claim deterministic fixed-delta simulation when hardware input, wall-clock frames, or fixed-step catch-up is active. A client can pause, send input, and step before it sends the next input.

### 3.5 Screenshot corrections

1. Remove the OpenGL swap block and its false comment. Remove the unused `MonoGame.Framework.Utilities` open from the `.fs` and `.fsi`.
2. Add `captureScreenshotPng` to both diagnostics modules and their `.fsi` files. Keep `captureScreenshot` public and compatible. Keep `captureScreenshotToStream` private or internal unless a host needs it.
3. Fix the Raylib flush in both capture paths through one shared function. Keep the `.png` extension and both `MemFree` calls.
4. Replace the host profiler-only capture block with one coordinator. Drain the profiler request and agent waiters, capture once, then complete every waiter. Isolate path errors per waiter. Agent capture must work without a profiler.
5. Add `X-Mibo-Frame`, `X-Mibo-Width`, and `X-Mibo-Height` to PNG responses. Document the tuple order `(pngBytes, width, height)`.
6. Use an asymmetric test image. A red rectangle at `(64,64)` must not overlap its mirrored position. Decode the PNG through `Texture2D.FromStream` on the GPU dispatcher and compare it with the top-down readback.
7. Add a Raylib visual test for `captureScreenshotPng` and the missing flush. Current visual suites do not cover screenshot capture.

### 3.6 Protocol corrections

1. Support a strict HTTP/1.1 subset only. Accept only HTTP/1.1 requests with origin-form targets. Use one request per connection and always send `Connection: close`. Reject `Transfer-Encoding`, chunked bodies, `CONNECT`, absolute-form targets, pipelining, and duplicate headers. Also reject duplicate `Host`, duplicate authorization headers, obs-fold, bare LF, and unknown `Expect` values.
2. Read and validate headers before the body. Send `100 Continue` only after Host, Origin, auth, Content-Length, and Content-Type checks pass. Cap headers at 8 KB, body at 64 KB, and request line length.
3. Apply deadlines to header read, body read, and response writes. `TcpClient.ReceiveTimeout` does not apply to async reads. Use a `CancellationTokenSource` per connection. Cap active connections, SSE subscribers, screenshot waiters, and control operations. Reject excess work with 429 or 503.
4. Require JSON where a body is expected. Send 415 for another media type. Fix the issue's `llms.txt` examples to include `-H "Content-Type: application/json"`. Plain `curl -d` sends form data.
5. Define one error shape: `{"ok":false,"error":"<code>","message":"<text>"}`. Use stable status codes. Do not send stack traces or tokens to clients.
6. Define the control queue order. Pause and resume are idempotent and return 202. A step is a barrier: operations before it apply first. Operations after it wait for the next frame. Reject a second in-flight or queued step with 409.
7. Make `POST /quit` set an atomic shutdown flag. Check it before a frame and inside a burst. Return `shouldQuit: true` and the actual `stepsExecuted` for an interrupted step.
8. Define SSE as best effort. Send a heartbeat. Complete writers on shutdown. Do not replay old events. The default synchronous step and screenshot routes are the reliable path. `async=1` results can be lost when a subscriber is slow.
9. Fix these route details. Use `Esc` as an alias for `Escape`. Accept gamepad slots `0..3`. Require finite, positive `dt` no larger than 1.0 s. Accept `frames` from 1 to 600. Require `?path=` when a screenshot uses `async=1`.

## 4. Decisions for review

| ID | Decision | Recommended answer | Main effect |
| --- | --- | --- | --- |
| **D1** | Step and clock contract | Treat `frames` as host frames. Use an accumulated MVU clock only when the agent is active. Use the existing Adaptive runner clock. State the excluded fixed-step guarantee in the docs. | Avoids a silent global clock change and avoids a false fixed-step claim. |
| **D2** | Port and activation | Use `Port: int voption`. `ValueNone` means bind 17420 and fall back to an ephemeral port if busy. `ValueSome 0` means ephemeral. `ValueSome n` means a pinned port. Fail if a pinned port is busy. Add `AgentOptions.defaults`. Use CLI over environment over defaults. `withAgentWith` uses its options directly and ignores activation flags. | Satisfies the fallback rule and makes startup behavior testable. |
| **D3** | Public API shape | Add three held queries to `IInput` as a breaking change. Use reference records for `AgentOptions` and `AgentConfig`. Keep `AgentLogLevel` and input operations as structs. Put agent configuration in `Mibo.Elmish`. Keep `AgentServer` and `InputOverlay` internal. | Matches current API style and limits public surface. The `IInput` addition and new record fields break direct source use. |
| **D4** | Screenshot root and path writes | Keep confined `?path=` writes in v1. Default `ScreenshotRoot = ValueNone` to a unique per-process directory under the system temp path. Treat `ValueSome` as an explicit root. Reject links, reparse points, device names, ADS, traversal, and non-`.png` paths. | Avoids repository writes and parallel-process collisions. A reviewer can choose the issue's `CWD/screenshots` default instead. |
| **D5** | Driver lease | Include the lease in v1 as the last feature slice. Use one atomic record with owner, generation, and expiry. Refresh on valid writes, fence queued work by generation, and inject `TimeProvider` for tests. | Keeps the multi-client policy. The lease can move to a follow-up if the first merge must be smaller. |
| **D6** | AOT evidence | Treat the code as reflection-free by design. Add parser/writer round-trip tests. Do not claim a verified AOT publish unless a separate smoke project is added. | Avoids an unproven claim and avoids scope growth. |

## 5. Target design

### 5.1 Components and compile order

Add these Core files in this order:

1. `Input.fsi` and `Input.fs`: held queries and parse functions.
2. `InputServices.fsi` and `InputServices.fs`: move before the mapper.
3. `InputMapper.fsi` and `InputMapper.fs`: shared `buildActions`, `attachDeltas`, and `createService`.
4. `InputOverlay.fsi` and `InputOverlay.fs`: internal operation union and `IInput` decorator.
5. `AgentBridge.fsi` and `AgentBridge.fs`: public options and internal server.

Use `Mibo.Elmish` for `AgentOptions`, `AgentLogLevel`, `AgentConfig`, and the internal server. Use `Mibo.Input` for overlay types. Use `Mibo.Diagnostics` for screenshot functions. No new project reference is needed.

Public surface:

- `IInput.IsKeyDown`, `IInput.IsMouseButtonDown`, and `IInput.IsGamepadButtonDown`.
- `KeyCode.tryParse`, `MouseButtonCode.tryParse`, and `GamepadButtonCode.tryParse`.
- `AgentOptions`, `AgentOptions.defaults`, `AgentLogLevel`, and `AgentConfig`.
- `Program.withAgent`, `Program.withAgentWith`, `AdaptiveProgram.withAgent`, and `AdaptiveProgram.withAgentWith`.
- `GameConfig.Hidden` and `GameConfig.withHidden`.
- `MonoGameDiagnostics.captureScreenshotPng` and `RaylibDiagnostics.captureScreenshotPng`.

Keep `AgentServer`, `AgentFramePlan`, `InputOverlay`, and `InputOverlayOp` internal. Add their `.fsi` entries, including `IDisposable` and `IInput`. Publish XML docs for every public addition.

### 5.2 Corrected usage examples

Raylib MVU:

```fsharp
let program =
  Program.mkProgram init update
  |> Program.withConfig(GameConfig.withWidth 800 >> GameConfig.withHeight 600)
  |> Program.withInput
  |> Program.withRenderer(fun () -> Renderer2D.create view)
#if DEBUG
  |> Program.withAgent
#endif

let game = new RaylibGame<Model, Msg>(program)
game.Run()
```

MonoGame MVU:

```fsharp
let program =
  Program.mkProgram init update
  |> Program.withInput
  |> Program.withRenderer(fun () -> Renderer2D.create view)
  |> Program.withAgent

let game =
  program
  |> MonoGameProgram.ofProgram
  |> (fun p -> new MiboGame<Model, Msg>(p))
```

Adaptive hosts use `AdaptiveProgram.withAgent` and `AdaptiveMonoGameProgram.ofProgram`. The call stays before the wrapper. `withAgentWith` takes an `AgentOptions` value. `withAgent` enables the server only when `--agent` is present or `MIBO_AGENT` is `1` or `true`. A Debug build without the flag opens no socket. Release code depends on the caller's `#if DEBUG`.

`withAgent` also reads `--agent-paused` and `--agent-verbose` through the same precedence. Use the issue defaults for the remaining options: `StartPaused=false`, `MaxPendingInputs=256`, `DriverLeaseSeconds=30`, `Verbose=false`, and `Log=ValueNone`. Use the issue bootstrap line format. Log `[Mibo.Agent] Stopped` at shutdown.

When `ScreenshotRoot=ValueNone`, use `Path.Combine(Path.GetTempPath(), "mibo-agent", string Environment.ProcessId)`.

When `--agent-hidden` or `MIBO_AGENT_HIDDEN` is set, `Program.withAgent` adds `GameConfig.withHidden` to the program config. The Raylib host reads this value before window creation.

### 5.3 Step, control, and time contract

- `POST /pause` and `POST /resume` return 202. They set the requested state at the next control drain. Repeating a request is safe.
- `POST /step` accepts `frames` and `dt`. Defaults are `frames=1` and `dt=1/60`. Accept `frames` from 1 to 600. Accept finite `dt` in `(0, 1.0]` seconds.
- A step sets paused mode. It advances up to `frames` host frames. The response returns `frame`, `stepsExecuted`, `shouldQuit`, `totalTimeMs`, and `paused` after the final draw.
- A queued step acts as a control barrier. Pause and resume requests before it apply first. Requests after it wait for the next outer frame.
- Reject a second step with 409 while one is queued or running. Release that slot on every exit path.
- `POST /quit` returns 202 and sets an atomic shutdown flag. The next step check, frame handler, or loop condition exits. A present step finishes its current draw and reports `shouldQuit: true`.
- `POST /input` returns 202 after queueing. The next `Poll` applies it. Input sent during a burst can apply to a later step in that burst. Wait for the step response before sending more input when strict ordering matters.
- `frame` counts completed simulation host frames. `totalTimeMs` counts host simulation time only. Paused draws do not advance either value.
- For MVU with an active agent, accumulate `GameTime` from the elapsed time of simulation steps. Keep the existing wall-clock behavior when the agent is inactive.
- For Adaptive, use `runner.GameTime` and `runner.ShouldQuit`. Never create a second clock.
- With `withFixedStep`, one host frame can run zero or many fixed updates. Document that the profiler's simulation-step count can differ from `stepsExecuted`.

### 5.4 HTTP and SSE contract

The route set stays as in issue section 9.1. Apply these rules:

| Route | Contract change |
| --- | --- |
| All routes | Require loopback Host, no Origin, and a valid session token. One request per connection. Return a stable JSON error on failure. |
| `GET /llms.txt` | Serve a placeholder for the token. Show the actual bound port, screenshot root, step limits, enum names, and JSON content type. |
| `GET /stats` | Return `frame`, `totalTimeMs`, `paused`, `width`, `height`, `stepInFlight`, and `profiler` (null or snapshot). Derive `width` and `height` from the render backbuffer. |
| `GET /screenshot` | Return PNG bytes by default. Add `X-Mibo-Frame`, `X-Mibo-Width`, and `X-Mibo-Height`. With `?path=`, write under the screenshot root and return JSON after the write. |
| `GET /events` | Send SSE `step`, `screenshot`, and `crash` events. Use a bounded per-client channel with `DropOldest`, a heartbeat, and a subscriber cap. |
| `POST /input` | Accept one JSON object or an array of operations. Require `Content-Type: application/json`. Validate the whole batch before queueing. Return 202 on success and 400, 409, or 429 on failure. |
| `POST /step` | Use query parameters or a JSON body. Cap `frames` and `dt`. Pause before stepping. Return the result after the final `Draw`. |
| `POST /pause`, `/resume`, `/quit` | Return 202. Apply at the next drain, except that quit sets the atomic shutdown flag immediately. |
| `POST /driver`, `DELETE /driver` | Claim and release the optional lease. Require `X-Driver-Token` on control and input POST calls while a lease is held. Reads and screenshots remain available to observers and never refresh the lease. |

Use `Authorization: Bearer <token>` as the canonical credential. Accept `X-Agent-Token` only as an alias. Reject a request that carries both. Never accept a token in a query string.

Use one error object: `{"ok":false,"error":"code","message":"text"}`. The main status codes are 400, 401, 403, 404, 405, 409, 413, 415, 417, 429, 500, and 503. Use stable error codes for `input_disabled`, `driver_locked`, `step_in_progress`, `queue_full`, `invalid_path`, and `shutting_down`.

### 5.5 Security and resource rules

- Bind `IPAddress.Loopback` only. Accept only `127.0.0.1:<boundPort>` and `localhost:<boundPort>` in a single Host header. Compare against the actual bound port. Do not add IPv6 in v1.
- Reject every present `Origin` header. Do not send CORS headers. Do not support `OPTIONS` as a CORS preflight.
- Use one strict header parser. Reject duplicate or comma-joined `Content-Length`, any `Transfer-Encoding`, and unknown `Expect` values. Send `100 Continue` only after validation.
- Use connection, header, body, and write deadlines. A suggested default is 5 s per phase. Cap active connections (64), SSE subscribers (16), screenshot waiters (64), control operations (64), and input operations (`MaxPendingInputs`). Return 429 or 503 when a cap is reached.
- Give each connection one request and close it after the response. This removes keep-alive and pipelining state. An SSE response stays open until the client leaves or the server shuts down.
- Token generation uses 128 random bits. Compare with `CryptographicOperations.FixedTimeEquals`. Print the session token once on the bootstrap line only. Redact headers and never log driver tokens. Return generic crash text to clients.
- For `?path=`, accept only simple relative paths with a final `.png`. Reject absolute and rooted paths, drive and UNC paths, `.` and `..` segments, and backslashes. Reject colons, alternate data streams, trailing dots or spaces, and Windows device names. Resolve under the canonical root. Reject reparse points in the root and path components. Write to a temporary file in the destination directory and move it to the final path.
- Define same-path writes as last-writer-wins. Do not run disk writes on the game thread.
- Serialize custom log calls and catch logger exceptions. A log failure must not stop the server or the game.
- Register each SSE subscriber and its task atomically before the response starts. Stop accepting subscribers before shutdown.
- The driver lease uses one immutable record: owner token, generation, and expiry. Use a CAS loop and a monotonic `TimeProvider`. Refresh on valid control and input writes. Tag queued input with the generation and drop stale work. Expiry or release increments the generation.
- Treat `async=1` step and screenshot results as best effort. Leave synchronous routes as the normal path. On crash, publish the event, complete writers, wait at most 250 ms, and never replace the original exception.

### 5.6 Host integration

| Host | Required wiring |
| --- | --- |
| Raylib MVU | Resolve agent options before `ApplyConfig`. Set `Hidden` when requested. Wrap raw input with `InputOverlay` before `ServiceRegistrations` and `loop.Init`. Listen after `Init`. Own `BeginFrame` once per outer frame. Keep resize checks on paused frames. Drain controls before poll and tick. Handle steps, capture, quit, and finally teardown. |
| Raylib Adaptive | Same startup wiring. Call `AdaptiveHeadless.Initialize()` before listening. Use `runner.Step` for each step. Do not add a clock or `BeginFrame`. Keep profiler draw hooks. |
| MonoGame MVU | Apply agent before `MonoGameProgram.ofProgram`. Wrap input and register before `loop.Init`. Call `SyncBackBuffer` every `Update`. Store active step state in fields. Complete a step in `Draw`. Defer `Exit()` until after that draw. Merge capture and profiler work. Clean up in `Dispose` and on exceptions. |
| MonoGame Adaptive | Same wrapper and startup rules. Call `AdaptiveHeadless.Initialize()` in `LoadContent` before listening. Use runner time and quit state. Defer `Exit()`. Preserve the Update/Draw split. |

Use one small internal planner for control order and one screenshot coordinator. Keep each host's window, update, and draw code explicit. Do not add an abstract host layer that hides MonoGame's Update/Draw split.

Wrap initialization, the loop, and teardown in one `try`/`finally` block. If drawing started, call `EndDrawing` before `CloseWindow`.

### 5.7 Screenshot and profiler flow

1. Renderers draw the frame.
2. Call `EndDraw` on the profiler.
3. Drain the profiler screenshot path and the agent screenshot waiters.
4. If any request exists, capture PNG bytes once. Raylib flushes its batch first. MonoGame reads the backbuffer without a flip.
5. Complete all waiters with the same bytes. Write requested paths off the game thread.
6. Publish screenshot SSE events. Continue to `EndDrawing` or `Present`.
7. Update `/stats` snapshots on the game thread.

The coordinator handles four cases: no request, profiler only, agent only, and both. It isolates a write failure to the affected waiter. A crash or shutdown fails all pending waiters once.

## 6. Implementation slices

Sizes are relative: S is a small reviewable slice, M is a medium slice, and L is a large slice.

### Slice 0: Baseline and review decisions (S)

Confirm decisions D1 to D6. Create a feature branch from `e723e3b`. Record the baseline commands and results from section 2. Do not edit code before the decisions are resolved.

### Slice 1: `5nwv`, PNG capture, and Raylib flush (S)

Change the two diagnostics modules and `.fsi` files. Remove the OpenGL swap. Add `captureScreenshotPng` and a shared stream helper. Fix the Raylib flush in both file and memory capture. Add the MonoGame orientation test and the Raylib capture test. Add a `Fixed` changelog entry for each existing capture defect.

Exit criteria: the new DesktopGL test fails before the fix and passes after it. The decoded PNG matches the top-down readback. Existing visual suites still pass. `captureScreenshot` path output and directory creation remain compatible.

### Slice 2: Input contract, mapper, and overlay (M)

Implement the three `IInput` queries in both backends. Fix MonoGame snapshot order. Add complete parse tables. Reorder `InputServices` before `InputMapper`. Move the delta helpers and service factory to Core. Delete or delegate the backend `InputMapperDeltas` files. Add `InputOverlay`. Update the adaptive input mapper references, the two MVU builder call sites, shared tests, and the Core `InternalsVisibleTo` list.

Exit criteria: unit tests cover all enum names and aliases. They also cover held-state reads inside MonoGame delta callbacks, mapper edges, overlay merging, taps, `release_all`, queue limits, and adaptive subscriptions. Existing mapper tests pass after the ownership move. The new `createService` behavior is documented.

### Slice 3: Agent core and Raylib hosts (L)

Implement options, defaults, activation, argument parsing, and the three-case port rule. Add `AgentOptions`/`AgentConfig`, Program builders, and `GameConfig.Hidden`. Implement the strict HTTP parser, route handlers, control state machine, resource limits, screenshot coordinator, SSE hub, and shutdown path. Add `AdaptiveHeadless.Initialize`. Wire Raylib MVU and Raylib Adaptive hosts. Add a fake-host test driver for protocol, state, waiter, and crash tests. Add a real Raylib sample smoke test.

Exit criteria: all non-GPU protocol, security, state, and host-plan tests pass. A Raylib MVU sample and a Raylib Adaptive sample complete the live checks in section 8.3. No socket starts without an activation flag. An inactive host has no additional per-frame allocation.

### Slice 4: MonoGame hosts and backend parity (M)

Wire MonoGame MVU and MonoGame Adaptive. Preserve the Update/Draw split, defer `Exit()`, resync input after pause, and keep `SyncBackBuffer` on paused frames. Run the DesktopGL orientation test. Run the live DesktopGL checks. Check WindowsDX, DX12, and Vulkan orientation on `Platformer3D` or `PrimitiveGallery`. Record any backend gap.

Exit criteria: the live `PrimitiveGallery/MonoGL` and `Platformer3D/MonoGL` flows pass. The orientation test passes. Non-OpenGL backends show the same top-left and bottom-right markers.

### Slice 5: Driver lease, docs, changelog, and sample validation (M)

Add the optional driver lease. Update `/llms.txt`, add `docs/agent-bridge.md`, and update `CHANGELOG.md`. Run the full test matrix and the sample matrix. Prepare the sample validation branch. Do not update the committed submodule pointer until the Mibo change is accepted. Do not push without permission.

Exit criteria: the lease tests pass with a fake clock. The docs match the implemented routes and limits. The changelog groups the changes correctly. Sample smoke evidence covers both runtimes and both template architectures. No template file changes.

## 7. File change map

| Area | Files | Change |
| --- | --- | --- |
| Core input | [Input.fs](../../Mibo/src/Mibo.Core/Input.fs), [Input.fsi](../../Mibo/src/Mibo.Core/Input.fsi), [InputServices.fs](../../Mibo/src/Mibo.Core/InputServices.fs), [InputMapper.fs](../../Mibo/src/Mibo.Core/InputMapper.fs), [InputMapper.fsi](../../Mibo/src/Mibo.Core/InputMapper.fsi), [Mibo.Core.fsproj](../../Mibo/src/Mibo.Core/Mibo.Core.fsproj) | Add held queries, parse tables, and internal mapper helpers. Move `InputServices` earlier. Add `Mibo.MonoGame.Tests` to `InternalsVisibleTo`. |
| Core overlay and agent | New `InputOverlay.fsi` and `InputOverlay.fs`. New `AgentBridge.fsi` and `AgentBridge.fs`. [GameConfig.fs](../../Mibo/src/Mibo.Core/GameConfig.fs), [GameConfig.fsi](../../Mibo/src/Mibo.Core/GameConfig.fsi) | Add operations, overlay, agent options and server, `Hidden`, and compile entries. |
| MVU program | [Elmish.ProgramTypes.fs](../../Mibo/src/Mibo.Mvu/Elmish.ProgramTypes.fs), [Elmish.ProgramTypes.fsi](../../Mibo/src/Mibo.Mvu/Elmish.ProgramTypes.fsi), [Elmish.Program.fs](../../Mibo/src/Mibo.Mvu/Elmish.Program.fs), [Elmish.Program.fsi](../../Mibo/src/Mibo.Mvu/Elmish.Program.fsi) | Add `Agent`, defaults, `withAgent`, and `withAgentWith`. |
| Adaptive program | [AdaptiveProgram.fs](../../Mibo/src/Mibo.Adaptive.Mibo/AdaptiveProgram.fs), [AdaptiveProgram.fsi](../../Mibo/src/Mibo.Adaptive.Mibo/AdaptiveProgram.fsi), [Adaptive.Headless.fs](../../Mibo/src/Mibo.Adaptive.Mibo/Adaptive.Headless.fs), [Adaptive.Headless.fsi](../../Mibo/src/Mibo.Adaptive.Mibo/Adaptive.Headless.fsi) | Add `Agent`, builders, and `Initialize()`. |
| Backends | Raylib and MonoGame `Input.fs`. Both `InputMapperDeltas.fs` and `.fsi`. Raylib and MonoGame `Diagnostics.fs` and `.fsi`. [Raylib Window.fs](../../Mibo/src/Mibo.Raylib/Window.fs). Both backend `.fsproj` files. | Add held queries, fix snapshots, remove or delegate mapper helpers, add PNG capture, apply `Hidden`, update compile entries. |
| MVU hosts | [Raylib MVU Elmish.Runtime.fs](../../Mibo/src/Mibo.Raylib.Mvu/Elmish.Runtime.fs), [Raylib MVU InputMapper.fs](../../Mibo/src/Mibo.Raylib.Mvu/InputMapper.fs), [Raylib MVU Elmish.Program.fs](../../Mibo/src/Mibo.Raylib.Mvu/Elmish.Program.fs). [MonoGame MVU Runtime.fs](../../Mibo/src/Mibo.MonoGame.Mvu/Runtime.fs), [MonoGame MVU InputMapper.fs](../../Mibo/src/Mibo.MonoGame.Mvu/InputMapper.fs), [MonoGame MVU Program.fs](../../Mibo/src/Mibo.MonoGame.Mvu/Program.fs). Matching `.fsi` files. | Wire agent, overlay, clock rule, step state, capture, shutdown, and builder call sites. |
| Adaptive hosts | [Raylib Adaptive Runtime.fs](../../Mibo/src/Mibo.Raylib.Adaptive/Adaptive.Runtime.fs), [MonoGame Adaptive Runtime.fs](../../Mibo/src/Mibo.MonoGame.Adaptive/Adaptive.Runtime.fs) | Wire agent, initialize before listen, step loops, capture, and teardown. Check the two adaptive `InputMapper` comments. |
| Tests | New Core agent and overlay tests. Existing `InputMapperTests`. `Mibo.Mvu.Tests`. `Mibo.Adaptive.Mibo.Tests`. Both visual test projects and their `.fsproj` files. | Add parser, state, HTTP, mapper, overlay, activation, initialization, screenshot, and host tests. Update shared tests. |
| Docs | [CHANGELOG.md](../../Mibo/CHANGELOG.md). New `docs/agent-bridge.md`. `docs/index.md` if the docs site links it. | Add Added, Changed, Fixed, and Security entries. Document routes, limits, flags, and clock semantics. |
| Samples, validation only | Canonical `Program.fs` files listed in section 8.3. A temporary test driver. | Add builder lines on a validation branch. Do not commit template changes. Update the submodule pointer only after approval. |

## 8. Verification plan

### 8.1 Automated suites

Run all non-GPU tests from `Mibo`:

```powershell
dotnet test Mibo.slnx --configuration Debug --no-restore
```

The baseline is 1660 passed, 1 skipped, and 0 failed. After the change, the suite must still pass. Add new tests to `Mibo.Core.Tests` for the parser, protocol, state, overlay, mapper, and options. Add builder tests to `Mibo.Mvu.Tests` and `Mibo.Adaptive.Mibo.Tests`. Add backend tests where the backend owns the behavior.

Run the visual suites on a machine with a window and GPU:

```powershell
dotnet run --project src/Mibo.MonoGame.VisualTests -c Debug
dotnet run --project src/Mibo.Raylib.VisualTests -c Debug
dotnet run --project src/Mibo.MonoGame.VisualTests -c Debug -- --filter-test-case "screenshot"
```

On Windows ARM64, add `-r win-x64 --self-contained` as the repository instructions require. On this x64 host, no RID is needed. Before the fix, the new orientation test must fail. After the fix, both suites must pass.

### 8.2 Minimum protocol and state tests

| Area | Required cases |
| --- | --- |
| Auth and headers | Missing, wrong, duplicate, and both token forms on every route. Bad Host, wrong port, missing Host, and any Origin. Assert 401 or 403 before body read and before state change. |
| HTTP framing | Duplicate or conflicting Content-Length, Transfer-Encoding, chunked body, absolute-form, CONNECT, pipelined pair, bare LF, obs-fold, unknown Expect, and oversize headers or body. Assert one response, a close, and no state change. |
| Bounds | Idle connection, slow header, slow body, slow SSE reader, many connections, many waiters. Assert a deadline or 503 and normal frame time. |
| Allocation | Compare an inactive host, an active idle host, and repeated `UpdateStats` calls. Assert zero extra allocation on the inactive frame path. Assert no per-frame allocation in the active idle path beyond profiler window snapshots. |
| Token hygiene | Verbose mode, custom log sink, HTTP errors, SSE crash text, and `/llms.txt`. Assert the session token appears only on the bootstrap line and no driver token is logged. |
| Control | Quit before, during, and after a 600-frame burst. A second step while one is queued or active. Window close, `Dispose`, and a pending waiter on every path. Assert a fast stop and no hang. |
| Fixed step | `withFixedStep` at 1/60 and 1/120, a residual accumulator, `dt` of 1/60 and 1.0, and a program without fixed step. Assert documented host-frame and simulation-step counts on MVU and Adaptive. |
| Queue | Parallel input batches at, below, and above `MaxPendingInputs`. Failed parse leaves no state. Release all, key tap, and explicit key down in one batch. |
| Screenshots | Sixteen concurrent requests produce one readback. A request during capture waits for the next frame. A failed path write affects only its waiter. Profiler plus agent requests share one capture. |
| Path | Traversal, encoded traversal, absolute path, drive path, UNC path, ADS, device name, trailing dot or space, sibling prefix, and links. Assert 400 and no outside write. |
| SSE and crash | Fast, slow, and late subscribers. A pending waiter. Heartbeat and overflow. Assert the crash bound and documented loss, waiter failure, and cleanup. |
| Lifecycle | Occupied 17420 with and without a pin, port 0, two instances, bad arguments, and a second start. Assert the actual port and Host in `/llms.txt` and a clean stop. |
| Input names and values | Every non-Unknown key, mouse button, and gamepad button. `Esc`, `0..9`, bad slot, NaN, huge coordinate, and unknown field. Assert 400 or the documented alias. |

### 8.3 Live sample validation

Use a validation branch and run from a temporary directory. Add `withAgent` after `withInput` and before any MonoGame wrapper. Remove the lines again if the branch is not part of the final sample change.

| Target | Architecture | Main checks |
| --- | --- | --- |
| [PrimitiveGallery/Raylib](../../PrimitiveGallery/Raylib/Program.fs) | Adaptive Raylib | Startup line, token, `/llms.txt`, paused start, `key_tap` changes the screen, step count, PNG, SSE, `/stats`, `/quit`. |
| [PrimitiveGallery/MonoGL](../../PrimitiveGallery/MonoGL/MonoGL.fsproj) (source: [MonoDX12/Program.fs](../../PrimitiveGallery/MonoDX12/Program.fs)) | Adaptive MonoGame | Same checks on DesktopGL. Compare orientation with the Raylib frame. |
| [Platformer/Raylib](../../Platformer/Raylib/Program.fs) | MVU Raylib | `key_down` Right/W then step moves the player. `key_tap` Space jumps through `InputMapper`. |
| [Platformer3D/MonoGL](../../Platformer3D/MonoGL/MonoGL.fsproj) (source: [MonoDX12/Program.fs](../../Platformer3D/MonoDX12/Program.fs)) | MVU MonoGame | Step count, input, screenshot, `/quit`, and no crash. |
| Optional: Defli/MonoGL | Adaptive MonoGame | Real simulation with mapped input. |
| Optional: Defli3D/Raylib | Adaptive Raylib | `/stats` includes profiler data. |
| Optional: Platformer3D DX11/DX12/Vulkan | MVU MonoGame | Screenshot orientation parity. |

For each main target, run this shape:

```powershell
dotnet run --project PrimitiveGallery/Raylib -- --agent --agent-port 0
```

Use `--agent-paused` for input and step tests. Use `--agent-hidden` only on Raylib. Check that no flag opens no port and prints no startup line. Test the `MIBO_AGENT` path, port fallback, 401, 403, path rejection, and the `Expect: 100-continue` path with a body over 1 KB. Test a 429 burst, a 409 step race, SSE disconnect, window close, and a crash with a pending waiter.

### 8.4 Completion evidence

Record these results in the implementation PR or review note:

- Non-GPU test count and result.
- Visual test record before and after the `5nwv` fix.
- Each live target, command, and result.
- Backend orientation results for DesktopGL, DX11, DX12, and Vulkan.
- Confirmation that no template, package-version, or unrelated source change is present.
- Confirmation that Release builds with the documented `#if DEBUG` wiring start no socket.

## 9. Risks and open gaps

- The raw HTTP server is the main security risk. The strict subset, parser limits, and test matrix are not optional. A loopback token does not protect against another process that runs as the same user and can read console output.
- The issue's default screenshot path collides across processes and can write into the repository. D4 changes this default. The reviewer must approve or reject that change.
- `--agent-hidden` is not tested. Raylib may need a real hidden-window smoke test. MonoGame has no hidden-window support in this scope.
- Native DX12/Vulkan screenshot orientation is not verified. The managed OpenGL and DirectX paths have source evidence. Manual backend checks remain required.
- The GPU visual tests do not run in CI. A green CI result does not cover screenshot orientation or live hosts.
- AOT is not verified by a build. The code uses manual JSON and no reflection, but the claim remains a design claim.
- The `IInput` addition and direct record construction are source-breaking. The `createService` behavior also changes for Raylib's manual mapper. Both belong in `Changed` with a clear breaking note.
- The agent clock is scoped to active sessions. If the reviewer prefers one clock for all MVU runs, D1 must change.
- SSE is best effort, `async=1` can lose events, and hardware plus synthetic delta streams can overlap. These limits must be in `/llms.txt` and the guide.
- `gb8k` remains out of scope. No template, CLI, MCP server, game-state command, or MonoGame hidden-window work is included.

## 10. Definition of done

- All new public values have `.fsi` entries, XML docs, and tests.
- The `5nwv` test fails before the fix and passes after it. Raylib file and memory capture flush before readback.
- The four hosts pass the live matrix. Inactive runs open no socket.
- The protocol, security, path, state, queue, and lifecycle tests pass on the non-GPU suite.
- The full non-GPU suite, visual suites, and sample suites pass. Record any backend gap.
- The changelog, `/llms.txt`, and agent guide match the code.
- The worktree contains no template changes, new packages, or unrelated edits.
- A reviewer resolves D1 to D6 before Slice 1 starts.

## References

- [Mibo issue #146](https://github.com/AngelMunoz/Mibo/issues/146)
- [MonoGame 3.8.6 OpenGL back-buffer read](https://github.com/MonoGame/MonoGame/blob/v3.8.6/MonoGame.Framework/Platform/Graphics/GraphicsDevice.OpenGL.cs#L1365-L1387)
- [MonoGame 3.8.6 DirectX back-buffer read](https://github.com/MonoGame/MonoGame/blob/v3.8.6/MonoGame.Framework/Platform/Graphics/GraphicsDevice.DirectX.cs#L1032-L1116)
- [MonoGame 3.8.6 Game loop](https://github.com/MonoGame/MonoGame/blob/v3.8.6/MonoGame.Framework/Game.cs)
- [raylib 6.0 `SetConfigFlags`](https://github.com/raysan5/raylib/blob/6.0/src/rcore.c#L1864-L1871)
- [raylib 6.0 `ExportImageToMemory`](https://github.com/raysan5/raylib/blob/6.0/src/rtextures.c#L704-L729)
- [raylib 6.0 `ReadScreenPixels`](https://github.com/raysan5/raylib/blob/6.0/src/rlgl.h#L3802-L3837)
- [raylib-cs 8.1.0 `Raylib.cs`](https://github.com/raylib-cs/raylib-cs/blob/v8.1.0/Raylib-cs/interop/Raylib.cs#L1926-L1929)
