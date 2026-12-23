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
        "openweights/characters/fsharp_anim.png"
        "openweights/characters/csharp_anim.png"
        "openweights/characters/gsharp_anim.png"
        "openweights/characters/mew_anim.png"
        "openweights/characters/oly_anim.png"
        "openweights/characters/fsharp_8dir.png"
        "openweights/characters/csharp_8dir.png"
        "openweights/characters/gsharp_8dir.png"
        "openweights/characters/mew_8dir.png"
        "openweights/characters/oly_8dir.png"
        "openweights/skyboxes/sky_misantropic.png"
        "openweights/skyboxes/sky_closedai.png"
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

    let soundBank = [
      AdaptiveRaylibProgram.Sound("ow_shoot", "openweights/audio/ow_shoot.wav")
      AdaptiveRaylibProgram.Sound("ow_kill", "openweights/audio/ow_kill.wav")
      AdaptiveRaylibProgram.Sound("ow_shard", "openweights/audio/ow_shard.wav")
      AdaptiveRaylibProgram.Sound(
        "ow_upgrade",
        "openweights/audio/ow_upgrade.wav"
      )
      AdaptiveRaylibProgram.Sound("ow_skill", "openweights/audio/ow_skill.wav")
      AdaptiveRaylibProgram.Sound(
        "ow_hazard",
        "openweights/audio/ow_hazard.wav"
      )
      AdaptiveRaylibProgram.Sound("ow_boss", "openweights/audio/ow_boss.wav")
      AdaptiveRaylibProgram.Sound(
        "ow_reboot",
        "openweights/audio/ow_reboot.wav"
      )
      AdaptiveRaylibProgram.Sound("ow_clear", "openweights/audio/ow_clear.wav")
      AdaptiveRaylibProgram.Sound(
        "ow_prestige",
        "openweights/audio/ow_prestige.wav"
      )
      AdaptiveRaylibProgram.Loop(
        "ow_ambient",
        "openweights/audio/ow_ambient.wav"
      )
      AdaptiveRaylibProgram.Music(
        "ow_music_misantropic",
        "openweights/audio/ow_music_misantropic.wav"
      )
      AdaptiveRaylibProgram.Music(
        "ow_music_closedai",
        "openweights/audio/ow_music_closedai.wav"
      )
      AdaptiveRaylibProgram.Music(
        "ow_music_boss",
        "openweights/audio/ow_music_boss.wav"
      )
    ]

    let program =
      Application.program boot (fun () -> cell.Value) (Input.subscriptions cell)
      |> AdaptiveProgram.withConfig(fun _ -> config)
      |> AdaptiveProgram.withAssetsBasePath assetsBasePath
      |> AdaptiveRaylibProgram.withBank soundBank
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

    let game = new AdaptiveRaylibGame<Frame.RenderFrame>(program)
    game.Run()
    0
