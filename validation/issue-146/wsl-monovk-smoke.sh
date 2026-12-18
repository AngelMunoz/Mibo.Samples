#!/usr/bin/env bash
set -u

cd "$HOME/repos/Mibo.Samples/Platformer/MonoVK/bin/Debug/net11.0"
rm -f /tmp/wsl-monovk.out /tmp/wsl-monovk.err /tmp/wsl-shot1.png /tmp/wsl-shot2.png
nohup ./MonoVK --agent --agent-paused --agent-port 0 > /tmp/wsl-monovk.out 2> /tmp/wsl-monovk.err &
echo $! > /tmp/wsl-monovk.pid

for i in $(seq 1 80); do
  if grep -q "Mibo.Agent.*Listening" /tmp/wsl-monovk.out 2>/dev/null; then
    break
  fi
  sleep .25
done

line=$(grep "Mibo.Agent.*Listening" /tmp/wsl-monovk.out | tail -1)
echo "$line"
port=$(echo "$line" | sed -E 's/.*127\.0\.0\.1:([0-9]+).*/\1/')
token=$(echo "$line" | sed -E 's/.*token=([0-9A-Fa-f]+).*/\1/')
echo "port=$port token_len=${#token}"

echo "--- step1 ---"
curl -sS --max-time 20 -H "Authorization: Bearer $token" -X POST "http://127.0.0.1:$port/step?frames=60&dt=0.0166666667"
echo

echo "--- screenshot ---"
curl -sS --max-time 20 -D /tmp/wsl-shot1.headers -H "Authorization: Bearer $token" "http://127.0.0.1:$port/screenshot" -o /tmp/wsl-shot1.png
echo "curl_exit=$? bytes=$(wc -c < /tmp/wsl-shot1.png)"
grep -iE 'HTTP/|X-Mibo|Content-Type' /tmp/wsl-shot1.headers | tr -d '\r'
echo

echo "--- step2 ---"
curl -sS --max-time 20 -w '\nhttp=%{http_code}\n' -H "Authorization: Bearer $token" -X POST "http://127.0.0.1:$port/step?frames=60&dt=0.0166666667"

if kill -0 "$(cat /tmp/wsl-monovk.pid)" 2>/dev/null; then
  echo "alive=yes"
else
  echo "alive=no"
fi

echo "--- out tail ---"
tail -20 /tmp/wsl-monovk.out
echo "--- err tail ---"
tail -20 /tmp/wsl-monovk.err
