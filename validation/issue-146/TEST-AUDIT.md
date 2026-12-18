# Issue #146 stack: test audit

Audit date: 2026-12-18. Stack top: `2bd6123`. No stack code changed in this audit.

## What the project documents

- `Mibo/src/Mibo.Adaptive/AGENTS.md`: "Test at the public API level only. Never test node internals."
- `Mibo/docs/mvu/headless.md`: use the headless runner to play the game and assert the model.
- `Mibo/docs/adaptive/headless.md`: post inputs, step the game, assert the frame. Use `StepUntil` for play-until-condition tests.
- `Mibo.Samples/AGENTS.md`: the samples exist to validate framework changes through real usage.

The new code does not follow this direction. New tests are isolated calls to parsing helpers. The new bridge, overlay, and agent flow have no tests.

## Coverage of the current stack

The feature covers all four host lanes:

| Model | Raylib | MonoGame |
| --- | --- | --- |
| MVU | `Mibo.Raylib.Mvu/Elmish.Runtime.fs` | `Mibo.MonoGame.Mvu/Runtime.fs` |
| Adaptive | `Mibo.Raylib.Adaptive/Adaptive.Runtime.fs` | `Mibo.MonoGame.Adaptive/Adaptive.Runtime.fs` |

The public builders exist for both models: `Program.withAgent`/`withAgentWith` and `AdaptiveProgram.withAgent`/`withAgentWith`. All four hosts construct `InputOverlay` and `AgentServer`. The MonoGame lanes also include the Vulkan screenshot workaround and the 3D forward-pipeline target fix.

Current live validation covers only the MVU model: Raylib, MonoDX12, MonoVK, and a MonoVK 3D smoke. The Adaptive hosts compile but have no live run. The feature should keep all four lanes.

CI excludes the visual test projects. `.github/workflows/ci.yml:34-37` says the visual tests need a window and graphics device and stays out of the GPU-free job.

## Current test changes in the stack

The stack changes 3 test files.

| File | Change | Shape | Verdict |
| --- | --- | --- | --- |
| `src/Mibo.Core.Tests/InputMapperTests.fs` | +41 lines, 2 new test cases | Calls `KeyCode.tryParse`, `MouseButtonCode.tryParse`, and `GamepadButtonCode.tryParse` directly. | Unit tests. Baggage. |
| `src/Mibo.MonoGame.VisualTests/VisualSmokeTests.fs` | +190/-1 | Builds a public renderer and view, renders a frame, calls public screenshot APIs, decodes PNGs, and asserts pixel regions. | Use case through public API. Keep. |
| `src/Mibo.Raylib.VisualTests/VisualSmokeTests.fs` | +206/-1 | Same use case on Raylib. | Use case through public API. Keep. |

There are no other added tests.

## Existing tests that touch moved code

`src/SharedTests/InputMapperTests.fs` has five pre-existing test cases that call internal `InputMapperDeltas.buildActions` directly:

- KeyCombo starts when all keys are pressed individually.
- KeyCombo releases when any key is released.
- Synonym bindings: Started is a transition; Released only at full release.
- KeyCombo does not trigger from mouse events.
- Multiple combos with shared keys.

These were already internal tests on `main`. They do not exercise the public host path. If `buildActions` is hidden from the signature file, these tests must move to public-path scenarios or be removed.

## New API without public-path tests

The new stack adds these public or host behaviors. None has a test that calls the public path.

| Feature | Public path | Current tests |
| --- | --- | --- |
| Agent bridge options and startup | `Program.withAgent`, `withAgentWith`, `AgentOptions`, `AgentConfig` | None |
| Authenticated loopback HTTP | `GET /llms.txt`, `/stats`, `/screenshot`, `/events`; `POST /input`, `/step`, `/pause`, `/resume`, `/quit`, `/driver` | None |
| Synthetic input | `POST /input` through the host and `InputOverlay` | None |
| Input mapper service | Host registration with the input mapper and an `InputMap` subscription | None for `createService` or the new `attachDeltas` |
| Key name parsing | `POST /input` names and the public `tryParse` functions | 2 unit test cases only |
| Held input queries | `IInput.IsKeyDown`, `IsMouseButtonDown`, `IsGamepadButtonDown` | None |
| Screenshot public API | `MonoGameDiagnostics.captureScreenshot`, `captureScreenshotPng`; Raylib equivalents | 1 use-case visual test per backend |
| Vulkan screenshot workaround | Vulkan host plus agent screenshot | Manual validation only |
| 3D Vulkan screenshots | 3D host plus agent screenshot | Manual smoke only |
| Adaptive `StartPaused` first frame | Adaptive hosts with the agent | None |

