namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Elmish
open OpenWeights.State
open OpenWeights.State.Systems

module Application =

  let ArenaViewportCenter = Vector2(640f, 360f)

  let handleSwarmEvents(state: State, events: SwarmEvent list) : unit =
    for ev in events do
      match ev with
      | EnemyKilled(pos, reward, isBoss) ->
        let kills = AVal.getValue state.Swarms.KillsInStage + 1
        let total = AVal.getValue state.Swarms.TotalKills + 1
        state.Swarms.KillsInStage.UpdateTo kills |> ignore
        state.Swarms.TotalKills.UpdateTo total |> ignore
        Swarms.spawnShard(pos, reward, state.Swarms)

        if isBoss then
          state.Swarms.StageCleared.UpdateTo true |> ignore
          let maxStam = AVal.getValue state.Projections.MaxStamina
          Stamina.restoreFull(maxStam, state.Stamina)
          let stage = AVal.getValue state.Projections.CurrentStage

          state.StatusBanner.UpdateTo
            $"{stage.CompanyName} ({stage.BlockerName}) defeated! Press ENTER to advance."
          |> ignore
      | BossSpawned stageIdx ->
        let stage = Catalog.stageAt stageIdx

        state.StatusBanner.UpdateTo
          $"BOSS: {stage.CompanyName} - {stage.BlockerName} entered the arena!"
        |> ignore
      | StageCleared _ -> ()
      | ShardCollected amount -> Economy.earnTokens(amount, state.Economy)
      | StageAdvanced newIdx ->
        let nextStage = Catalog.stageAt newIdx

        match StageLayout.loadStage nextStage with
        | Ok layout ->
          state.Arena.UpdateTo layout |> ignore
          PartyMovement.resetForLayout(layout, state.Movement)
          Projectiles.clear state.Projectiles
          let maxStam = AVal.getValue state.Projections.MaxStamina
          Stamina.restoreFull(maxStam, state.Stamina)

          state.StatusBanner.UpdateTo
            $"Entered {nextStage.Title} - {nextStage.CompanyName}: {nextStage.BlockerName}"
          |> ignore
        | Error err ->
          state.StatusBanner.UpdateTo
            $"Stage load error for {nextStage.Title}: %A{err}"
          |> ignore

  let handleStaminaEvents(state: State, events: StaminaEvent list) : unit =
    for ev in events do
      match ev with
      | StaminaExhausted ->
        let stage = AVal.getValue state.Projections.CurrentStage
        let maxStam = AVal.getValue state.Projections.MaxStamina
        let layout = AVal.getValue state.Arena
        let reboots = Stamina.softReboot(maxStam, state.Stamina)
        Swarms.resetWave(stage, state.Swarms)
        Projectiles.clear state.Projectiles
        PartyMovement.resetForLayout(layout, state.Movement)

        state.StatusBanner.UpdateTo
          $"ThreadPool Exhausted! Soft Reboot #{reboots} - kept all Tokens, Upgrades & Heroes."
        |> ignore

  let handleEconomyEvents(state: State, events: EconomyEvent list) : unit =
    for ev in events do
      match ev with
      | UpgradePurchased(id, newLvl) ->
        Catalog.tryFindUpgrade id
        |> ValueOption.iter(fun def ->
          match def.Effect with
          | StaminaEfficiency(_, bonus) ->
            let cur = AVal.getValue state.Stamina.Current
            let maxS = AVal.getValue state.Projections.MaxStamina
            state.Stamina.Current.UpdateTo(min maxS (cur + bonus)) |> ignore
          | _ -> ()

          state.StatusBanner.UpdateTo $"Upgraded {def.Name} -> Lv.{int newLvl}"
          |> ignore)
      | HeroRecruited hero ->
        Catalog.tryFindLanguage hero
        |> ValueOption.iter(fun lang ->
          state.StatusBanner.UpdateTo
            $"{lang.Name} ({lang.Role}) joined the squad!"
          |> ignore)

  let manualStrike(state: State) : unit =
    let origin = AVal.getValue state.Movement.Position
    let clickDmg = AVal.getValue state.Projections.ClickPower

    Transaction.run(fun () ->
      state.Swarms.AttackPulse.UpdateTo 1f |> ignore

      Projectiles.fireManualVolley(
        {
          Origin = origin
          ClickPower = clickDmg
        },
        state.Swarms,
        state.Projectiles
      ))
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
      let events = Swarms.tryAdvanceStage state.Swarms
      handleSwarmEvents(state, events))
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
    let dt32 = float32 dtSec
    let layout = AVal.getValue state.Arena
    let arenaSize = Vector2(float32 layout.Width, float32 layout.Height)
    let stage = AVal.getValue state.Projections.CurrentStage
    let activeHeroes = AVal.getValue state.Projections.ActiveHeroes
    let totalDps = AVal.getValue state.Projections.TotalDps
    let clickPower = AVal.getValue state.Projections.ClickPower
    let maxStamina = AVal.getValue state.Projections.MaxStamina
    let drainMult = AVal.getValue state.Projections.StaminaDrainMultiplier

    let mutable swarmEvents: SwarmEvent list = []
    let mutable projEvents: SwarmEvent list = []
    let mutable staminaEvents: StaminaEvent list = []

    Transaction.run(fun () ->
      let elapsed = AVal.getValue state.Elapsed + dt32
      state.Elapsed.UpdateTo elapsed |> ignore

      let partyPos = AVal.getValue state.Movement.Position

      let nearestThreat =
        Swarms.tryFindNearestEnemyPos(partyPos, 4.5f, state.Swarms)

      let nearestShard = Swarms.tryFindNearestShardPos(partyPos, state.Swarms)

      PartyMovement.tick(
        {
          Dt = dt32
          Elapsed = elapsed
          ArenaSize = arenaSize
          NearestThreat = nearestThreat
          NearestShard = nearestShard
        },
        state.Movement
      )

      let updatedPartyPos = AVal.getValue state.Movement.Position

      swarmEvents <-
        Swarms.tick(
          {
            Dt = dt32
            PartyPos = updatedPartyPos
            Arena = layout
            Stage = stage
          },
          state.Swarms
        )

      projEvents <-
        Projectiles.tick(
          {
            Dt = dt32
            PartyPos = updatedPartyPos
            ActiveHeroes = activeHeroes
            ClickPower = clickPower
            TotalDps = totalDps
            ArenaSize = arenaSize
            Stage = stage
          },
          state.Swarms,
          state.Projectiles
        )

      if not(List.isEmpty projEvents) then
        Swarms.compactDeadAndPublish state.Swarms

      let rawDrain = AVal.getValue state.Swarms.ContactDrainRate

      staminaEvents <-
        Stamina.tick(
          {
            Dt = dtSec * 1.0<Seconds>
            MaxStamina = maxStamina
            RawDrainRate = rawDrain
            DrainMultiplier = drainMult
          },
          state.Stamina
        ))
    |> ignore

    if
      not(List.isEmpty swarmEvents)
      || not(List.isEmpty projEvents)
      || not(List.isEmpty staminaEvents)
    then
      ctx.Intents.post(fun () ->
        Transaction.run(fun () ->
          handleSwarmEvents(state, swarmEvents)
          handleSwarmEvents(state, projEvents)
          handleStaminaEvents(state, staminaEvents))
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
