#!/usr/bin/env python3
"""Drive a Platformer MonoVK instance through the agent HTTP API in WSL."""

import argparse
import hashlib
import json
import re
import shutil
import signal
import subprocess
import sys
import time
import urllib.error
import urllib.request
from pathlib import Path


def post(base, token, path, body=None, timeout=120):
    data = None if body is None else json.dumps(body).encode("utf-8")
    headers = {"Authorization": f"Bearer {token}"}
    if data is not None:
        headers["Content-Type"] = "application/json"
    request = urllib.request.Request(base + path, data=data, headers=headers, method="POST")
    with urllib.request.urlopen(request, timeout=timeout) as response:
        payload = response.read()
        return response.status, payload


def get(base, token, path, timeout=120):
    headers = {"Authorization": f"Bearer {token}"}
    request = urllib.request.Request(base + path, headers=headers, method="GET")
    with urllib.request.urlopen(request, timeout=timeout) as response:
        return response.status, response.read(), response.headers


def wait_listening(log_path, timeout=30.0):
    deadline = time.time() + timeout
    pattern = re.compile(r"http://127\.0\.0\.1:(\d+) token=([0-9A-Fa-f]+)")
    while time.time() < deadline:
        if log_path.exists():
            match = pattern.search(log_path.read_text(encoding="utf-8", errors="replace"))
            if match:
                return int(match.group(1)), match.group(2)
        time.sleep(0.2)
    raise RuntimeError("The agent did not start listening.")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--exe", required=True)
    parser.add_argument("--out", required=True)
    parser.add_argument("--seconds", type=int, default=30)
    parser.add_argument("--pulse-start", type=int, default=30)
    parser.add_argument("--pulse-period", type=int, default=75)
    parser.add_argument("--pulse-hold", type=int, default=35)
    parser.add_argument("--offset", type=int, default=0)
    args = parser.parse_args()

    exe = Path(args.exe).resolve()
    out = Path(args.out).resolve()
    out.mkdir(parents=True, exist_ok=True)
    for old in out.glob("frame-*.png"):
        old.unlink()

    stdout_path = out / "process.stdout.log"
    stderr_path = out / "process.stderr.log"
    stdout_file = stdout_path.open("wb")
    stderr_file = stderr_path.open("wb")

    env = dict(__import__("os").environ)
    env.pop("SDL_VIDEODRIVER", None)

    proc = subprocess.Popen(
        [str(exe), "--agent", "--agent-paused", "--agent-port", "0"],
        cwd=str(exe.parent),
        stdout=stdout_file,
        stderr=stderr_file,
        env=env,
    )
    (out / "process.pid").write_text(str(proc.pid) + "\n", encoding="utf-8")

    try:
        port, token = wait_listening(stdout_path)
        base = f"http://127.0.0.1:{port}"
        print(f"pid={proc.pid} port={port}", flush=True)

        total_frames = args.seconds * 60
        end_frame = args.offset + total_frames
        events = []
        start = args.pulse_start
        while start < end_frame:
            events.append((start, True))
            events.append((min(start + args.pulse_hold, end_frame), False))
            start += args.pulse_period

        post(base, token, "/input", {"type": "key_down", "key": "Right"})
        frame = 0
        event_index = 0
        space_down = False

        def advance(target):
            nonlocal frame, event_index, space_down
            while event_index < len(events) and events[event_index][0] < target:
                event_frame, down = events[event_index]
                if event_frame > frame:
                    post(base, token, f"/step?frames={event_frame - frame}&dt=0.0166666667")
                    frame = event_frame
                if down and not space_down:
                    post(base, token, "/input", {"type": "key_down", "key": "Space"})
                    space_down = True
                elif not down and space_down:
                    post(base, token, "/input", {"type": "key_up", "key": "Space"})
                    space_down = False
                event_index += 1
            if target > frame:
                post(base, token, f"/step?frames={target - frame}&dt=0.0166666667")
                frame = target

        advance(args.offset)

        manifest = []
        for second in range(1, args.seconds + 1):
            target = args.offset + second * 60
            advance(target)
            status, png, headers = get(base, token, "/screenshot")
            if status != 200:
                raise RuntimeError(f"Screenshot failed with status {status}.")
            filename = f"frame-{second:02d}.png"
            (out / filename).write_bytes(png)
            _, stats_bytes, _ = get(base, token, "/stats")
            stats = json.loads(stats_bytes)
            manifest.append(
                {
                    "second": second,
                    "file": filename,
                    "frame": int(headers["X-Mibo-Frame"]),
                    "totalTimeMs": stats["totalTimeMs"],
                    "paused": stats["paused"],
                    "width": headers["X-Mibo-Width"],
                    "height": headers["X-Mibo-Height"],
                    "bytes": len(png),
                    "sha256": hashlib.sha256(png).hexdigest().upper(),
                    "statsFrame": stats["frame"],
                    "statsPaused": stats["paused"],
                }
            )
            print(f"second={second} frame={manifest[-1]['frame']} time={stats['totalTimeMs']}", flush=True)

        (out / "manifest.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
        post(base, token, "/input", {"type": "release_all"})
        try:
            status, payload = post(base, token, "/quit", timeout=10)
            print(f"quit={status}", flush=True)
        except (urllib.error.URLError, TimeoutError) as exc:
            print(f"quit error: {exc}", flush=True)

        try:
            proc.wait(timeout=10)
        except subprocess.TimeoutExpired:
            proc.kill()
            proc.wait(timeout=5)
    finally:
        if proc.poll() is None:
            proc.kill()
            proc.wait(timeout=5)
        stdout_file.close()
        stderr_file.close()

    print(f"Captured {len(manifest)} frames in {out}", flush=True)
    print(f"Frame range: {manifest[0]['frame']}..{manifest[-1]['frame']}", flush=True)
    print(f"Simulated time: {manifest[-1]['totalTimeMs']} ms", flush=True)


if __name__ == "__main__":
    sys.exit(main())
