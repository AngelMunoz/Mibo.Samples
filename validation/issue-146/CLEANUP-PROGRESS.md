# Issue #146 stack cleanup progress

State: work in progress. Stack top is local commit `fe0c2d9`. No push has been done.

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

## Verification

- `dotnet build Mibo/Mibo.slnx --no-restore`: success.
- `dotnet test Mibo/Mibo.slnx --configuration Debug --no-restore`: 1650 passed, 1 skipped, 0 failed.
- Added `private` lines in the stack diff: 0.
- Added XML doc lines in `.fs` files of the stack diff: 0.
- Visual tests: MonoGame 6/6 passed and Raylib 6/6 passed after the API change.
- Agent tests: none yet.

## Audit correction

The claim that `AdaptiveHeadless.Frame` can be default before the first `Step` is false. `ensureInitialized` already forces the first frame on `main` at `Adaptive.Headless.fs:175-176`, and the new `Initialize` calls `ensureInitialized`. The first-frame audit item is not a defect.

## Remaining work

- Refactor `AgentServer` (about 1775 lines) and route parsing into module functions with a light factory. Audit high finding.
- Fix AgentBridge function-parameter counts, typed errors, startup validation, startup cleanup, and nested match levels.
- Remove per-frame host closures, tuple helpers, and duplicated helper blocks.
- Gate MonoGame Vulkan offscreen work on pending screenshots.
- Add windowless CI use-case tests, including `AdaptiveHeadless.Initialize`.
- Add windowed non-CI agent/input use-case tests for Raylib MVU and MonoGame Adaptive.
- Re-run visual tests, apply formatting, and update the PR stack.
