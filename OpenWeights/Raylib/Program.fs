module OpenWeights.RaylibHost.Program

open System
open System.IO
open Mibo.Adaptive
open Mibo.Elmish
open Mibo.Elmish.Graphics2D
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

    let program =
      Application.program
        ignore
        (fun () -> cell.Value)
        (Input.subscriptions cell)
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
