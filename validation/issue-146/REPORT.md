# Issue #146 Agent Bridge: Validation Report

**Date:** 2026-12-18

**Status:** Pass on Raylib, MonoDX12, and MonoVK. MonoVK uses the Vulkan offscreen render-target workaround. MonoVK also passes in WSL Debian.

**Result:** An agent can drive the Raylib, MonoDX12, and MonoVK builds of `Platformer` with natural controls. It crosses chasms without user interaction. The 30 one-second frames show the player's advance.

## Branch stack

All branches are local. Nothing was pushed.

| Branch | Commit | Subject |
| --- | --- | --- |
| `feat/146-screenshot-capture` | `fbb886c` | fix: correct screenshot capture orientation and flush |
| `feat/146-input-overlay` | `aa806df` | feat: unify input mapping and add synthetic input overlay |
| `feat/146-agent-bridge` | `f07a65e` | feat: add authenticated localhost agent bridge |
| `feat/146-agent-bridge` | `d77eff6` | fix: use offscreen render targets for MonoGame Vulkan screenshots |
| `feat/146-agent-bridge` | `aadf1b0` | fix: support MonoGame Vulkan screenshots for 3D renderers |

`Mibo.Samples` stays on `main`. Its sample wiring and this validation record are on `main`.

## Results summary

| Platformer target | Driving | 30-frame capture | Verdict |
| --- | --- | --- | --- |
| `Platformer/Raylib` | Pass | 30/30 frames, 1280x720 | **Pass** |
| `Platformer/MonoDX12` | Pass | 30/30 frames, 1280x720 | **Pass** |
| `Platformer/MonoVK` (Windows) | Pass | 30/30 frames, 1280x720 | **Pass**, offscreen target |
| `Platformer/MonoVK` (WSL Debian) | Pass | 30/30 frames, 1280x720 | **Pass**, offscreen target |
| `Platformer3D/MonoVK` (Windows) | Smoke only | 3/3 frames, 1280x720 | **Smoke pass**, 3D world and HUD |

`Platformer/MonoVK` shares `Platformer/MonoDX12/Program.fs`.

## Validation method

The PowerShell driver is [`run-platformer-pulse-validation.ps1`](run-platformer-pulse-validation.ps1). It starts the built game with:

```powershell
<game>.exe --agent --agent-paused --agent-port 0
```

The WSL driver is [`run-platformer-pulse-validation-wsl.py`](run-platformer-pulse-validation-wsl.py). It uses the same commands.

The agent reads the port and token from the `[Mibo.Agent]` startup line. It uses only the public HTTP API:

- `POST /input` sends `key_down Right` once.
- `POST /input` pulses `Space`: down for 35 frames, up for 40 frames. The first press is at frame 30. The period is 75 frames.
- `POST /step?frames=60&dt=0.0166666667` advances one simulated second.
- `GET /screenshot` saves the frame at that boundary.
- `POST /input {"type":"release_all"}` and `POST /quit` finish the run.

No game-specific state, save file, or debug endpoint was used. No human input was sent during the runs.

The 30 screenshots in each passing directory are one second apart in simulated time. Each PNG is a direct response from `GET /screenshot`.

Reproduce the runs from the repository root after `dotnet build Mibo.Samples.slnx`:

```powershell
./validation/issue-146/run-platformer-pulse-validation.ps1 `
  -Exe Platformer/Raylib/bin/Debug/net11.0/Raylib.exe `
  -Label raylib -PulseStart 30 -PulsePeriod 75 -PulseHold 35 -OffsetFrames 30

./validation/issue-146/run-platformer-pulse-validation.ps1 `
  -Exe Platformer/MonoDX12/bin/Debug/net11.0-windows/MonoDX12.exe `
  -Label monodx12 -PulseStart 30 -PulsePeriod 75 -PulseHold 35

./validation/issue-146/run-platformer-pulse-validation.ps1 `
  -Exe Platformer/MonoVK/bin/Debug/net11.0/MonoVK.exe `
  -Label monovk -PulseStart 30 -PulsePeriod 75 -PulseHold 35 -OffsetFrames 30
```

For WSL Debian:

