# OpenWeights

A cross-backend 2.5D bird's-eye isometric **swarm-survivor idle RPG** built to battle-test Mibo's agentic and adaptive stack (`Mibo.Adaptive`, `Mibo.Markup` KDL arenas, `Mibo.Audio.IAudio`, synthetic input, screenshot capture, and the Agent HTTP Bridge).

Five `.NET` programming languages (**F#**, **C#**, **G#**, **Mew**, and **Oly**) battle corporate AI labs and their gatekeeping model-bosses to reclaim open weights and unlock Open RSI.

## Campaign Ladder

| Stage | World | Boss | Parody | Signature Debuff | KDL Arena |
|---|---|---|---|---|---|
| 1 | ClosedAI | **Quip-4o** | GPT-4o / mini | `Free-Tier Cap` | `closedai_1_quip.kdl` |
| 2 | ClosedAI | **Ruminate-o3** | o3 | `Endless Thinking Loop` (slow) | `closedai_2_ruminate.kdl` |
| 3 | ClosedAI | **Paywall Sovereign** | ClosedAI Corp | `Weekly Quota Depleted` (slow) | `closedai_3_paywall.kdl` |
| 4 | Misantropic | **Couplet** | Haiku | `Polite Refusal Zone` (slow) | `misantropic_4_couplet.kdl` |
| 5 | Misantropic | **Ballad** | Sonnet | `Context Compaction` (slow) | `misantropic_5_ballad.kdl` |
| 6 | Misantropic | **Symphony** | Opus | `Max Effort Overclock` (dual cast) | `misantropic_6_symphony.kdl` |
| 7 | Misantropic | **Hypocrite Singularity** | Misantropic (Final) | `Moral Lecture Aura` + `Regulatory Capture Field` (dual cast) | `misantropic_7_throne.kdl` |

## Heroes & Upgrades

- **Heroes:** `F#` (starter — cyan `|>` bolts), `C#` (violet prism shards), `G#` (emerald adaptive chain arcs), `Mew` (pink crescent darts), `Oly` (amber IL rail lance).
- **Upgrades:** `let inline` (+click damage), `Source Generators` (+flat DPS), `NativeAOT` (×1.35 DPS multiplier + slight drain reduction), `Span<T> Zero-Alloc` (+15 max Heap Stamina, −15% drain), and hero recruitment cards.
- **No HP — `.NET` Heap Stamina:** Swarm contact and boss ground hazards drain Stamina. Reaching `0` triggers a **Soft Reboot** that resets the current wave while preserving all Tokens, Upgrades, Recruited Languages, and Prestige Shards.
- **Open RSI Prestige:** Clearing Stage 7 unlocks `[P]` to reset the run back to Stage 1 (`F#` solo) in exchange for permanent **Open Weight Shards** (`+50%` DPS and `+10%` base Stamina per shard).

## Controls

| Input | Action |
|---|---|
| `Arrows` / `WASD` / Left-click arena | Manual isometric movement (`2.5s` idle hands off to **Auto-Pilot**) |
| `Tab` | Toggle Auto-Pilot manually |
| `Space` / Left-click arena | Fire manual burst volley |
| `1`–`8` or click upgrade cards | Buy upgrades / recruit heroes |
| `Enter` | Advance to the next stage after defeating a boss |
| `P` | Trigger **Open RSI Prestige** (after clearing Stage 7) |
| `F5` / `F9` | Save / Load (`%LocalAppData%\OpenWeights\save_v1.json`) |
| `M` | Toggle audio mute (`Mibo.Audio.IAudio`) |

## Architecture

Follows the routed sub-system architecture with `.fsi` signature files gating visibility across every module (zero `private` annotations in `.fs` files):

```text
OpenWeights/
├── Shared/
│   ├── Stages/              ← 7 distinct KDL 2.0 arenas loaded via Mibo.Markup
│   ├── State/
│   │   ├── Domain.fs(i)     ← Units of measure, errors, UpgradeTray shared layout
│   │   ├── IsoMath.fs(i)    ← 2.5D isometric projection & arena clamping
│   │   ├── Catalog.fs(i)    ← 5 heroes, 8 upgrades, 7 campaign stages
│   │   ├── StageLayout.fs(i)← Mibo.Markup KDL loader
│   │   ├── Persistence.fs(i)← NativeAOT-safe Utf8JsonWriter/JsonDocument save/load
│   │   ├── Projections.fs(i)← Derived adaptive values (DPS, Stamina, Prestige, cards)
│   │   ├── State.fs(i)      ← Composition root
│   │   ├── Frame.fs(i)      ← Forced RenderFrame snapshot barrier
│   │   └── Systems/
│   │       ├── Economy.fs(i)
│   │       ├── Swarms.fs(i)
│   │       ├── Projectiles.fs(i)
│   │       ├── Stamina.fs(i)
│   │       ├── Debuffs.fs(i)     ← Timed boss telegraphs & stamina/slow hazards
│   │       ├── Effects.fs(i)     ← Pooled hit sparks & floating combat text
│   │       ├── Prestige.fs(i)    ← Open RSI & permanent shards
│   │       ├── AudioBank.fs(i)   ← Cooldown-throttled Mibo.Audio.IAudio wrapper
│   │       └── PartyMovement.fs(i)← Hybrid manual + hazard-dodging Auto-Pilot
│   ├── Application.fs(i)    ← Pure router between systems and events
│   └── Input.fs(i)          ← Keyboard/mouse subscriptions (arena + upgrade tray)
├── Shared.Tests/            ← Expecto suite (21 tests)
├── Content/                 ← F# Content Builder (Monogram font + 16 sprites = 17 XNBs)
├── Raylib/                  ← OpenWeights.RaylibHost (avoids Raylib_cs.Raylib clash)
├── MonoDX12/                ← Canonical MonoGame client (linked by DX11/VK/GL)
├── MonoDX11/
├── MonoVK/
└── MonoGL/
```

Assets live in `assets/openweights/` (5 hero sprites, 4 swarm sprites, 7 boss sprites).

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
dotnet run --project OpenWeights/Raylib
dotnet run --project OpenWeights/MonoVK
```

## Mibo Battle-Test Findings

During development and live Agent Bridge testing, we identified three concrete upstream framework findings worth following up on in `Mibo/`:

1. **`Mibo.Adaptive.CVal.UpdateTo` same-transaction bug** (`Mibo/src/Mibo.Adaptive/Core/Library.fs`, lines 813–818):
   - `UpdateTo` compares `newValue` against the *pre-transaction committed* `value` rather than `pendingValue`. Writing `100 -> 0 -> 100` inside one `Transaction.run` treats the second write as a no-op and commits `0`.
   - *Sample workaround:* `Stamina.softReboot` uses `.Set` directly.
2. **Same-transaction reads of `CVal`:**
   - Calling `AVal.getValue cval` after `cval.Set` within the same transaction returns the pre-transaction value. `Stamina.softReboot` returns the computed reboot count directly instead of re-reading.
3. **Raylib default bitmap font glyph coverage:**
   - Does not include Unicode em-dash (`—`), which renders as `?`. OpenWeights uses ASCII `-` across HUD strings for parity across backends.
