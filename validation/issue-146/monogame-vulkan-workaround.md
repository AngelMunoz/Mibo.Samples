# MonoGame Vulkan screenshot workaround

This is a short static check and a small probe. It is not an integrated fix.

## Static finding

`MGG_GraphicsDevice_GetBackBufferData` ends and submits the active frame command buffer. It waits on `frame.imageAcquiredSemaphore` and signals the swapchain `renderCompleteSemaphore`. It then re-begins the same frame command buffer.

`MGG_GraphicsDevice_Present` later submits that same command buffer again. It waits on the same acquire semaphore and signals the same completion semaphore. Only one acquire signal exists, so the second wait blocks.

Key points:

- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:4273-4389` is `MGG_GraphicsDevice_GetBackBufferData`.
- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:2610-2655` is `MGG_GraphicsDevice_Present`.
- `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:2259-2265` acquires an image only when `image_index == -1`.
- Mibo calls the readback inside `Draw`, before Present: `Mibo/src/Mibo.MonoGame.Mvu/Runtime.fs:365`.

The failure follows the first Vulkan screenshot request. It occurs with the AMD proprietary driver and with Mesa llvmpipe.

## Candidate workaround: RenderTarget2D.GetData

`RenderTarget2D.GetData` uses `MGG_Texture_GetData`, not `MGG_GraphicsDevice_GetBackBufferData`. The texture path calls `MGVK_FlushCommands`, which submits the active command buffer with a fence and no swapchain semaphores. It then restarts the command buffer. It does not consume the acquire semaphore again.

`MGG_Texture_GetData` is at `E:\MonoGame\native\monogame\vulkan\MGG_Vulkan.cpp:5538-5588`. `MGVK_FlushCommands` is at `MGG_Vulkan.cpp:1181-1207`.

## Probe result

The probe is in [`rtprobe`](rtprobe). It creates a 640x360 `RenderTarget2D`, clears it to Crimson, reads it with `GetData`, and repeats for five frames.

| Platform | Backend | GPU | Result |
| --- | --- | --- | --- |
| Windows | Vulkan | AMD Radeon(TM) Graphics | 5/5 readbacks OK, clean exit |
| WSL Debian 13 | Vulkan | llvmpipe (LLVM 19.1.7) | 5/5 readbacks OK, clean exit |

The pixel value is `{R:220 G:20 B:60 A:255}` on every frame. Logs: [`windows-run.log`](rtprobe/windows-run.log) and [`wsl-run.log`](rtprobe/wsl-run.log).

The probe proves that Vulkan render-target readback works on both drivers. It does not prove that a full Mibo screenshot integration works.

## Integration sketch

For Vulkan screenshots only:

1. Draw the scene into an offscreen `RenderTarget2D`.
2. Read the render target with `GetData`.
3. Encode the PNG.
4. Blit the render target to the backbuffer for the normal Present.

Keep the old `GetBackBufferData` path for DesktopGL and DX12. Gate the new path with `PlatformInfo.GraphicsBackend = GraphicsBackend.Vulkan`.

The integration needs one more check. `MGG_Texture_GetData` flushes the active command buffer. The real Platformer renderers and the backbuffer blit must remain correct after that flush. The probe used only `Clear`.

## Other options

- Patch `MGG_GraphicsDevice_GetBackBufferData` upstream and rebuild the native library. This is cleaner but needs a native MonoGame build.
- Use an OS-level window screenshot for validation only. This bypasses the bridge and does not test the in-game capture path.
