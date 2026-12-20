namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Elmish
open OpenWeights.State
open OpenWeights.State.Systems

module Application =

  /// Center of the playable 2.5D isometric viewport (leaves room for the top HUD
  /// bar and bottom upgrade tray on a 1280x800 canvas).
  let ArenaViewportCenter = Vector2(640f, 360f)

  let handleCombatEvents(state: State, events: CombatEvent list) : unit =
    for ev in events do
      match ev with
      | EnemyDefeated(reward, _) -> Economy.earnTokens(reward, state.Economy)
      | StageBarrierReady stageIdx ->
        let stage = Catalog.stageAt stageIdx

        state.StatusBanner.UpdateTo
          $"{stage.CompanyName} ({stage.BlockerName}) barrier cracked! Press ENTER to break through."
        |> ignore
      | StageAdvanced newIdx ->
        let nextStage = Catalog.stageAt newIdx

        match StageLayout.loadStage nextStage with
        | Ok layout ->
          state.Arena.UpdateTo layout |> ignore
          PartyMovement.resetForLayout(layout, state.Movement)

          state.StatusBanner.UpdateTo
            $"Entered {nextStage.Title} - {nextStage.CompanyName}: {nextStage.BlockerName}"
          |> ignore
        | Error err ->
          state.StatusBanner.UpdateTo
            $"Stage load error for {nextStage.Title}: %A{err}"
          |> ignore

  let handleEconomyEvents(state: State, events: EconomyEvent list) : unit =
    for ev in events do
      match ev with
      | UpgradePurchased(id, newLvl) ->
        Catalog.tryFindUpgrade id
        |> ValueOption.iter(fun def ->
          state.StatusBanner.UpdateTo $"Upgraded {def.Name} -> Lv.{int newLvl}"
          |> ignore)
      | HeroRecruited hero ->
        Catalog.tryFindLanguage hero
        |> ValueOption.iter(fun lang ->
          state.StatusBanner.UpdateTo
            $"{lang.Name} ({lang.Role}) joined the squad!"
          |> ignore)

  let manualStrike(state: State) : unit =
    let clickDmg = AVal.getValue state.Projections.ClickPower
    let stage = AVal.getValue state.Projections.CurrentStage

    Transaction.run(fun () ->
      let events = Combat.applyManualStrike(clickDmg, stage, state.Combat)
      handleCombatEvents(state, events))
    |> ignore

  let setMoveDirection(screenDir: Vector2, state: State) : unit =
    Transaction.run(fun () ->
      PartyMovement.setHeldScreenDir(screenDir, state.Movement))
    |> ignore

  let moveToScreenPos(screenPos: Vector2, state: State) : unit =
    let layout = AVal.getValue state.Arena
    let camPos = AVal.getValue state.Movement.CameraPos
    let worldPos = IsoMath.screenToWorld(screenPos, camPos, ArenaViewportCenter)
    let arenaSize = Vector2(float32 layout.Width, float32 layout.Height)

    Transaction.run(fun () ->
      PartyMovement.setMoveTarget(worldPos, arenaSize, state.Movement))
    |> ignore

  let toggleAutoMode(state: State) : unit =
    Transaction.run(fun () ->
      let mode = PartyMovement.toggleMode state.Movement

      let label =
        match mode with
        | AutoPilot -> "AUTO-PILOT enabled (press arrows/click to steer)"
        | Manual -> "MANUAL control enabled (2.5s idle switches to Auto)"

      state.StatusBanner.UpdateTo label |> ignore)
    |> ignore

  let buyUpgrade
    (upgradeId: UpgradeId, state: State)
    : Result<unit, PurchaseError> =
    let mutable outcome = Ok()

    Transaction.run(fun () ->
      match Economy.tryPurchase(upgradeId, state.Economy) with
      | Ok events ->
        handleEconomyEvents(state, events)
        outcome <- Ok()
      | Error err ->
        let msg =
          match err with
          | UnknownUpgrade _ -> "Unknown upgrade."
          | MaxLevelReached _ -> "Upgrade already at max level."
          | InsufficientTokens(req, avail) ->
            $"Need {int req} tokens (have {int avail})."

        state.StatusBanner.UpdateTo msg |> ignore
        outcome <- Error err)
    |> ignore

    outcome

  let breakthroughStage(state: State) : unit =
    Transaction.run(fun () ->
      let events = Combat.tryAdvanceStage state.Combat
      handleCombatEvents(state, events))
    |> ignore

  let init
    (getState: unit -> State)
    (_ctx: AdaptiveFrameContext)
    : AdaptiveInit<Frame.RenderFrame> =
    AdaptiveInit.ofFrameBuilder(Frame.force getState)

  let update
    (getState: unit -> State)
    (ctx: AdaptiveContext)
    (gameTime: GameTime)
    : unit =
    let state = getState()
    let dtSec = gameTime.ElapsedGameTime.TotalSeconds
    let dt = dtSec * 1.0<Seconds>
    let layout = AVal.getValue state.Arena
    let arenaSize = Vector2(float32 layout.Width, float32 layout.Height)

    let tickArgs: CombatTickArgs = {
      Dt = dt
      Dps = AVal.getValue state.Projections.TotalDps
      Stage = AVal.getValue state.Projections.CurrentStage
    }

    let mutable combatEvents = []

    Transaction.run(fun () ->
      let elapsed = AVal.getValue state.Elapsed + float32 dtSec
      state.Elapsed.UpdateTo elapsed |> ignore

      let moveArgs: MovementTickArgs = {
        Dt = float32 dtSec
        Elapsed = elapsed
        ArenaSize = arenaSize
      }

      PartyMovement.tick(moveArgs, state.Movement)
      combatEvents <- Combat.tick(tickArgs, state.Combat))
    |> ignore

    if not(List.isEmpty combatEvents) then
      ctx.Intents.post(fun () ->
        Transaction.run(fun () -> handleCombatEvents(state, combatEvents))
        |> ignore)

  let program
    (boot: AdaptiveFrameContext -> unit)
    (getState: unit -> State)
    (subscribe: AdaptiveFrameContext -> amap<SubId, AdaptiveSub>)
    : AdaptiveProgram<Frame.RenderFrame> =
    AdaptiveProgram.mkProgram
      (fun ctx ->
        boot ctx
        (init getState ctx) |> AdaptiveInit.withSubscriptions subscribe)
      (update getState)
