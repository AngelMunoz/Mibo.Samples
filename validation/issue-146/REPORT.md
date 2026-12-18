# Issue #146 Agent Bridge: Validation Report

**Date:** 2026-12-18

**Status:** Raylib and MonoDX12 pass the full 30-second validation. MonoVK is blocked by its Vulkan screenshot path on Windows and on WSL Debian.

**Result:** An agent can drive the Raylib and MonoDX12 builds of `Platformer` with natural controls. It crosses chasms without user interaction. The 30 one-second frames show the player's advance.

## Branch stack

All branches are local. Nothing was pushed.

| Branch | Commit | Subject |
| --- | --- | --- |
| `feat/146-screenshot-capture` | `fbb886c` | fix: correct screenshot capture orientation and flush |
| `feat/146-input-overlay` | `aa806df` | feat: unify input mapping and add synthetic input overlay |
| `feat/146-agent-bridge` | `f07a65e` | feat: add authenticated localhost agent bridge |

`Mibo.Samples` stays on `main`. Its sample wiring and this validation record are on `main`.

## Results summary

| Platformer target | Driving | 30-frame capture | Verdict |
| --- | --- | --- | --- |
| `Platformer/Raylib` | Pass | 30/30 frames, 1280x720 | **Pass** |
| `Platformer/MonoDX12` | Pass | 30/30 frames, 1280x720 | **Pass** |
| `Platformer/MonoVK` | Input and step pass while no screenshot is requested | 1 frame, then a step timeout | **Blocked** on Vulkan screenshot capture |
| `Platformer/MonoVK` in WSL Debian | Input and step pass while no screenshot is requested | 1 frame, then a step timeout | **Blocked** on Vulkan screenshot capture |

`Platformer/MonoVK` shares `Platformer/MonoDX12/Program.fs`. The wiring is correct. The blocker is below the bridge, in the MonoGame Vulkan back-buffer capture path.

## Validation method

The driver is [`run-platformer-pulse-validation.ps1`](run-platformer-pulse-validation.ps1). It starts the built game with:

```powershell
<game>.exe --agent --agent-paused --agent-port 0
```

