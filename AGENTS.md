# Mibo.Samples

Sample games that validate the Mibo framework through real usage and test API consistency, usefulness, and ergonomics. The `Mibo/` directory is a [git submodule](https://github.com/AngelMunoz/Mibo) containing the framework source.

## Purpose

This repo exists for two reasons:

1. **Validate framework changes.** When working on a feature/fix branch in the Mibo submodule, build and run the samples against it. If samples break, the branch is not ready for a PR — full stop.
2. **Test API ergonomics.** Build or extend a sample against the latest `main` to evaluate how the framework's API reads and feels in practice. Inconsistencies or friction found here feed back into framework design.

## Imperatives

1. **NEVER PUSH WITHOUT PERMISSION.** Always ask before pushing to the remote.
2. **NEVER FORCE PUSH.** Tell the user they have to force push instead of you.
3. **Always run `dotnet fantomas .` before committing code.** Format all F# files before staging.
4. **Never use `Option.get` or `ValueOption.get`.** Always pattern match (`match`, `function`, `if ... then`) or use safe alternatives (`Option.defaultValue`, `Option.map`, `Array.choose`, etc.) to handle option values. Unchecked `.get` calls crash at runtime on `None`.
5. Pull requests made with the `gh` command should use a markdown file as the PR body, not inline escaped markdown strings.

## Repository Layout

```
Mibo.Samples/
├── Mibo/                    ← git submodule — framework source (Mibo.Core, Mibo.Raylib, Mibo.MonoGame)
├── assets/                  ← single shared asset dir — every sample references it, never duplicates
├── Platformer/              ← 2D platformer (procedural world, sprite animation, lighting; raylib + MonoDX12/MonoVK)
├── Platformer3D/            ← 3D platformer (voxel terrain, PBR, skeletal animation, shadow atlas; raylib + MonoDX12/MonoDX11/MonoVK/MonoGL)
├── PlatformerGs/            ← the Platformer sample ported to G# (adaptive architecture; raylib only — .gs sources, skipped by dotnet fantomas)
├── ModelProbe/              ← Minimal 3D rendering probe (PBR forward + shadow atlas, instanced vs non-instanced; MonoDX12 + MonoVK)
├── Defli/                   ← Adaptive tower defense (Mibo.Adaptive roots/projections, forced RenderFrame; raylib + MonoDX12/MonoDX11/MonoVK/MonoGL)
│   ├── Shared/              ← Adaptive sim (State composition root, Application update, Input subscriptions, Frame, 9 systems)
│   ├── Shared.Tests/        ← Expecto test suite
│   ├── Raylib/              ← raylib backend
│   ├── MonoDX12/            ← MonoGame WindowsDX12 client (canonical — other MonoGame clients link its sources)
│   ├── MonoVK/              ← MonoGame Vulkan thin client (linked)
│   ├── MonoGL/              ← MonoGame DesktopGL thin client (linked)
│   └── MonoDX11/            ← MonoGame WindowsDX11 thin client (linked)
├── Defli3D/                 ← 3D port of Defli (adaptive tower defense; kenney_tower_defense_kit GLB models; raylib + MonoDX12/MonoDX11/MonoVK/MonoGL)
├── SpaceBattle/             ← Turn-based hex strategy (fog of war, AI, phased turns)
├── FPSSample/               ← Cross-backend FPS (shared core, raylib + MonoGame thin clients)
│   ├── Shared/              ← Backend-agnostic game logic, systems, physics, AI
│   ├── Raylib/              ← raylib backend
│   ├── MonoShared/          ← MonoGame shared backend (composition root, View, AudioService)
│   ├── MonoGL/              ← MonoGame DesktopGL (OpenGL) thin client
│   ├── MonoDX11/            ← MonoGame WindowsDX (DirectX 11) thin client
│   ├── MonoDX12/            ← MonoGame DX12 thin client
│   └── MonoVK/              ← MonoGame Vulkan thin client
├── PingPong/                ← Networked multiplayer (client/server, WebSockets; Raylib + MonoGL clients)
├── LiveMap/                 ← live map editor (KDL/XML documents rebuilt on save; flat sprite + block map; raylib)
├── BoneProbe/               ← CLI diagnostic tool (raw Assimp dump + bind-pose invariant check)
├── AnimatedInstancing/      ← Skinned+instanced perf probe (crowd tiers 500–10k, animatedModelInstanced; raylib + MonoDX12/MonoGL)
├── PrimitiveGallery/        ← visual regression gallery of 2D/3D render primitives (adaptive shell; raylib + MonoDX12/MonoDX11/MonoVK/MonoGL)
├── tools/                   ← ad-hoc F# analysis scripts (.fsx) + gcprobe (GC nettrace diagnostic CLI)
├── Mibo.Samples.slnx        ← solution file
└── README.md
```

**Backend matrix:** raylib-cs and MonoGame thin clients — `Raylib`, `MonoGL` (DesktopGL/OpenGL), `MonoVK` (Vulkan), `MonoDX12` (WindowsDX12), `MonoDX11` (WindowsDX/DX11). Cross-backend samples isolate backend-specific code in thin client projects while sharing all game logic.

## Sample Architecture (Enforced)

Every game sample MUST follow the **routed sub-system** architecture. Implementation-level choices (mutable vs immutable models, struct records, `System` pipelines, snapshot barriers) are covered in [scaling.md](Mibo/docs/scaling.md) — pick the rung that fits your game. The rules below are mandatory regardless.

### The root `update` is a router, not game logic

`Program.fs` (or a dedicated `Systems.fs`) routes messages to sub-systems and translates cross-system events into new `Cmd<Msg>`. It contains **no game logic** — only dispatch and translation.

```
  Msg ──┬──▶ Input.update      ──▶ model.Input
        ├──▶ Physics.update    ──▶ model.Player
        ├──▶ EnemyAi.update    ──▶ model.Enemy + EnemyEvent
        └──▶ Pickup.update      ──▶ model.Pickup + PickupEvent

  EnemyEvent ──▶ router ──▶ Cmd<AudioMsg> + Cmd<PlayerMsg>
```

### Each sub-system owns its slice

A sub-system owns its **model**, **message type**, and **update function**. It mutates/returns **only** its own state. It never imports or calls another sub-system's update function or reaches into another sub-system's model.

### Cross-system communication is declarative

Sub-systems never call each other directly. They return **declarative values** (Intents, Events) — pure data describing "what happened" or "what should happen". The router translates each into `Cmd<Msg>` for the relevant systems. The emitting system does not know (or import) its consumers.

```
Phase.Intent.PerformMove   ──▶  router  ──▶  AnimationMsg + UnitsMsg + InputMsg
WeaponEvent.EnemyKilled    ──▶  router  ──▶  AudioMsg + PlayerMsg
```

### Read access goes through query objects

When a sub-system needs to **read** another's state, the router builds a read-only query record (closures over the model) and passes it in — never a direct reference to another sub-system's model.

### `Cmd.map` lifts sub-commands into the root `Msg`

Sub-system commands are lifted via `Cmd.map` (e.g. `Cmd.map PhaseMsg`, `Cmd.map EnemyMsg`).

**Reference implementations:** [SpaceBattle/README.md](SpaceBattle/README.md) (Intent/Event, turn-based) and [FPSSample/Shared/README.md](FPSSample/Shared/README.md) (Event + `System` pipeline + snapshot, 60fps action). Both follow these rules.

## Working with the Mibo Submodule

`Mibo/` is a git submodule pinned to tag `v8.0.0` on `AngelMunoz/Mibo`. To validate a framework feature/fix branch:

```bash
cd Mibo
git checkout <feature-branch>
cd ..
dotnet build
```

To update the committed submodule ref after validation:

```bash
cd Mibo && git checkout main && git pull && cd ..
git add Mibo
git commit -m "chore: update Mibo submodule ref"
```

A sample fix often requires a concurrent framework change. Work in both repos, validate together, then open the framework PR first — the samples PR can only merge once the framework PR lands.

## Building, Running & Testing

All sample projects target `net11.0` or `net11.0-windows`. The repository requires the .NET 11 SDK; `global.json` sets `11.0.101` as the minimum and rolls forward within .NET 11.

Repository projects use Central Package Management. Put package versions in `Directory.Packages.props`, not on `PackageReference` items. Do not pin `FSharp.Core` in samples; root `Directory.Build.targets` restores the F# SDK default reference under CPM.

Samples share the root `dotnet-tools.json`; do not add project-level `.config/dotnet-tools.json` files.

```bash
dotnet build                          # build everything
dotnet run --project Platformer/Raylib  # run a sample
dotnet test FPSSample/Shared.Tests    # run the FPS test suite
dotnet fantomas .                     # format all F# files (required before commit)
```

**Windows ARM64:** run with x64 compatibility mode by passing `-r win-x64 --self-contained`:

```bash
dotnet run --project Platformer/MonoDX12 -r win-x64 --self-contained
```

Use `-r win-x64 --self-contained` for `dotnet run` on Windows ARM64. `-r x64` is not a valid RID, and `-r win-x64` alone fails when no x64 .NET runtime is installed.

MonoGame samples build their content with per-sample F# Content Builder projects (`<Sample>/Content/<Sample>.Content.fsproj`). Every client imports `Content/BuildContent.targets`; the builder writes to the client's own `bin`/`obj`, so parallel client builds are safe. There are no `.mgcb` files or mgcb tools — edit `Content/Builder/Builder.fs` to add or change content.

## Performance Considerations

Samples are games — frame budgets matter. Keep the hot path (per-tick update/render) lean:

- Avoid heap allocations in update/render loops.
- Prefer arrays and spans over lists.
- Favor ArrayPool over allocating new arrays where possible.
- Functional patterns are fine, but use mutable state when profiling shows GC pressure.
- For the full scaling ladder (mutable models, struct messages, `System` pipelines), see [scaling.md](Mibo/docs/scaling.md).

## Conventions

- Prefer **interpolated strings** (`$"..."`) over formatted strings (`sprintf`/`printfn` with `%s`, `%d`, etc.).
- Pattern match on option types — never use `.Value` or `Option.get`/`ValueOption.get`.
- For raw raylib-cs FFI and matrix quirks (void* bug, GLSL conventions), see [Mibo/AGENTS.md](Mibo/AGENTS.md).