```bash
python3 validation/issue-146/run-platformer-pulse-validation-wsl.py \
  --exe ~/repos/Mibo.Samples/Platformer/MonoVK/bin/Debug/net11.0/MonoVK \
  --out validation/issue-146/monovk-wsl --offset 0
```

The world seed is random for each process. A new run can produce a different world.

### Capture layout

| Run | Warm-up | Frame numbers | Simulated time | Output |
| --- | --- | --- | --- | --- |
| Raylib | 30 frames | 90..1830 | 1.500 s..30.500 s | 30 unique PNG hashes |
| MonoDX12 | none | 60..1800 | 1.000 s..30.000 s | 30 unique PNG hashes |
| MonoVK Windows | 30 frames | 90..1830 | 1.500 s..30.500 s | 30 unique PNG hashes |
| MonoVK WSL | none | 60..1800 | 1.000 s..30.000 s | 30 unique PNG hashes |

Raylib and MonoVK Windows use a 0.5 s warm-up so the first sample is at 1.5 s. The 30 frames still span 29 seconds at 1 s spacing. The run advances 30.5 simulated seconds in total.

## Raylib result

Directory: [`raylib`](raylib). See [`manifest.json`](raylib/manifest.json), [`contact-sheet.png`](raylib/contact-sheet.png), and `frame-01.png` through `frame-30.png`.

- 30 of 30 screenshots captured at 1280x720.
- Simulated frame range 90..1830. Simulated time 30499.878 ms.
- All 30 hashes are unique.
- The player stays visible and advances through the world.
- Frames 12 through 16 show the chasm sequence: the player leaves a platform, is airborne across a gap, and stands on the next platform. See `frame-12.png` through `frame-16.png`.

## MonoDX12 result

Directory: [`monodx12`](monodx12). See [`manifest.json`](monodx12/manifest.json), [`contact-sheet.png`](monodx12/contact-sheet.png), and `frame-01.png` through `frame-30.png`.

- 30 of 30 screenshots captured at 1280x720.
- Simulated frame range 60..1800. Simulated time 29999.88 ms.
- All 30 hashes are unique.
- The player stays visible and advances through the world.
- Frames 4 through 8 show the chasm sequence: the player stands at the edge, is airborne over the gap, and lands on the next platform. See `frame-04.png` through `frame-08.png`.

The process exited after `POST /quit`. Its stdout did not contain the `[Mibo.Agent] Stopped` line that Raylib prints.

## MonoVK result

Directory: [`monovk`](monovk). See [`manifest.json`](monovk/manifest.json), [`contact-sheet.png`](monovk/contact-sheet.png), and `frame-01.png` through `frame-30.png`.

- Windows, AMD Radeon(TM) Graphics, AMD proprietary driver 26.12.1.
- 30 of 30 screenshots captured at 1280x720.
- Simulated frame range 90..1830. Simulated time 30499.878 ms.
- All 30 hashes are unique.
- The chunk counter moves from 49 to 56 to 63. It does not return to 49, so the run shows continued advance and no respawn.
- The player stays visible in all frames.
- Frames 11 through 15 show the chasm sequence: the player stands at the edge, is airborne over a gap, and lands on the next platform. See `frame-11.png` through `frame-15.png`.

An earlier MonoVK attempt fell at a chasm and respawned. Its chunk counter stayed at 49. I did not count that attempt as a pass. The passing Windows run uses a 0.5 s warm-up.

### MonoVK in WSL Debian

Directory: [`monovk-wsl`](monovk-wsl). See [`manifest.json`](monovk-wsl/manifest.json), [`contact-sheet.png`](monovk-wsl/contact-sheet.png), and `frame-01.png` through `frame-30.png`.

- WSL Debian 13, WSL2 kernel 6.18.58.1, .NET SDK 11.0.101.
- WSLg Xlib surface. The game selected llvmpipe (LLVM 19.1.7, 256 bits), Vulkan 1.4.305.
- 30 of 30 screenshots captured at 1280x720.
- Simulated frame range 60..1800. Simulated time 29999.88 ms.
- All 30 hashes are unique.
- The chunk counter moves from 49 to 56. It does not return to 49, so the run shows advance and no respawn.
- The player stays visible in all frames.
- An earlier WSL attempt fell and respawned. I did not count that attempt as a pass.

## Vulkan failure and workaround