## What is "baggage"

The following tests are not use cases and should go:

- The two new `parseTests` cases in `Mibo.Core.Tests`. Key parsing is already covered if the agent integration test sends real key names through `POST /input`.
- The five legacy internal `buildActions` cases if we remove the internal test hook. Their behavior should be proven through a host with a public mapping subscription, not through the internal builder.

The screenshot visual tests are use cases through the public renderer and capture API. They should stay.

## Proposed test shape

Use one public-path integration suite per host lane, not batches of isolated helper tests.

Split by window requirement:

- Windowless checks go in the normal CI test suite. They must use public API only.
- Windowed checks go in the visual/non-CI test lane. They must use public host APIs.
- No new internal test hooks.

### 1. Agent bridge use case

Run a minimal real game through `Program.withAgentWith` with a hidden window in the non-CI lane.

Cover at least one MVU lane and one Adaptive lane, and at least one Raylib and one MonoGame lane. A small matrix of Raylib MVU and MonoGame Adaptive covers both models and both backends. All four feature lanes stay in the code.

Drive it over HTTP only:

1. Confirm an unauthenticated request is rejected.
2. Read `/llms.txt` and `/stats`.
3. Claim the driver lease. Confirm a second writer is rejected.
4. Send `POST /input` with `key_down Right`. Step N frames. Assert that the model position advances and the screenshot shows the new position.
5. Send `key_tap Space`. Step one frame. Assert that Started fires once and the release happens on the next poll.
6. Test `release_all`, pause/resume, `/step` frame counts, and `/quit`.
7. Assert that `POST /screenshot` returns a valid 1280x720 PNG. Exercise `?path=` within the root and reject traversal.

This exercises the bridge, input parser, overlay, input mapper, screenshot capture, and host lifecycle through public paths.

### 2. Input mapping use case

Use a public `InputMap` with a real host subscription in the same windowed lane. Send input through the agent API:

- Press and hold a key. Assert `Held` and `Started`.
- Press a synonym binding. Assert that no second `Started` fires.
- Release one synonym while the other is held. Assert that `Released` does not fire.
- Use a combo. Assert that it starts only when all keys are held.
- Run a fast tap between two steps. Assert that both edges are observed.

This replaces the five internal `buildActions` tests without exposing the builder.

### 3. Screenshot and Vulkan use cases

Keep the two new visual screenshot tests.

Add one agent-level screenshot use case that runs on MonoVK in Windows CI. It should:

- Draw a known scene.
- Request `/screenshot`.
- Verify the image is upright, 1280x720, and shows the expected pixels.
- Continue stepping after the capture. A hang after the first screenshot is the regression that the Vulkan workaround fixes.

### 4. Existing validation scripts

The Platformer 30-frame validation is a use case through the public agent API. Keep it. It is not a substitute for a repeatable test suite because it uses a random world and a manual driver.

### 5. Windowless CI candidates

- `AdaptiveHeadless.Initialize`: a windowless public path. A use-case test can initialize an adaptive program and check the first frame or first step behavior.
- Public `InputMap` and `ActionState` mapping scenarios: windowless, but pre-existing tests already cover part of this API.
- The agent bridge host itself cannot run without a window. It should not get a fake windowless unit test.

Delete `parseTests` from `Mibo.Core.Tests`. Key parsing belongs in the windowed agent input use case.

Migrate or remove the five internal `buildActions` cases once `buildActions` is hidden.

## Facts that support the plan

- Existing tests: 1662 passed, 1 skipped. Visual suites: 6/6 each. Samples: 388 passed.
- The two visual screenshot tests exercise the new public capture APIs and decode real pixels.
- The new bridge, overlay, and agent host flow have no test references in any project.
- The new key parse unit tests are the only added unit tests in the stack.
