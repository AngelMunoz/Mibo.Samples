#!/usr/bin/env bash
set -u

cd "$HOME/repos/Mibo.Samples/Platformer/MonoVK/bin/Debug/net11.0"
rm -f /tmp/wsl-monovk2.out /tmp/wsl-monovk2.err /tmp/wsl-frame0.png /tmp/wsl-frame0.headers
nohup ./MonoVK --agent --agent-paused --agent-port 0 > /tmp/wsl-monovk2.out 2> /tmp/wsl-monovk2.err &
pid=$!
echo "$pid" > /tmp/wsl-monovk2.pid

for i in $(seq 1 80); do
  if grep -q "Mibo.Agent.*Listening" /tmp/wsl-monovk2.out 2>/dev/null; then
    break
  fi
  sleep .25
done

line=$(grep "Mibo.Agent.*Listening" /tmp/wsl-monovk2.out | tail -1)
echo "$line"
port=$(echo "$line" | sed -E 's/.*127\.0\.0\.1:([0-9]+).*/\1/')
token=$(echo "$line" | sed -E 's/.*token=([0-9A-Fa-f]+).*/\1/')
echo "port=$port token_len=${#token}"

echo "--- screenshot at frame 0 ---"
curl -sS --max-time 20 -D /tmp/wsl-frame0.headers -H "Authorization: Bearer $token" "http://127.0.0.1:$port/screenshot" -o /tmp/wsl-frame0.png
echo "curl_exit=$? bytes=$(wc -c < /tmp/wsl-frame0.png)"
grep -iE 'HTTP/|X-Mibo|Content-Type' /tmp/wsl-frame0.headers | tr -d '\r'
echo

echo "--- step after frame-0 screenshot ---"
curl -sS --max-time 20 -w '\nhttp=%{http_code}\n' -H "Authorization: Bearer $token" -X POST "http://127.0.0.1:$port/step?frames=60&dt=0.0166666667"
echo

echo "--- stats ---"
curl -sS --max-time 5 -H "Authorization: Bearer $token" "http://127.0.0.1:$port/stats"
echo

if kill -0 "$pid" 2>/dev/null; then
  echo "alive=yes"
else
  echo "alive=no"
fi
