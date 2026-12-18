# MonoGame Vulkan screenshot workaround

This document records the static finding, the render-target probe, and the implemented workaround.

## Static finding

`MGG_GraphicsDevice_GetBackBufferData` ends and submits the active frame command buffer. It waits on `frame.imageAcquiredSemaphore` and signals the swapchain `renderCompleteSemaphore`. It then re-begins the same frame command buffer.

`MGG_GraphicsDevice_Present` later submits that same command buffer again. It waits on the same acquire semaphore and signals the same completion semaphore. Only one acquire signal exists, so the second wait blocks.

Key points:

- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:4273-4389` is `MGG_GraphicsDevice_GetBackBufferData`.
- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:2610-2655` is `MGG_GraphicsDevice_Present`.
- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:2259-2265` acquires an image only when `image_index == -1`.
- Mibo calls the readback inside `Draw`, before Present: `Mibo/src/Mibo.MonoGame.Mvu/Runtime.fs:365`.

The failure follows the first Vulkan screenshot request. It occurs with the AMD proprietary driver and with Mesa llvmpipe.

## Workaround

`RenderTarget2D.GetData` uses `MGG_Texture_GetData`, not `MGG_GraphicsDevice_GetBackBufferData`. The texture path uses `MGVK_FlushCommands`, which submits the active command buffer with a fence and no swapchain semaphores. It then restarts the command buffer. It does not consume the acquire semaphore again.

The readback must happen after the target is blitted. The blit samples the target, which makes `texture->frame == device->frame`. `MGG_Texture_GetData` then flushes the current frame. Without the blit first, the readback returns the previous frame.

Implemented path:

1. `MonoGameDiagnostics.OffscreenScreenshot` owns a `RenderTarget2D` and a `SpriteBatch`.
2. On Vulkan, the MonoGame hosts draw into the target when the agent or profiler is active.
3. `Renderer2D` keeps that target across `endCamera`, `drawImmediate`, and the last post-process pass.
4. `EndDrawAndBlit` binds the backbuffer and blits the target.
5. `CapturePng` reads the target with `GetData` and encodes the PNG.
6. DesktopGL and DX12 use the existing path.

## Probe result

The probe is in [`rtprobe`](rtprobe). It clears a 640x360 target to a new color each frame, blits the target to the back buffer, then reads it with `GetData` for five frames.

| Platform | Backend | GPU | Result |
| --- | --- | --- | --- |
| Windows | Vulkan | AMD Radeon(TM) Graphics | 5/5 current-frame reads, clean exit |
| WSL Debian 13 | Vulkan | llvmpipe (LLVM 19.1.7) | 5/5 current-frame reads, clean exit |

Expected colors were `{R:10 G:20 B:60 A:255}` through `{R:90 G:20 B:60 A:255}`. Every read matched the current frame. Logs: [`windows-run.log`](rtprobe/windows-run.log) and [`wsl-run.log`](rtprobe/wsl-run.log).

## Validation result

The Platformer MonoVK run now passes with the workaround:

- Windows, AMD Radeon: 30 frames, 1280x720, chunk counter 49 to 56 to 63.
- WSL Debian, llvmpipe: 30 frames, 1280x720, chunk counter 49 to 56.

See [`REPORT.md`](REPORT.md), [`monovk`](monovk), and [`monovk-wsl`](monovk-wsl).

## Remaining limits

- The workaround covers `Renderer2D`, which the Platformer uses. Other Vulkan renderers were not validated.
- The upstream `MGG_GraphicsDevice_GetBackBufferData` defect remains.
- The workaround runs on Vulkan only when the agent or profiler is active. Direct calls to `MonoGameDiagnostics.captureScreenshot` keep using the old path.
