module OpenWeights.RaylibHost.Program

open System
open System.IO
open Mibo
open Mibo.Adaptive
open Mibo.Elmish
open Mibo.Elmish.Graphics2D
open Raylib_cs
open OpenWeights
open OpenWeights.State

[<EntryPoint>]
let main _ =
  match State.init WorldConfig.defaults with
  | Error err ->
    eprintfn $"Failed to initialize OpenWeights stage: %A{err}"
    1
  | Ok initialState ->
    let cell = StateCell initialState

    let config =
      GameConfig.defaultConfig
      |> GameConfig.withWidth 1280
      |> GameConfig.withHeight 800
      |> GameConfig.withTitle "OpenWeights (Raylib)"
      |> GameConfig.withTargetFPS 60

    let assetsBasePath = Path.Combine(AppContext.BaseDirectory, "assets")

    let boot(ctx: AdaptiveFrameContext) =
      let assets = ctx.Context |> GameContext.getService<IAssets>

      let paths = [|
        "openweights/characters/fsharp.png"
        "openweights/characters/csharp.png"
        "openweights/characters/gsharp.png"
        "openweights/characters/mew.png"
        "openweights/characters/oly.png"
        "openweights/enemies/closedai_chaser.png"
        "openweights/enemies/closedai_shield.png"
        "openweights/enemies/boss_quip.png"
        "openweights/enemies/boss_ruminate.png"
        "openweights/enemies/boss_closedai.png"
        "openweights/enemies/misantropic_chaser.png"
        "openweights/enemies/misantropic_shield.png"
        "openweights/enemies/boss_couplet.png"
        "openweights/enemies/boss_ballad.png"
        "openweights/enemies/boss_symphony.png"
        "openweights/enemies/boss_misantropic.png"
      |]

      for p in paths do
        assets.Texture p |> Texture.filter TextureFilter.Bilinear |> ignore

    let program =
      Application.program boot (fun () -> cell.Value) (Input.subscriptions cell)
      |> AdaptiveProgram.withConfig(fun _ -> config)
      |> AdaptiveProgram.withAssetsBasePath assetsBasePath
      |> AdaptiveProgram.withInput
      |> AdaptiveProgram.withRenderer(fun () ->
        Renderer2D.create ArenaView.view)
#if DEBUG
      |> AdaptiveProgram.withAgent
#endif

    let game = new AdaptiveRaylibGame<Frame.RenderFrame>(program)
    game.Run()
    0
