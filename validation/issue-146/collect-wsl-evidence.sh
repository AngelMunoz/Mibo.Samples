#!/usr/bin/env bash
set -e

d=/mnt/e/Mibo.Samples/validation/issue-146/monovk-wsl-blocked
mkdir -p "$d"

cp /tmp/wsl-monovk.out "$d/screenshot-run.stdout.log"
cp /tmp/wsl-monovk.err "$d/screenshot-run.stderr.log"
cp /tmp/wsl-shot1.png "$d/frame-01-wayland-lvp.png"
cp /tmp/wsl-shot1.headers "$d/frame-01-wayland-lvp.headers.txt"
cp /tmp/wsl-frame0.png "$d/frame-00-xlib.png"
cp /tmp/wsl-frame0.headers "$d/frame-00-xlib.headers.txt"
cp /tmp/wsl-monovk-steps.out "$d/step-only.stdout.log"
cp /tmp/wsl-monovk-steps.err "$d/step-only.stderr.log"

{
  . /etc/os-release
  echo "OS: $PRETTY_NAME"
  echo "Kernel: $(uname -a)"
  echo "SDK: $(/home/daniel/.local/share/dotnetup/dotnet/dotnet --version)"
  echo "Dotnet SDKs:"
  /home/daniel/.local/share/dotnetup/dotnet/dotnet --list-sdks
  echo "Displays: DISPLAY=${DISPLAY:-<unset>} WAYLAND_DISPLAY=${WAYLAND_DISPLAY:-<unset>} XDG_RUNTIME_DIR=${XDG_RUNTIME_DIR:-<unset>}"
  echo "GPU DRI:"
  ls -l /dev/dri
  echo "Vulkan ICDs:"
  ls -1 /usr/share/vulkan/icd.d
  echo "Vulkan loader:"
  ldconfig -p | grep libvulkan.so | head -3
} > "$d/environment.txt"

ls -l "$d"
