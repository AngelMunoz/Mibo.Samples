module OpenWeights.MonoGameHost.Program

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
      |> GameConfig.withTitle "OpenWeights (MonoGame)"
      |> GameConfig.withTargetFPS 60

    let soundBank = [
      AdaptiveMonoGameProgram.Sound(
        "ow_shoot",
        Pipeline "openweights/audio/ow_shoot"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_kill",
        Pipeline "openweights/audio/ow_kill"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_shard",
        Pipeline "openweights/audio/ow_shard"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_upgrade",
        Pipeline "openweights/audio/ow_upgrade"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_skill",
        Pipeline "openweights/audio/ow_skill"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_hazard",
        Pipeline "openweights/audio/ow_hazard"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_boss",
        Pipeline "openweights/audio/ow_boss"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_reboot",
        Pipeline "openweights/audio/ow_reboot"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_clear",
        Pipeline "openweights/audio/ow_clear"
      )
      AdaptiveMonoGameProgram.Sound(
        "ow_prestige",
        Pipeline "openweights/audio/ow_prestige"
      )
      AdaptiveMonoGameProgram.Loop(
        "ow_ambient",
        Pipeline "openweights/audio/ow_ambient"
      )
      AdaptiveMonoGameProgram.Music(
        "ow_music_misantropic",
        Pipeline "openweights/audio/ow_music_misantropic"
      )
      AdaptiveMonoGameProgram.Music(
        "ow_music_closedai",
        Pipeline "openweights/audio/ow_music_closedai"
      )
      AdaptiveMonoGameProgram.Music(
        "ow_music_boss",
        Pipeline "openweights/audio/ow_music_boss"
      )
    ]

    let program =
      Application.program
        ignore
        (fun () -> cell.Value)
        (Input.subscriptions cell)
      |> AdaptiveProgram.withConfig(fun _ -> config)
      |> AdaptiveProgram.withInput
      |> AdaptiveProgram.withRenderer(fun () ->
        Renderer2D.create ArenaView.view)
#if DEBUG
      |> AdaptiveProgram.withAgent
      |> AdaptiveProgram.withAgentState(fun (frame: Frame.RenderFrame) ->
        let mode =
          match frame.ControlMode with
          | ControlMode.Manual -> "manual"
          | ControlMode.AutoPilot -> "autopilot"

        let tab =
          match frame.ActiveTab with
          | TrayTab.GlobalTab -> "global"
          | TrayTab.SquadTab -> "squad"
          | TrayTab.AutoTab -> "auto"

        let langName lang =
          match lang with
          | LanguageId.FSharp -> "fsharp"
          | LanguageId.CSharp -> "csharp"
          | LanguageId.GSharp -> "gsharp"
          | LanguageId.Mew -> "mew"
          | LanguageId.Oly -> "oly"

        let policy =
          match frame.AutoPolicy with
          | AutoBuyPolicy.ManualOnly -> "manual_only"
          | AutoBuyPolicy.RecruitFirst -> "recruit_first"
          | AutoBuyPolicy.GlobalFirst -> "global_first"
          | AutoBuyPolicy.CheapestFirst -> "cheapest_first"
          | AutoBuyPolicy.FocusLanguage lang -> $"focus_{langName lang}"
          | AutoBuyPolicy.SurvivalFirst -> "survival_first"
          | AutoBuyPolicy.RandomAffordable -> "random_affordable"

        $"{{\"stage\":{int frame.Stage.Index},\"title\":\"{frame.Stage.Title}\",\"tokens\":%.1f{float frame.Tokens},\"dps\":%.1f{float frame.TotalDps},\"stamina\":%.1f{float frame.Stamina},\"kills\":{frame.KillsInStage},\"totalKills\":{frame.TotalKills},\"enemies\":{frame.Enemies.Length},\"projectiles\":{frame.Projectiles.Length},\"bossAlive\":{frame.BossAlive.ToString().ToLowerInvariant()},\"mode\":\"{mode}\",\"tab\":\"{tab}\",\"policy\":\"{policy}\",\"party\":[%.1f{frame.PartyPos.X},%.1f{frame.PartyPos.Y}]}}")
#endif
      |> AdaptiveMonoGameProgram.ofProgram
      |> AdaptiveMonoGameProgram.withBank soundBank
      |> AdaptiveMonoGameProgram.withConfig(fun (game, _) ->
        game.Content.RootDirectory <- "Content")

    let game = new AdaptiveMonoGameGame<Frame.RenderFrame>(program)
    game.Run()
    0
