namespace OpenWeights

open System.Numerics
open Mibo.Adaptive
open Mibo.Audio
open Mibo.Elmish
open OpenWeights.State
open OpenWeights.State.Systems

module Application =

  let ArenaViewportCenter = Vector2(640f, 360f)

  let captureSaveData(state: State) : SaveData = {
    SchemaVersion = Persistence.SchemaVersion
    Tokens = AVal.getValue state.Economy.Tokens
    TotalTokensEarned = AVal.getValue state.Economy.TotalTokensEarned
    StageIndex = AVal.getValue state.Swarms.StageIndex
    TotalKills = AVal.getValue state.Swarms.TotalKills
    RebootCount = AVal.getValue state.Stamina.RebootCount
    OpenRsiCount = AVal.getValue state.Prestige.OpenRsiCount
    OpenWeightShards = AVal.getValue state.Prestige.OpenWeightShards
    UpgradeLevels = Economy.snapshotUpgrades state.Economy
    UnlockedLanguages = Economy.snapshotLanguages state.Economy
  }

  let applySaveData
    (data: SaveData, state: State)
    : Result<unit, StageLoadError> =
    let stage = Catalog.stageAt data.StageIndex

    StageLayout.loadStage stage
    |> Result.map(fun layout ->
      Transaction.run(fun () ->
        Economy.restore(
          data.Tokens,
          data.TotalTokensEarned,
          data.UpgradeLevels,
          data.UnlockedLanguages,
          state.Economy
        )

        Prestige.restore(
          data.OpenRsiCount,
          data.OpenWeightShards,
          state.Prestige
        )

        Swarms.resetToStage(stage, data.TotalKills, state.Swarms)
        Stamina.restoreRebootCount(data.RebootCount, state.Stamina)
        Projectiles.clear state.Projectiles
        Debuffs.clear state.Debuffs
        Effects.clear state.Effects
        state.Arena.Set layout
        PartyMovement.resetForLayout(layout, state.Movement)

        state.StatusBanner.Set
          $"Loaded {stage.Title} ({int data.Tokens} tok, {data.OpenWeightShards} Shards).")
      |> ignore

      // Read MaxStamina after the restore transaction commits so shard & upgrade
      // bonuses are reflected immediately.
      Transaction.run(fun () ->
        let maxStam = AVal.getValue state.Projections.MaxStamina
        Stamina.restoreFull(maxStam, state.Stamina))
      |> ignore)

  let saveGame(state: State) : Result<unit, SaveError> =
    let data = captureSaveData state
    let res = Persistence.saveToFile(state.SavePath, data)

    match res with
    | Ok() ->
      Transaction.run(fun () ->
        state.StatusBanner.Set $"Saved game ({int data.Tokens} tok).")
      |> ignore
    | Error(WriteFailed(_, detail)) ->
      Transaction.run(fun () -> state.StatusBanner.Set $"Save failed: {detail}")
      |> ignore

    res

  let loadGame(state: State) : Result<unit, LoadError> =
    match Persistence.loadFromFile state.SavePath with
    | Error err ->
      let msg =
        match err with
        | FileMissing _ -> "No save file found yet (press F5 to save)."
        | ReadFailed(_, d) -> $"Load read failed: {d}"
        | InvalidJson d -> $"Save JSON invalid: {d}"
        | UnsupportedVersion(found, exp) ->
          $"Save v{found} unsupported (expected v{exp})."
        | CorruptField(field, d) -> $"Corrupt save field '{field}': {d}"

      Transaction.run(fun () -> state.StatusBanner.Set msg) |> ignore
      Error err
    | Ok data ->
      match applySaveData(data, state) with
      | Ok() -> Ok()
      | Error stageErr ->
        Transaction.run(fun () ->
          state.StatusBanner.Set $"Load stage error: %A{stageErr}")
        |> ignore

        Error(CorruptField("stageIndex", $"%A{stageErr}"))

  let resetProgress(state: State) : Result<unit, StageLoadError> =
    let fresh: SaveData = {
      SchemaVersion = Persistence.SchemaVersion
      Tokens = 0.0<Tokens>
      TotalTokensEarned = 0.0<Tokens>
      StageIndex = 0<StageIdx>
      TotalKills = 0
      RebootCount = 0
      OpenRsiCount = 0
      OpenWeightShards = 0
      UpgradeLevels = [||]
      UnlockedLanguages = [| FSharp |]
    }

    Persistence.deleteFile state.SavePath

    applySaveData(fresh, state)
    |> Result.map(fun () ->
      Transaction.run(fun () ->
        Skills.clear state.Skills
        Automation.setPolicy(ManualOnly, state.Automation)
        Automation.setTab(GlobalTab, state.Automation)
        state.Automation.AutoAdvance.Set false
        state.TransitionAlpha.Set 0f
        state.TransitionPhase.Set 0

        state.StatusBanner.Set "Progress wiped! Fresh start on Stage 1.")
      |> ignore)

  let triggerPrestige(state: State) : Result<int, StageLoadError> =
    let stageIdx = AVal.getValue state.Swarms.StageIndex
    let cleared = AVal.getValue state.Swarms.StageCleared

    if not(Prestige.canPrestige(stageIdx, cleared)) then
      Transaction.run(fun () ->
        state.StatusBanner.Set
          "Clear Stage 7 (Hypocrite Singularity) to trigger Open RSI Prestige!")
      |> ignore

      Ok 0
    else
      let stage1 = Catalog.stageAt 0<StageIdx>

      StageLayout.loadStage stage1
      |> Result.map(fun layout ->
        let mutable gained = 0

        Transaction.run(fun () ->
          let earned = AVal.getValue state.Economy.TotalTokensEarned
          gained <- Prestige.triggerOpenRsi(earned, state.Prestige)
          Economy.resetForPrestige state.Economy
          Swarms.resetToStage(stage1, 0, state.Swarms)
          Projectiles.clear state.Projectiles
          Debuffs.clear state.Debuffs
          Effects.clear state.Effects
          state.Arena.Set layout
          PartyMovement.resetForLayout(layout, state.Movement)

          let totalShards =
            AVal.getValue state.Prestige.OpenWeightShards + gained

          let elapsed = AVal.getValue state.Elapsed
          AudioBank.play(PrestigeRsiCue, elapsed, state.Audio)

          Effects.spawnText(
            {
              Pos = AVal.getValue state.Movement.Position
              Text = $"+{gained} OPEN SHARDS!"
              Rgb = struct (110uy, 245uy, 200uy)
              StartHeightPx = 88f
            },
            state.Effects
          )

          state.StatusBanner.Set
            $"OPEN RSI PRESTIGE! +{gained} Shards ({totalShards} total, +{totalShards * 50}%% DPS).")
        |> ignore

        // Read MaxStamina after the prestige transaction commits.
        Transaction.run(fun () ->
          let maxStam = AVal.getValue state.Projections.MaxStamina
          Stamina.restoreFull(maxStam, state.Stamina))
        |> ignore

        Persistence.saveToFile(state.SavePath, captureSaveData state) |> ignore
        gained)

  let toggleMute(state: State) : unit =
    Transaction.run(fun () ->
      let muted = AudioBank.toggleMute state.Audio

      state.StatusBanner.Set(
        if muted then
          "Audio muted (M to unmute)"
        else
          "Audio unmuted"
      ))
    |> ignore

  let handleSwarmEvents(state: State, events: SwarmEvent list) : unit =
    let elapsed = AVal.getValue state.Elapsed
    let tokenMult = AVal.getValue state.Projections.TokenMultiplier
    let mutable killsDelta = 0
    let mutable tokensDelta = 0.0<Tokens>
    let mutable playedShardCue = false

    for ev in events do
      match ev with
      | EnemyKilled(pos, reward, isBoss) ->
        killsDelta <- killsDelta + 1
        Swarms.spawnShard(pos, reward, state.Swarms)

        AudioBank.playAt(
          (if isBoss then StageClearedCue else EnemyKilledCue),
          pos,
          elapsed,
          state.Audio
        )

        Effects.spawnBurst(
          {
            Pos = pos
            Count = if isBoss then 16 else 8
            Rgb =
              if isBoss then
                struct (255uy, 210uy, 92uy)
              else
                struct (245uy, 108uy, 128uy)
            Speed = if isBoss then 4.2f else 2.8f
            SizePx = if isBoss then 6.5f else 4.5f
          },
          state.Effects
        )

        Effects.spawnText(
          {
            Pos = pos
            Text = $"+{int reward} tok"
            Rgb = struct (255uy, 232uy, 118uy)
            StartHeightPx = if isBoss then 76f else 46f
          },
          state.Effects
        )

        if isBoss then
          state.Swarms.StageCleared.Set true
          Debuffs.clear state.Debuffs
          let maxStam = AVal.getValue state.Projections.MaxStamina
          Stamina.restoreFull(maxStam, state.Stamina)
          let stage = AVal.getValue state.Projections.CurrentStage

          let msg =
            if Prestige.canPrestige(stage.Index, true) then
              $"FINAL BOSS ({stage.BlockerName}) defeated! Press [P] for OPEN RSI Prestige!"
            else
              $"{stage.CompanyName} ({stage.BlockerName}) defeated! Press ENTER to advance."

          state.StatusBanner.Set msg
      | BossSpawned stageIdx ->
        let stage = Catalog.stageAt stageIdx
        AudioBank.play(BossSpawnedCue, elapsed, state.Audio)

        state.StatusBanner.Set
          $"BOSS: {stage.CompanyName} - {stage.BlockerName} entered the arena!"
      | StageCleared _ -> ()
      | ShardCollected amount ->
        tokensDelta <- tokensDelta + amount * tokenMult

        if not playedShardCue then
          playedShardCue <- true
          AudioBank.play(ShardPickupCue, elapsed, state.Audio)
          let partyPos = AVal.getValue state.Movement.Position

          Effects.spawnBurst(
            {
              Pos = partyPos
              Count = 5
              Rgb = struct (255uy, 224uy, 96uy)
              Speed = 2.0f
              SizePx = 3.5f
            },
            state.Effects
          )
      | StageAdvanced newIdx ->
        let nextStage = Catalog.stageAt newIdx

        match StageLayout.loadStage nextStage with
        | Ok layout ->
          state.Arena.Set layout
          PartyMovement.resetForLayout(layout, state.Movement)
          Projectiles.clear state.Projectiles
          Debuffs.clear state.Debuffs
          Effects.clear state.Effects
          let maxStam = AVal.getValue state.Projections.MaxStamina
          Stamina.restoreFull(maxStam, state.Stamina)

          state.StatusBanner.Set
            $"Entered {nextStage.Title} - {nextStage.CompanyName}: {nextStage.BlockerName}"
        | Error err ->
          state.StatusBanner.Set
            $"Stage load error for {nextStage.Title}: %A{err}"

    // Apply accumulated deltas once per batch because cval.Set buffers writes
    // inside Transaction.run (repeated getValue+Set would overwrite prior writes).
    if killsDelta > 0 then
      let kills = AVal.getValue state.Swarms.KillsInStage + killsDelta
      let total = AVal.getValue state.Swarms.TotalKills + killsDelta
      state.Swarms.KillsInStage.Set kills
      state.Swarms.TotalKills.Set total

    if tokensDelta > 0.0<Tokens> then
      Economy.earnTokens(tokensDelta, state.Economy)

  let handleDebuffEvents(state: State, events: DebuffEvent list) : unit =
    let elapsed = AVal.getValue state.Elapsed

    for ev in events do
      match ev with
      | HazardActivated(pos, kind) ->
        let rgb = Debuffs.rgbOf kind
        AudioBank.playAt(HazardActivatedCue, pos, elapsed, state.Audio)

        Effects.spawnBurst(
          {
            Pos = pos
            Count = 10
            Rgb = rgb
            Speed = 3.1f
            SizePx = 4.5f
          },
          state.Effects
        )

        Effects.spawnText(
          {
            Pos = pos
            Text = Debuffs.labelOf kind
            Rgb = rgb
            StartHeightPx = 96f
          },
          state.Effects
        )

  let handleStaminaEvents(state: State, events: StaminaEvent list) : unit =
    let elapsed = AVal.getValue state.Elapsed

    for ev in events do
      match ev with
      | StaminaExhausted ->
        let stage = AVal.getValue state.Projections.CurrentStage
        let maxStam = AVal.getValue state.Projections.MaxStamina
        let layout = AVal.getValue state.Arena
        let partyPos = AVal.getValue state.Movement.Position
        let reboots = Stamina.softReboot(maxStam, state.Stamina)
        Swarms.resetWave(stage, state.Swarms)
        Projectiles.clear state.Projectiles
        Debuffs.clear state.Debuffs
        PartyMovement.resetForLayout(layout, state.Movement)
        AudioBank.play(SoftRebootCue, elapsed, state.Audio)

        Effects.spawnText(
          {
            Pos = partyPos
            Text = $"REBOOT #{reboots}"
            Rgb = struct (255uy, 108uy, 132uy)
            StartHeightPx = 68f
          },
          state.Effects
        )

        state.StatusBanner.Set
          $"ThreadPool Exhausted! Soft Reboot #{reboots} - kept all Tokens, Upgrades & Heroes."

  let handleEconomyEvents(state: State, events: EconomyEvent list) : unit =
    let elapsed = AVal.getValue state.Elapsed

    for ev in events do
      match ev with
      | UpgradePurchased(id, newLvl) ->
        AudioBank.play(UpgradeBoughtCue, elapsed, state.Audio)

        Catalog.tryFindUpgrade id
        |> ValueOption.iter(fun def ->
          match def.Effect with
          | StaminaEfficiency(_, bonus) ->
            let cur = AVal.getValue state.Stamina.Current
            let maxS = AVal.getValue state.Projections.MaxStamina
            state.Stamina.Current.Set(min maxS (cur + bonus))
          | _ -> ()

          state.StatusBanner.Set $"Upgraded {def.Name} -> Lv.{int newLvl}")
      | HeroRecruited hero ->
        Catalog.tryFindLanguage hero
        |> ValueOption.iter(fun lang ->
          state.StatusBanner.Set $"{lang.Name} ({lang.Role}) joined the squad!")

  let manualStrike(state: State) : unit =
    let origin = AVal.getValue state.Movement.Position
    let clickDmg = AVal.getValue state.Projections.ClickPower

    Transaction.run(fun () ->
      state.Swarms.AttackPulse.Set 1f
      let elapsed = AVal.getValue state.Elapsed

      AudioBank.playThrottled(
        "manual_shot",
        ShootVolley,
        {
          Volume = 0.40f
          Pan = 0f
          Pitch = 1.04f
        },
        0.08f,
        elapsed,
        state.Audio
      )

      Projectiles.fireManualVolley(
        {
          Origin = origin
          ClickPower = clickDmg
        },
        Swarms.query state.Swarms,
        state.Projectiles
      )

      Effects.spawnBurst(
        {
          Pos = origin
          Count = 6
          Rgb = struct (95uy, 215uy, 255uy)
          Speed = 3.2f
          SizePx = 4.0f
        },
        state.Effects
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

      state.StatusBanner.Set label)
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
          | HeroLocked req -> $"Recruit %A{req} first to unlock this upgrade."
          | MaxLevelReached _ -> "Upgrade already at max level."
          | InsufficientTokens(req, avail) ->
            $"Need {int req} tokens (have {int avail})."

        state.StatusBanner.Set msg
        outcome <- Error err)
    |> ignore

    outcome

  let setTrayTab(tab: TrayTab, state: State) : unit =
    Transaction.run(fun () -> Automation.setTab(tab, state.Automation))
    |> ignore

  let setAutoPolicy(policy: AutoBuyPolicy, state: State) : unit =
    Transaction.run(fun () ->
      Automation.setPolicy(policy, state.Automation)

      state.StatusBanner.Set
        $"Auto-Buy Policy: {Automation.policyLabel policy}")
    |> ignore

  let toggleAutoAdvance(state: State) : unit =
    Transaction.run(fun () ->
      let enabled = Automation.toggleAutoAdvance state.Automation

      state.StatusBanner.Set(
        if enabled then
          "Auto-Advance: ON (advances after boss clear)"
        else
          "Auto-Advance: OFF (farm current stage)"
      ))
    |> ignore

  let visibleCardsForTab(tab: TrayTab, state: State) : UpgradeCardSnapshot[] =
    match tab with
    | GlobalTab -> AVal.getValue state.Projections.GlobalCards
    | SquadTab -> AVal.getValue state.Projections.SquadCards
    | AutoTab -> [||]

  let buyHotkeyOnActiveTab(hotkey: int, state: State) : bool =
    let tab = AVal.getValue state.Automation.ActiveTab

    match tab with
    | AutoTab ->
      let idx = hotkey - 1

      if idx >= 0 && idx < Automation.allPolicies.Length then
        setAutoPolicy(Automation.allPolicies[idx], state)
        true
      elif hotkey = 8 then
        toggleAutoAdvance state
        true
      else
        false
    | GlobalTab
    | SquadTab ->
      let cards = visibleCardsForTab(tab, state)

      match cards |> Array.tryFind(fun c -> c.Def.Hotkey = hotkey) with
      | Some card ->
        buyUpgrade(card.Def.Id, state) |> ignore
        true
      | None -> false

  let tryBuyUpgradeAtScreenPos(screenPos: Vector2, state: State) : bool =
    match UpgradeTray.tryHitTab screenPos with
    | ValueSome tab ->
      setTrayTab(tab, state)
      true
    | ValueNone ->
      let tab = AVal.getValue state.Automation.ActiveTab

      match tab with
      | AutoTab ->
        match UpgradeTray.tryHitCardIndex screenPos 8 with
        | ValueSome idx when idx < Automation.allPolicies.Length ->
          setAutoPolicy(Automation.allPolicies[idx], state)
          true
        | ValueSome 7 ->
          toggleAutoAdvance state
          true
        | _ -> false
      | GlobalTab
      | SquadTab ->
        let cards = visibleCardsForTab(tab, state)

        match UpgradeTray.tryHitCardIndex screenPos cards.Length with
        | ValueSome idx ->
          buyUpgrade(cards[idx].Def.Id, state) |> ignore
          true
        | ValueNone -> false

  let castSkill(id: SkillId, state: State) : bool =
    let origin = AVal.getValue state.Movement.Position
    let heroes = AVal.getValue state.Projections.ActiveHeroes
    let totalDps = AVal.getValue state.Projections.TotalDps
    let stage = AVal.getValue state.Projections.CurrentStage
    let maxStam = AVal.getValue state.Projections.MaxStamina
    let elapsed = AVal.getValue state.Elapsed
    let mutable castOk = false

    Transaction.run(fun () ->
      match Skills.tryCast(id, origin, heroes, state.Skills) with
      | ValueNone -> ()
      | ValueSome effect ->
        castOk <- true
        state.Swarms.AttackPulse.Set 1f
        AudioBank.play(SkillCastCue, elapsed, state.Audio)

        match effect with
        | PurgeHazardsAndHeal(fraction, pos) ->
          Debuffs.clear state.Debuffs
          let cur = AVal.getValue state.Stamina.Current
          state.Stamina.Current.Set(min maxStam (cur + maxStam * fraction))

          Effects.spawnBurst(
            {
              Pos = pos
              Count = 16
              Rgb = struct (88uy, 245uy, 186uy)
              Speed = 4.6f
              SizePx = 6.0f
            },
            state.Effects
          )

          Effects.spawnText(
            {
              Pos = pos
              Text = "GC.COLLECT()!"
              Rgb = struct (88uy, 245uy, 186uy)
              StartHeightPx = 92f
            },
            state.Effects
          )

          state.StatusBanner.Set
            "GC.Collect() purged all ground hazards & restored 40% Stamina!"
        | BurstAreaDamage(pos, radius, dpsMult, rgb, banner) ->
          let burstDmg = totalDps * (dpsMult * 1.0<Seconds>)
          let radiusSq = radius * radius
          let query = Swarms.query state.Swarms
          let count = query.EnemyCount()
          let hitEvents = ResizeArray<SwarmEvent>()

          for i in 0 .. count - 1 do
            if query.EnemyAliveAt i then
              let ePos = query.EnemyPosAt i

              if Vector2.DistanceSquared(pos, ePos) <= radiusSq then
                match
                  Swarms.applyDamageAt(
                    {
                      EnemyIndex = i
                      Damage = burstDmg
                      Stage = stage
                    },
                    state.Swarms
                  )
                with
                | ValueSome ev -> hitEvents.Add ev
                | ValueNone -> ()

          if hitEvents.Count > 0 then
            Swarms.compactDeadAndPublish state.Swarms
            handleSwarmEvents(state, Seq.toList hitEvents)

          Effects.spawnBurst(
            {
              Pos = pos
              Count = 16
              Rgb = rgb
              Speed = 5.0f
              SizePx = 6.0f
            },
            state.Effects
          )

          Effects.spawnText(
            {
              Pos = pos
              Text = banner
              Rgb = rgb
              StartHeightPx = 94f
            },
            state.Effects
          )

          state.StatusBanner.Set banner)
    |> ignore

    castOk

  let breakthroughStage(state: State) : unit =
    Transaction.run(fun () ->
      let events = Swarms.tryAdvanceStage state.Swarms
      handleSwarmEvents(state, events))
    |> ignore

  let requestStageAdvance(state: State) : unit =
    Transaction.run(fun () ->
      let canBreak = AVal.getValue state.Projections.CanBreakthrough
      let phase = AVal.getValue state.TransitionPhase

      if canBreak && phase = 0 then
        state.TransitionPhase.Set 1
        state.TransitionAlpha.Set 0f)
    |> ignore

  let init
    (getState: unit -> State)
    (ctx: AdaptiveFrameContext)
    : AdaptiveInit<Frame.RenderFrame> =
    let state = getState()

    match GameContext.tryGetService<IAudio> ctx.Context with
    | ValueSome audio -> AudioBank.attach(audio, state.Audio)
    | ValueNone -> ()

    ctx.Audio.setLoopVolume("ambience", 0.35f)
    ctx.Audio.playLoop("ambience", AudioBank.AmbientMusicKey)
    ctx.Audio.setMusicVolume 0.72f
    state.Audio.CurrentTrack <- AudioBank.MisantropicMusicKey
    ctx.Audio.playMusic AudioBank.MisantropicMusicKey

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
    let mutable debuffEvents: DebuffEvent list = []
    let mutable staminaEvents: StaminaEvent list = []

    Transaction.run(fun () ->
      let elapsed = AVal.getValue state.Elapsed + dt32
      state.Elapsed.Set elapsed

      let partyPos = AVal.getValue state.Movement.Position

      let nearestThreat =
        Swarms.tryFindNearestEnemyPos(partyPos, 4.5f, state.Swarms)

      let nearestShard = Swarms.tryFindNearestShardPos(partyPos, state.Swarms)

      let nearestHazard =
        Debuffs.tryFindNearestHazardPos(partyPos, 4.0f, state.Debuffs)

      let moveSpeedMult = AVal.getValue state.Debuffs.MoveSpeedMultiplier
      let stageCleared = AVal.getValue state.Swarms.StageCleared
      let autoAdvance = AVal.getValue state.Automation.AutoAdvance
      let fetchAllShards = stageCleared && not autoAdvance

      PartyMovement.tick(
        {
          Dt = dt32
          Elapsed = elapsed
          ArenaSize = arenaSize
          ArenaGrid = layout.Arena
          NearestThreat = nearestThreat
          NearestShard = nearestShard
          NearestHazard = nearestHazard
          MoveSpeedMultiplier = moveSpeedMult
          FetchAllShards = fetchAllShards
        },
        state.Movement
      )

      let updatedPartyPos = AVal.getValue state.Movement.Position

      let partyVel =
        if dt32 > 1e-4f then
          (updatedPartyPos - partyPos) / dt32
        else
          Vector2.Zero

      ctx.Audio.setListener3D(AudioBank.listenerAt updatedPartyPos partyVel)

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

      let projHits =
        Projectiles.tick(
          {
            Dt = dt32
            PartyPos = updatedPartyPos
            MoveScreenDir = AVal.getValue state.Movement.MoveScreenDir
            ActiveHeroes = activeHeroes
            ClickPower = clickPower
            TotalDps = totalDps
            ArenaSize = arenaSize
            Stage = stage
          },
          Swarms.query state.Swarms,
          state.Projectiles
        )

      let hitEvents = ResizeArray<SwarmEvent>()
      let elapsedNow = AVal.getValue state.Elapsed

      for lang in Projectiles.firedHeroes state.Projectiles do
        AudioBank.playThrottled(
          $"hero_shot_%A{lang}",
          ShootVolley,
          AudioBank.heroShotVoice lang,
          0.16f,
          elapsedNow,
          state.Audio
        )

      for h in projHits do
        let hitPos = Swarms.enemyPosAt(h.EnemyIndex, state.Swarms)

        match
          Swarms.applyDamageAt(
            {
              EnemyIndex = h.EnemyIndex
              Damage = h.Damage
              Stage = h.Stage
            },
            state.Swarms
          )
        with
        | ValueSome ev -> hitEvents.Add ev
        | ValueNone ->
          AudioBank.playThrottledAt(
            "enemy_hit",
            EnemyKilledCue,
            {
              Volume = 0.24f
              Pan = 0f
              Pitch = 0.70f
            },
            hitPos,
            0.18f,
            elapsedNow,
            state.Audio
          )

      projEvents <- Seq.toList hitEvents

      if not(List.isEmpty projEvents) then
        Swarms.compactDeadAndPublish state.Swarms

      let bossAlive = AVal.getValue state.Swarms.CurrentBossAlive

      debuffEvents <-
        Debuffs.tick(
          {
            Dt = dt32
            PartyPos = updatedPartyPos
            ArenaSize = arenaSize
            Stage = stage
            BossAlive = bossAlive
          },
          state.Debuffs
        )

      Effects.tick(dt32, state.Effects)
      Skills.tick(dt32, activeHeroes, state.Skills)

      let contactDrain = AVal.getValue state.Swarms.ContactDrainRate

      if contactDrain > 0.0<Stamina / Seconds> then
        AudioBank.playThrottled(
          "enemy_drain",
          HazardActivatedCue,
          {
            Volume = 0.22f
            Pan = 0f
            Pitch = 0.76f
          },
          0.75f,
          elapsedNow,
          state.Audio
        )

      let rawDrain = contactDrain + AVal.getValue state.Debuffs.DrainPerSec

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

    let bossActive =
      AVal.getValue state.Swarms.CurrentBossAlive
      || int stage.Index >= Prestige.FinalStageIndex

    let desiredTrack = AudioBank.trackKeyFor(stage.Company, bossActive)

    if state.Audio.CurrentTrack <> desiredTrack then
      state.Audio.CurrentTrack <- desiredTrack
      ctx.Audio.playMusic desiredTrack

    if
      not(List.isEmpty swarmEvents)
      || not(List.isEmpty projEvents)
      || not(List.isEmpty debuffEvents)
      || not(List.isEmpty staminaEvents)
    then
      ctx.Intents.post(fun () ->
        Transaction.run(fun () ->
          handleSwarmEvents(state, swarmEvents @ projEvents)
          handleDebuffEvents(state, debuffEvents)
          handleStaminaEvents(state, staminaEvents))
        |> ignore)

    // Automation policy evaluation (runs cleanly outside combat loop)
    let allCards = AVal.getValue state.Projections.UpgradeCards
    let stamRatio = AVal.getValue state.Projections.StaminaRatio

    let candidates =
      allCards
      |> Array.map(fun c -> c.Def, c.NextCost, c.Affordable, c.IsLocked)

    match Automation.tick(dt32, candidates, stamRatio, state.Automation) with
    | ValueSome upgradeId ->
      ctx.Intents.post(fun () -> buyUpgrade(upgradeId, state) |> ignore)
    | ValueNone -> ()

    // Slow fade-out -> stage advance -> slow fade-in for Auto-Advance so boss
    // defeat VFX and clear banners stay visible before jumping stages.
    let autoAdvance = AVal.getValue state.Automation.AutoAdvance
    let canBreak = AVal.getValue state.Projections.CanBreakthrough
    let fadePhase = AVal.getValue state.TransitionPhase
    let fadeAlpha = AVal.getValue state.TransitionAlpha

    match fadePhase with
    | 0 ->
      if autoAdvance && canBreak then
        Transaction.run(fun () ->
          state.TransitionPhase.Set 1
          state.TransitionAlpha.Set 0f)
        |> ignore
    | 1 ->
      if not canBreak then
        Transaction.run(fun () ->
          state.TransitionPhase.Set 0
          state.TransitionAlpha.Set 0f)
        |> ignore
      else
        let nextAlpha = min 1f (fadeAlpha + dt32 / 1.1f)

        if nextAlpha >= 1f then
          ctx.Intents.post(fun () ->
            Transaction.run(fun () ->
              let events = Swarms.tryAdvanceStage state.Swarms
              handleSwarmEvents(state, events)
              state.TransitionAlpha.Set 1f
              state.TransitionPhase.Set 2)
            |> ignore)
        else
          Transaction.run(fun () -> state.TransitionAlpha.Set nextAlpha)
          |> ignore
    | _ ->
      let nextAlpha = max 0f (fadeAlpha - dt32 / 0.85f)

      Transaction.run(fun () ->
        state.TransitionAlpha.Set nextAlpha

        if nextAlpha <= 0f then
          state.TransitionPhase.Set 0)
      |> ignore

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
