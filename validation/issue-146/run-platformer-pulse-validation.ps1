param(
  [string]$Exe = "",
  [string]$OutDir = "",
  [string]$Label = "raylib-pulse",
  [int]$Seconds = 30,
  [int]$PulseStart = 30,
  [int]$PulsePeriod = 70,
  [int]$PulseHold = 35,
  [int]$OffsetFrames = 0
)

$ErrorActionPreference = "Stop"

$repo = (Resolve-Path (Join-Path $PSScriptRoot "../..")).Path
if (-not $Exe) {
  $Exe = Join-Path $repo "Platformer/Raylib/bin/Debug/net11.0/Raylib.exe"
}
if (-not $OutDir) {
  $OutDir = Join-Path $PSScriptRoot $Label
}

New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$stdout = Join-Path $OutDir "process.stdout.log"
$stderr = Join-Path $OutDir "process.stderr.log"
$pidFile = Join-Path $OutDir "process.pid"
Remove-Item $stdout, $stderr, $pidFile -ErrorAction SilentlyContinue

$process = Start-Process `
  -FilePath $Exe `
  -ArgumentList "--agent", "--agent-paused", "--agent-port", "0" `
  -WorkingDirectory (Split-Path $Exe) `
  -PassThru `
  -RedirectStandardOutput $stdout `
  -RedirectStandardError $stderr

Set-Content -Path $pidFile -Value $process.Id

function Get-AgentInfo {
  for ($attempt = 0; $attempt -lt 80; $attempt++) {
    if (Test-Path $stdout) {
      $line = Select-String -Path $stdout -Pattern "\[Mibo\.Agent\] Listening" | Select-Object -Last 1
      if ($line -and $line.Line -match "http://127\.0\.0\.1:(\d+) token=([0-9A-Fa-f]+)") {
        return @{ Port = $Matches[1]; Token = $Matches[2] }
      }
    }
    if ($process.HasExited) {
      throw "Platformer exited before the agent bridge started. See $stderr"
    }
    Start-Sleep -Milliseconds 250
  }
  throw "Timed out waiting for the agent bridge startup line."
}

$info = Get-AgentInfo
$base = "http://127.0.0.1:$($info.Port)"
$headers = @{ Authorization = "Bearer $($info.Token)" }

function Post-Json([string]$Path, [string]$Json) {
  $response = Invoke-WebRequest -Uri "$base$Path" -Method Post -Headers $headers -ContentType "application/json" -Body $Json -SkipHttpErrorCheck
  if ($response.StatusCode -lt 200 -or $response.StatusCode -ge 300) {
    throw "POST $Path returned $($response.StatusCode): $($response.Content)"
  }
  $text = if ($response.Content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($response.Content) } else { [string]$response.Content }
  if ($text) { return $text | ConvertFrom-Json }
  return $null
}

function Step-Frames([int]$Count) {
  $response = Invoke-WebRequest -Uri "$base/step?frames=$Count&dt=0.0166666667" -Method Post -Headers $headers -SkipHttpErrorCheck
  if ($response.StatusCode -ne 200) {
    throw "POST /step returned $($response.StatusCode): $($response.Content)"
  }
  $text = if ($response.Content -is [byte[]]) { [Text.Encoding]::UTF8.GetString($response.Content) } else { [string]$response.Content }
  return $text | ConvertFrom-Json
}

function Get-Stats {
  $response = Invoke-WebRequest -Uri "$base/stats" -Headers $headers -SkipHttpErrorCheck
  if ($response.StatusCode -ne 200) {
    throw "GET /stats returned $($response.StatusCode)."
  }
  return [string]$response.Content | ConvertFrom-Json
}

$manifest = [System.Collections.Generic.List[object]]::new()
$totalFrames = $Seconds * 60
$endFrame = $OffsetFrames + $totalFrames
$pulseStart = $PulseStart
$pulsePeriod = $PulsePeriod
$pulseHold = $PulseHold

$events = [System.Collections.Generic.List[object]]::new()
for ($start = $pulseStart; $start -lt $endFrame; $start += $pulsePeriod) {
  if ($start -lt $endFrame) {
    $events.Add([pscustomobject]@{ Frame = $start; Down = $true })
  }
  $end = $start + $pulseHold
  if ($end -lt $endFrame) {
    $events.Add([pscustomobject]@{ Frame = $end; Down = $false })
  }
}

