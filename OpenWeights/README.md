# OpenWeights

2D cross-backend idle RPG built on **Mibo.Adaptive** and **Mibo.Markup** (KDL stages). Lead **F#** and recruit **C#**, **G#**, **Mew**, and **Oly** to break through corporate AI gatekeepers (**ClosedAI**, **Misantropic**, **DeepVault**, **MetaGate**) using iconic .NET powers (`let inline`, Source Generators, `Span<T>`, NativeAOT) and liberate open AGI research.

## Projects

- `Shared/` — Adaptive sim (`Economy`, `Combat`, incremental `Projections`, `Mibo.Markup` KDL stages, `Application`, `Input`)
- `Shared.Tests/` — Expecto test suite running headless via `AdaptiveHeadless`
- `Content/` — MonoGame F# Content Builder project (`OpenWeights.Content`)
- `Raylib/` — raylib-cs host (`OpenWeights.RaylibHost`, avoiding any `Raylib` namespace clash)
- `MonoDX12/` — canonical MonoGame WindowsDX12 host (`OpenWeights.MonoGameHost`)
- `MonoDX11/`, `MonoVK/`, `MonoGL/` — linked MonoGame thin clients

## Running

```bash
dotnet test OpenWeights/Shared.Tests
dotnet run --project OpenWeights/Raylib
dotnet run --project OpenWeights/MonoGL
dotnet run --project OpenWeights/MonoVK
dotnet run --project OpenWeights/MonoDX12
dotnet run --project OpenWeights/MonoDX11
```

On Windows ARM64, append `-r win-x64 --self-contained`.
