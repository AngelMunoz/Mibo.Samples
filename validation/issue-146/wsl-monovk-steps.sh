#!/usr/bin/env bash
set -u

cd "$HOME/repos/Mibo.Samples/Platformer/MonoVK/bin/Debug/net11.0"
rm -f /tmp/wsl-monovk-steps.out /tmp/wsl-monovk-steps.err
nohup ./MonoVK --agent --agent-paused --agent-port 0 > /tmp/wsl-monovk-steps.out 2> /tmp/wsl-monovk-steps.err &
pid=$!

for i in $(seq 1 80); do
  if grep -q "Mibo.Agent.*Listening" /tmp/wsl-monovk-steps.out 2>/dev/null; then
    break
  fi
  sleep .25
done

line=$(grep "Mibo.Agent.*Listening" /tmp/wsl-monovk-steps.out | tail -1)
echo "$line"
port=$(echo "$line" | sed -E 's/.*127\.0\.0\.1:([0-9]+).*/\1/')
token=$(echo "$line" | sed -E 's/.*token=([0-9A-Fa-f]+).*/\1/')
echo "port=$port token_len=${#token}"

curl -sS --max-time 5 -H "Authorization: Bearer $token" -H "Content-Type: application/json" -X POST "http://127.0.0.1:$port/input" -d '{"type":"key_down","key":"Right"}'
echo

for i in 1 2 3 4 5; do
  echo "--- step $i ---"
  curl -sS --max-time 20 -w '\nhttp=%{http_code}\n' -H "Authorization: Bearer $token" -X POST "http://127.0.0.1:$port/step?frames=60&dt=0.0166666667"
done

echo "--- quit ---"
curl -sS --max-time 5 -w '\nhttp=%{http_code}\n' -H "Authorization: Bearer $token" -X POST "http://127.0.0.1:$port/quit"

for i in $(seq 1 20); do
  if ! kill -0 "$pid" 2>/dev/null; then
    echo "alive=no after ${i}00ms"
    break
  fi
  sleep .1
done

if kill -0 "$pid" 2>/dev/null; then
  echo "alive=yes after 2s"
else
  echo "alive=no"
fi