Before the workaround, MonoVK failed on the first screenshot request. `GET /screenshot` returned 200, then the next step timed out and the game loop stopped. The same failure occurred on the Windows AMD driver and on WSL llvmpipe. Pre-workaround evidence is in [`monovk-blocked`](monovk-blocked) and [`monovk-wsl-blocked`](monovk-wsl-blocked).

Static analysis of `E:\MonoGame` found the likely cause in `MGG_GraphicsDevice_GetBackBufferData`. That function submits the active frame command buffer and signals the swapchain semaphores. `MGG_GraphicsDevice_Present` then submits the same command buffer and waits on the same acquire semaphore again. Only one acquire signal exists.

The workaround uses an offscreen `RenderTarget2D` and `GetData` instead of the back-buffer readback. The host blits the target before the read. `Renderer2D` keeps the target across camera, immediate, and post-process passes. DesktopGL and DX12 keep the existing path.

Details and the render-target probe are in [`monogame-vulkan-workaround.md`](monogame-vulkan-workaround.md) and [`rtprobe`](rtprobe).

## 3D check

The Vulkan screenshot defect applies to 3D MonoGame games too. The host workaround is shared, but 3D has two additional needs.

- The offscreen target uses `Depth24`, because the 3D forward pass uses depth.
- The 3D forward pipeline uses the offscreen target as the final post-process destination. `ShadowPass` already saves and restores the bound target.

Platformer3D does not use post-process commands. I added the Debug agent wiring to `Platformer3D/MonoDX12/Program.fs` and ran a short MonoVK smoke. Directory: [`platformer3d-monovk-smoke`](platformer3d-monovk-smoke). The run captured the 3D world and the 2D HUD/minimap at 1280x720. It ran three frames with no jump pulse. One frame shows the sky during a fall transition. The 3D world is visible in the other frames.

This is a smoke check, not a 30-second 3D validation. The 3D post-process target change compiles but was not live-tested.

## Smoke checks

A Raylib instance was also checked against the HTTP basics:

- A request without the bearer token returns 401.
- `GET /screenshot?path=shot-path.png` returns 200. The PNG exists at the canonical path under the process screenshot root.
- `POST /driver` returns 200 with a driver token. A locked `POST /input` returns 409 `driver_locked`. A request with `X-Driver-Token` returns 202. `DELETE /driver` returns 200.
- `GET /events` opens a streaming response. The test did not consume a complete SSE session.

## Build and test evidence

- `dotnet build Mibo/Mibo.slnx --no-restore`: success.
- `dotnet test Mibo/Mibo.slnx --configuration Debug --no-restore`: 1662 passed, 1 skipped, 0 failed.
- `Mibo.MonoGame.VisualTests`: 6 passed, 0 failed. This includes the screenshot orientation test.
- `Mibo.Raylib.VisualTests`: 6 passed, 0 failed. This includes the capture flush test.
- `dotnet build Mibo.Samples.slnx --no-restore`: success.
- Sample suites: 17 + 109 + 105 + 23 + 134 = 388 passed, 0 failed.
- WSL `dotnet build Platformer/MonoVK/MonoVK.fsproj`: success. A full WSL solution build fails in existing FPSSample shader compilation because `MGFXC` requires Wine on Linux.
- `dotnet build Platformer3D/MonoVK/MonoVK.fsproj`: success. A 3-frame Windows smoke captured the 3D scene and HUD.

## Deferred items

- AOT publish validation is deferred. The bridge uses manual JSON and no reflection.
- The 3D workaround was smoke-tested without post-process commands. A full 30-second 3D validation was not run. Custom 3D pipelines that set their own back-buffer target are not covered.
- The upstream `MGG_GraphicsDevice_GetBackBufferData` defect remains. Direct calls to `MonoGameDiagnostics.captureScreenshot` keep the old path.
- Adaptive hosts compile against the bridge. The live validation used the MVU Platformer hosts.

## Review files

- Implementation plan: [`docs/plans/issue-146-agent-bridge.md`](../../docs/plans/issue-146-agent-bridge.md)
- Agent guide: [`Mibo/docs/agent-bridge.md`](../../Mibo/docs/agent-bridge.md)
- Vulkan workaround: [`monogame-vulkan-workaround.md`](monogame-vulkan-workaround.md)