try {
  $llms = Invoke-WebRequest -Uri "$base/llms.txt" -Headers $headers -SkipHttpErrorCheck
  if ($llms.StatusCode -ne 200) {
    throw "GET /llms.txt returned $($llms.StatusCode)."
  }

  # Natural Platformer controls: run right, pulse Space for full jumps.
  [void](Post-Json "/input" '{"type":"key_down","key":"Right"}')

  $frame = 0
  $eventIndex = 0
  $spaceDown = $false

  if ($OffsetFrames -gt 0) {
    $target = $OffsetFrames

    while ($eventIndex -lt $events.Count -and $events[$eventIndex].Frame -lt $target) {
      $event = $events[$eventIndex]
      $delta = $event.Frame - $frame
      if ($delta -gt 0) {
        [void](Step-Frames $delta)
        $frame = $event.Frame
      }
      if ($event.Down -and -not $spaceDown) {
        [void](Post-Json "/input" '{"type":"key_down","key":"Space"}')
        $spaceDown = $true
      } elseif (-not $event.Down -and $spaceDown) {
        [void](Post-Json "/input" '{"type":"key_up","key":"Space"}')
        $spaceDown = $false
      }
      $eventIndex++
    }

    if ($target -gt $frame) {
      [void](Step-Frames ($target - $frame))
      $frame = $target
    }
  }

  for ($second = 1; $second -le $Seconds; $second++) {
    $target = $OffsetFrames + $second * 60

    while ($eventIndex -lt $events.Count -and $events[$eventIndex].Frame -lt $target) {
      $event = $events[$eventIndex]
      $delta = $event.Frame - $frame
      if ($delta -gt 0) {
        [void](Step-Frames $delta)
        $frame = $event.Frame
      }
      if ($event.Down -and -not $spaceDown) {
        [void](Post-Json "/input" '{"type":"key_down","key":"Space"}')
        $spaceDown = $true
      } elseif (-not $event.Down -and $spaceDown) {
        [void](Post-Json "/input" '{"type":"key_up","key":"Space"}')
        $spaceDown = $false
      }
      $eventIndex++
    }

    if ($target -gt $frame) {
      [void](Step-Frames ($target - $frame))
      $frame = $target
    }

    $shot = Invoke-WebRequest -Uri "$base/screenshot" -Headers $headers -SkipHttpErrorCheck
    if ($shot.StatusCode -ne 200) {
      throw "GET /screenshot returned $($shot.StatusCode) at second $second."
    }

    $file = "frame-{0:D2}.png" -f $second
    $path = Join-Path $OutDir $file
    [IO.File]::WriteAllBytes($path, $shot.Content)

    $stats = Get-Stats
    $manifest.Add([pscustomobject]@{
      second = $second
      file = $file
      frame = $frame
      totalTimeMs = $stats.totalTimeMs
      paused = $stats.paused
      width = $shot.Headers["X-Mibo-Width"] | Select-Object -First 1
      height = $shot.Headers["X-Mibo-Height"] | Select-Object -First 1
      bytes = $shot.RawContentLength
      sha256 = (Get-FileHash -Algorithm SHA256 -Path $path).Hash
      statsFrame = $stats.frame
      statsPaused = $stats.paused
    })
  }

  [void](Post-Json "/input" '{"type":"release_all"}')
  $quit = Invoke-WebRequest -Uri "$base/quit" -Method Post -Headers $headers -SkipHttpErrorCheck
  "quit=$($quit.StatusCode)"
}
finally {
  $manifest | ConvertTo-Json -Depth 5 | Set-Content -Path (Join-Path $OutDir "manifest.json") -Encoding utf8
  if (-not $process.HasExited) {
    try {
      Invoke-WebRequest -Uri "$base/quit" -Method Post -Headers $headers -SkipHttpErrorCheck -TimeoutSec 2 | Out-Null
    } catch {}
    if (-not $process.WaitForExit(5000)) {
      try { Stop-Process -Id $process.Id -Force } catch {}
    }
  }
}

$stats = Get-Content (Join-Path $OutDir "manifest.json") -Raw | ConvertFrom-Json
"Captured $($stats.Count) frames in $OutDir"
"Frame range: $($stats[0].frame)..$($stats[-1].frame); simulated time: $($stats[-1].totalTimeMs) ms"
