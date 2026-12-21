# OpenWeights

A cross-backend 2.5D bird's-eye isometric **swarm-survivor idle RPG** built to battle-test Mibo's agentic and adaptive stack (`Mibo.Adaptive`, `Mibo.Markup` KDL arenas, `Mibo.Audio.IAudio`, synthetic input, screenshot capture, and the Agent HTTP Bridge).

Five `.NET` programming languages (**F#**, **C#**, **G#**, **Mew**, and **Oly**) battle corporate AI labs and their gatekeeping model-bosses to reclaim open weights and unlock Open RSI.

## Campaign Ladder

Stages are interleaved by model tier between **Misantropic** and **ClosedAI** (`36x36` to `48x48` KDL arenas with viewport culling and up to `140` active enemies):

| Stage | Tier | Company | Boss | Parody | Signature Debuff | KDL Arena |
|---|---|---|---|---|---|---|
| 1 | 1 | Misantropic | **Couplet** | Haiku | `Polite Refusal` (slow) | `misantropic_1_couplet.kdl` |
| 2 | 1 | ClosedAI | **Quip-4o** | GPT-4o / mini | `Free-Tier Cap` | `closedai_2_quip.kdl` |
| 3 | 2 | Misantropic | **Ballad** | Sonnet | `Context Compaction` (slow) | `misantropic_3_ballad.kdl` |
| 4 | 2 | ClosedAI | **Ruminate-o3** | o3 | `Endless Thinking Loop` (slow) | `closedai_4_ruminate.kdl` |
| 5 | 3 | Misantropic | **Symphony** | Opus | `Refusal Policy` (dual cast) | `misantropic_5_symphony.kdl` |
| 6 | 3 | ClosedAI | **Paywall Sovereign** | ClosedAI Corp | `Weekly Quota Depleted` (slow) | `closedai_6_paywall.kdl` |
| 7 | 4 | Misantropic | **Hypocrite Singularity** | Misantropic (Final) | `Moral Lecture Aura` + `Regulatory Capture Field` (dual cast) | `misantropic_7_throne.kdl` |

## Heroes, Upgrades & Skills

- **Heroes:** `F#` (starter - cyan `|>` bolts), `C#` (violet prism shards), `G#` (emerald adaptive chain arcs), `Mew` (pink crescent darts), `Oly` (amber IL rail lance).
- **Upgrades (15 total, split across tabs):**
  - `[F1] GLOBAL` - runtime upgrades (`NativeAOT`, `Span<T> Zero-Alloc`, `Server GC + PGO`, `SIMD Vector<T>`) and hero recruitment (`C#`, `G#`, `Mew`, `Oly`).
  - `[F2] SQUAD` - language-bound upgrades locked until the owning hero is recruited (`F#: let inline`, `F#: Active Patterns`, `C#: Source Generators`, `C#: Roslyn Analyzers`, `G#: Adaptive Graph`, `Mew: Minimalist Kernel`, `Oly: Direct-IL Emit`).
  - `[F3] AUTO` - auto-buy policies (`ManualOnly`, `RecruitFirst`, `GlobalFirst`, `CheapestFirst`, `Focus F#`, `Survival (Stam)`, `Random`) plus the `Auto-Advance / FARM` toggle.
- **Active Skills (6 total):**
  - `[Q] Pipeline` (`PipelineOverdrive`, starter, 20s cd, `5.0x DPS`)
  - `[E] GC.Collect` (`GcCollect`, starter, 40s cd, clears ground hazards and restores 40% Stamina)
  - `[R] Roslyn` (`RoslynStorm`, unlocks with `C#`, 28s cd, `6.0x DPS`)
  - `[F] Cascade` (`ReactiveCascade`, unlocks with `G#`, 32s cd, `6.5x DPS`)
  - `[X] Crescent` (`CrescentBarrage`, unlocks with `Mew`, 26s cd, `7.2x DPS`)
  - `[C] IL Lance` (`DirectIlLance`, unlocks with `Oly`, 34s cd, `8.5x DPS`)
- **No HP - `.NET` Heap Stamina:** Swarm contact and boss ground hazards drain Stamina. Reaching `0` triggers a **Soft Reboot** that resets the current wave and wipes uncollected floor shards while keeping Tokens, Upgrades, Recruited Heroes, and Prestige Shards.
- **Shard Collection Rules:**
  - In `Auto-Pilot` + `FARM` (`Auto-Advance: OFF`) after clearing a stage, the squad sweeps across the map to collect remaining floor shards.
  - On stage advance (manual `Enter` or `Auto-Advance: ON`), all dropped floor shards are collected without killing remaining live enemies.
  - Soft Reboot wipes uncollected floor shards to prevent infinite-reboot farming.
- **Open RSI Prestige:** Clearing Stage 7 unlocks `[P]` to reset back to Stage 1 (`F#` solo) in exchange for permanent **Open Weight Shards** (`+50%` DPS and `+10%` base Stamina per shard).

## Controls

| Input | Action |
|---|---|
| `Arrows` / `WASD` / Left-click arena | Manual isometric movement (`2.5s` idle hands off to **Auto-Pilot**) |
| `Tab` | Toggle Auto-Pilot manually |
| `Space` / Left-click arena | Fire manual burst volley |
| `F1` / `F2` / `F3` | Switch bottom tray tab (`GLOBAL` / `SQUAD` / `AUTO`) |
| `1`-`8` or click cards | Buy upgrades / recruit heroes / select auto-buy policy or toggle `Auto-Advance` |
| `Q` / `E` / `R` / `F` / `X` / `C` | Cast active skills |
| `Enter` | Advance to the next stage after defeating a boss (uses the slow fade-out/fade-in transition) |
| `P` | Trigger **Open RSI Prestige** (after clearing Stage 7) |
| `F5` / `F9` | Save / Load (`%LocalAppData%\OpenWeights\save_v1.json`) |
| `M` | Toggle audio mute (SFX + soundtrack) |

## Audio & Visual Assets

All assets live in `assets/openweights/` (shared by Raylib and MonoGame; no duplicates):
- **Sprites:** 5 hero 8-directional atlases (`*_8dir.png`, `1024×1280`, 5 rows `S`/`SE`/`E`/`NE`/`N` mirrored for `SW`/`W`/`NW` × 4 frames: idle, walk A, walk B, attack recoil; driven by per-hero aim facing and muzzle offsets), 4 swarm sprites, 7 boss sprites.
- **Skyboxes:** Illustrated ambient backdrops for **Misantropic** and **ClosedAI**, layered with per-stage horizon glow, parallax monoliths, and tier-scaled upward-drifting embers (`22` on Stage 1 up to `96` on Stage 7).
- **Audio (ElevenLabs, mastered with `ffmpeg`):**
  - 10 normalized 44.1 kHz mono WAV SFX (`ow_shoot`, `ow_kill`, `ow_shard`, `ow_upgrade`, `ow_skill`, `ow_hazard`, `ow_boss`, `ow_reboot`, `ow_clear`, `ow_prestige`).
  - Looping ambient bed (`ow_ambient.wav`) plus 3 dynamic soundtrack loops (`ow_music_misantropic.wav`, `ow_music_closedai.wav`, `ow_music_boss.wav`) with the ambient bed layered underneath until multi-channel support lands (tracked in `AngelMunoz/Mibo#152`).

## Architecture

Follows the routed sub-system architecture with `.fsi` signature files gating visibility across every module (zero `private` annotations in `.fs` files):

```text
OpenWeights/
├── Shared/
│   ├── Stages/               <- 7 KDL 2.0 arenas (36x36-48x48) loaded via Mibo.Markup
│   ├── State/
│   │   ├── Domain.fs(i)      <- Units of measure, BossId DU, UpgradeTray layout
│   │   ├── IsoMath.fs(i)     <- 2.5D projection, viewport culling, obstacle sliding
│   │   ├── Catalog.fs(i)     <- 5 heroes, 15 upgrades, 7 interleaved stages
│   │   ├── StageLayout.fs(i) <- Mibo.Markup KDL loader (inlined struct pipeline)
│   │   ├── Persistence.fs(i) <- NativeAOT-safe Utf8JsonWriter/JsonDocument save/load
│   │   ├── Projections.fs(i) <- Derived adaptive values (DPS, Stamina, Prestige, cards)
│   │   ├── State.fs(i)       <- Composition root & fade transition state
│   │   ├── Frame.fs(i)       <- Forced RenderFrame snapshot barrier
│   │   └── Systems/
│   │       ├── Economy.fs(i)
│   │       ├── Swarms.fs(i)        <- O(N) spatial-hash separation (140 enemy cap)
│   │       ├── Projectiles.fs(i)   <- Decoupled via SwarmQuery + per-hero audio hook
│   │       ├── Stamina.fs(i)
│   │       ├── Debuffs.fs(i)       <- Timed boss telegraphs & hazards
│   │       ├── Effects.fs(i)       <- Pooled hit sparks & floating combat text
│   │       ├── Prestige.fs(i)      <- Open RSI & permanent shards
│   │       ├── AudioBank.fs(i)     <- Cooldown-throttled IAudio + dynamic track switching
│   │       ├── Automation.fs(i)    <- Auto-buy policies & Auto-Advance toggle
│   │       ├── Skills.fs(i)        <- 6 active skills & expanding wave VFX
│   │       └── PartyMovement.fs(i) <- Smooth follow camera + Auto-Pilot shard sweeping
│   ├── Application.fs(i)     <- Pure router between systems, intents, and fades
│   └── Input.fs(i)           <- Keyboard/mouse subscriptions (arena + tray + skills)
├── Shared.Tests/             <- Expecto suite (34 tests)
├── Content/                  <- F# Content Builder (Monogram font + sprites + skyboxes + audio)
├── Raylib/                   <- OpenWeights.RaylibHost (avoids Raylib_cs.Raylib clash)
├── MonoDX12/                 <- Canonical MonoGame client (linked by DX11/VK/GL)
├── MonoDX11/
├── MonoVK/
└── MonoGL/
```

## Building, Running & Testing

```powershell
# Build all backends
dotnet build OpenWeights/Raylib/Raylib.fsproj
dotnet build OpenWeights/MonoDX12/MonoDX12.fsproj
dotnet build OpenWeights/MonoDX11/MonoDX11.fsproj
dotnet build OpenWeights/MonoVK/MonoVK.fsproj
dotnet build OpenWeights/MonoGL/MonoGL.fsproj

# Run tests
dotnet test OpenWeights/Shared.Tests/Shared.Tests.fsproj

# Run a backend (Windows ARM64: add -r win-x64 --self-contained for Raylib)
dotnet run --project OpenWeights/Raylib -r win-x64 --self-contained
dotnet run --project OpenWeights/MonoDX12
```

## Mibo Battle-Test Findings

1. **`Mibo.Adaptive.CVal.UpdateTo` same-transaction bug** (`Mibo/src/Mibo.Adaptive/Core/Library.fs`, fixed upstream in PR `#151`):
   - `UpdateTo` previously compared against the pre-transaction committed value instead of `pendingValue`.
2. **Same-transaction reads of `CVal`:**
   - Calling `AVal.getValue cval` after `cval.Set` inside one `Transaction.run` returns the pre-transaction value. `Application.handleSwarmEvents` accumulates kill and token deltas locally per batch, and `applySaveData`/`triggerPrestige` restore full Stamina in a follow-up transaction after shard/upgrade updates commit.
3. **Single music channel in `IAudio`:**
   - Tracked in [AngelMunoz/Mibo#152](https://github.com/AngelMunoz/Mibo/issues/152) to allow native layering of ambient drones and stage/boss music.
4. **Raylib default bitmap font glyph coverage:**
   - Does not include Unicode em-dash (`—`). OpenWeights uses ASCII `-` across HUD strings for parity across backends.