It reads the port and token from the `[Mibo.Agent]` startup line. It uses only the public HTTP API:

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
```

The world seed is random for each process. A new run can produce a different world.

### Capture layout

| Run | Warm-up | Frame numbers | Simulated time | Output |
| --- | --- | --- | --- | --- |
| Raylib | 30 frames | 90..1830 | 1.500 s..30.500 s | 30 unique PNG hashes |
| MonoDX12 | none | 60..1800 | 1.000 s..30.000 s | 30 unique PNG hashes |

Raylib uses a 0.5 s warm-up so the first sample is at 1.5 s. The 30 frames still span 29 seconds at 1 s spacing. The run advances 30.5 simulated seconds in total.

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

## MonoVK blocker

Directory: [`monovk-blocked`](monovk-blocked). It contains the first frame and the process log.

Observed sequence:

1. `Platformer/MonoVK.exe --agent --agent-paused --agent-port 0` starts and serves HTTP.
2. `POST /input` and the first `POST /step` (60 frames) return 200. `GET /screenshot` returns frame 1 at 1280x720.
3. The next `POST /step` times out. The bridge returns 503 `request_timeout`.
4. The window becomes unresponsive. `/stats` still reports frame 60. `POST /quit` returns 202, but the process does not exit.

Isolation:

- Five consecutive 60-frame `POST /step` calls without a screenshot succeed. Frames 60..300 pass.
- After one `GET /screenshot`, the next `POST /step` times out.
- The same capture path works on DesktopGL and DX12. The 30-frame DX12 and Raylib runs pass.
- The native Vulkan back-buffer readback was not verified by the issue research. This run exposes a failure in that path.

This is a documented blocker, not a passed validation. I did not use a different capture method to hide it.

The Windows machine exposes one Vulkan physical device. `vulkaninfo --summary` reports an AMD Radeon(TM) Graphics device with the AMD proprietary driver 26.12.1, Vulkan 1.4.315, and conformance 1.4.0.0. The saved output is in [`monovk-blocked/windows-vulkaninfo.txt`](monovk-blocked/windows-vulkaninfo.txt). The WSL run uses Mesa llvmpipe 25.0.7. The failure therefore repeats across the Windows AMD driver and the WSL software driver. That evidence points to the MonoGame Vulkan screenshot path more than a single faulty Windows driver. A native Linux hardware Vulkan driver remains untested.

## WSL Debian re-test

The Windows hypothesis was that MonoGame Vulkan works better on Linux. I re-tested in WSL Debian.

Evidence is in [`monovk-wsl-blocked`](monovk-wsl-blocked). The environment was:

- Debian GNU/Linux 13 (trixie), WSL2 kernel 6.18.58.1.
- .NET SDK 11.0.101.
- WSLg display `DISPLAY=:0` and `WAYLAND_DISPLAY=wayland-0`.
- Vulkan loader 1.4.309, Mesa 25.0.7, and the `lvp` ICD.
- The game reported `Selected GPU: llvmpipe (LLVM 19.1.7, 256 bits)`.

I copied `Mibo.Samples` and its git metadata into `/home/daniel/repos/Mibo.Samples`. `dotnet build Platformer/MonoVK/MonoVK.fsproj` succeeded. The full solution build failed in existing FPSSample content shader compilation because `MGFXC` requires Wine on Linux. That failure is unrelated to the bridge.

Test matrix:

| Setup | Result |
| --- | --- |
| Xlib surface, default ICD selection | Step 60 frames: 200. Screenshot: 200. Next step: timeout. |
| SDL Wayland surface | Step 60 frames: 200. Screenshot: 200. Next step: timeout. |
| Wayland plus `VK_ICD_FILENAMES=lvp_icd.json` | Step 60 frames: 200. Screenshot: 200. Next step: timeout. |
| `gfxstream_vk_icd.json` only | Startup fails: the ICD lacks `VK_KHR_surface`. |
| Screenshot at frame 0, then step | Screenshot: 200. The next step times out and `/stats` leaves `stepInFlight=true`. |
| Five 60-frame steps with input, no screenshots | All 200, frames 60..300. `/quit` returns 202 and the process exits. |

The WSL run has the same failure as Windows. The failure follows the first Vulkan screenshot request. Driving, stepping, input, and quit work before that request. I did not find a working capture combination with the available WSL Vulkan drivers or either display surface.

A real fix needs Vulkan back-buffer readback work in the MonoGame native backend or a different capture path. That is separate from the agent bridge and the DesktopGL `5nwv` fix.

Reproduction scripts are in this directory: `wsl-monovk-smoke.sh`, `wsl-monovk-probe.sh`, `wsl-monovk-steps.sh`, and `collect-wsl-evidence.sh`.

A workaround candidate uses `RenderTarget2D.GetData` instead of the back-buffer readback. A five-frame probe passes on the Windows AMD driver and on WSL llvmpipe. The host integration is not done. See [`monogame-vulkan-workaround.md`](monogame-vulkan-workaround.md).

## Smoke checks

A Raylib instance was also checked against the HTTP basics:

- A request without the bearer token returns 401.
- `GET /screenshot?path=shot-path.png` returns 200. The PNG exists at the canonical path under the process screenshot root.
- `POST /driver` returns 200 with a driver token. A locked `POST /input` returns 409 `driver_locked`. A request with `X-Driver-Token` returns 202. `DELETE /driver` returns 200.
- `GET /events` opens a streaming response. The test did not consume a complete SSE session.

## Build and test evidence

- `dotnet build Mibo/Mibo.slnx --no-restore`: success.
- `dotnet test Mibo/Mibo.slnx --configuration Debug --no-restore`: 1662 passed, 1 skipped, 0 failed.
- `Mibo.MonoGame.VisualTests`: 6 passed, 0 failed. This includes the new screenshot orientation test.
- `Mibo.Raylib.VisualTests`: 6 passed, 0 failed. This includes the new capture flush test.
- `dotnet build Mibo.Samples.slnx --no-restore`: success.
- Sample suites: 17 + 109 + 105 + 23 + 134 = 388 passed, 0 failed.

## Deferred items

- AOT publish validation is deferred. The bridge uses manual JSON and no reflection.
- MonoVK screenshot capture needs a separate Vulkan back-buffer fix. Driving and stepping work on MonoVK without screenshots.
- Adaptive hosts compile against the bridge. The live validation used the MVU Platformer hosts.

## Review files

- Implementation plan: [`docs/plans/issue-146-agent-bridge.md`](../../docs/plans/issue-146-agent-bridge.md)
- Agent guide: [`Mibo/docs/agent-bridge.md`](../../Mibo/docs/agent-bridge.md)
