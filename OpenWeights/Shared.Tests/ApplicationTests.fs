module OpenWeights.Tests.ApplicationTests

open System
open System.Numerics
open Expecto
open Mibo.Adaptive
open OpenWeights
open OpenWeights.State
open OpenWeights.State.Systems

let mkRunner(cfg: WorldConfig) =
  match State.init cfg with
  | Error err -> failtest $"State.init failed: %A{err}"
  | Ok state ->
    let runner =
      new AdaptiveHeadless<Frame.RenderFrame>(
        Application.program ignore (fun () -> state) (fun _ -> AMap.empty)
      )

    state, runner

let tests =
  testList "Application M2 (Swarm-Idle)" [
    testCase
      "edge swarms spawn, F# fires ranged bolts, kills spawn Token Shards"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults
        let mutable frame = runner.Step(TimeSpan.FromSeconds 0.016)
        let mutable sawEnemies = false
        let mutable sawProjectiles = false

        for _ in 1..200 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)

          if frame.Enemies.Length > 0 then
            sawEnemies <- true

          if frame.Projectiles.Length > 0 then
            sawProjectiles <- true

        Expect.isTrue sawEnemies "swarms should spawn from KDL edge gates"
        Expect.isTrue sawProjectiles "F# should auto-fire ranged bolts"

        Expect.isGreaterThan
          frame.TotalKills
          0
          "auto-fired bolts should defeat swarmers"

        ignore state)

    testCase
      "Soft Reboot resets wave on Stamina exhaustion while keeping Tokens and Heroes"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 100.0<Tokens>
        }

        let state, runner = mkRunner cfg
        let startFrame = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal startFrame.RebootCount 0 "zero reboots initially"

        runner.Post(fun () ->
          Application.buyUpgrade(RecruitCSharp, state) |> ignore)

        let afterRecruit = runner.Step(TimeSpan.FromSeconds 0.016)
        let tokensBefore = afterRecruit.Tokens
        let heroesBefore = afterRecruit.ActiveHeroes.Length
        Expect.equal heroesBefore 2 "F# and C# recruited"

        // Force stamina exhaustion directly inside an intent
        runner.Post(fun () ->
          Transaction.run(fun () ->
            state.Stamina.Current.Set 0.0<Stamina>
            Application.handleStaminaEvents(state, [ StaminaExhausted ]))
          |> ignore)

        let afterReboot = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal afterReboot.RebootCount 1 "reboot count incremented"

        Expect.equal
          afterReboot.Tokens
          tokensBefore
          "tokens preserved across Soft Reboot"

        Expect.equal
          afterReboot.ActiveHeroes.Length
          heroesBefore
          "recruited heroes preserved across Soft Reboot"

        Expect.floatClose
          Accuracy.medium
          (float afterReboot.Stamina)
          (float afterReboot.MaxStamina)
          "stamina restored to max on Soft Reboot")

    testCase
      "Span<T> Zero-Alloc expands MaxStamina and reduces GC drain multiplier"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 200.0<Tokens>
        }

        let state, runner = mkRunner cfg
        let before = runner.Step(TimeSpan.FromSeconds 0.016)

        let drainBefore =
          AVal.getValue state.Projections.StaminaDrainMultiplier

        runner.Post(fun () ->
          Application.buyUpgrade(SpanZeroAlloc, state) |> ignore)

        let after = runner.Step(TimeSpan.FromSeconds 0.016)
        let drainAfter = AVal.getValue state.Projections.StaminaDrainMultiplier

        Expect.isGreaterThan
          (float after.MaxStamina)
          (float before.MaxStamina)
          "Span<T> increases Heap Stamina headroom"

        Expect.isLessThan
          drainAfter
          drainBefore
          "Span<T> cuts incoming stamina drain multiplier")

    testCase
      "manual move steers party, then 2.5s idle hands off to AutoPilot"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults
        let startFrame = runner.Step(TimeSpan.FromSeconds 0.016)

        runner.Post(fun () ->
          Application.setMoveDirection(Vector2(1f, 0f), state))

        let mutable movedFrame = startFrame

        for _ in 1..10 do
          movedFrame <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal
          movedFrame.ControlMode
          Manual
          "stays in Manual while steering"

        Expect.isGreaterThan
          (movedFrame.PartyPos.X - movedFrame.PartyPos.Y)
          (startFrame.PartyPos.X - startFrame.PartyPos.Y)
          "moving screen-right increases isometric X - Y"

        runner.Post(fun () ->
          Application.setMoveDirection(Vector2.Zero, state))

        let mutable idleFrame = movedFrame

        for _ in 1..60 do
          idleFrame <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal
          idleFrame.ControlMode
          AutoPilot
          "transitions to AutoPilot after 2.5s idle"

        let dist = Vector2.Distance(idleFrame.PartyPos, movedFrame.PartyPos)

        Expect.isGreaterThan
          dist
          0.1f
          "AutoPilot moves the squad automatically")

    testCase
      "full 5-language squad clears Stage 1 Boss (Couplet) and advances to Quip-4o"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 12000.0<Tokens>
        }

        let state, runner = mkRunner cfg

        runner.Post(fun () ->
          Application.buyUpgrade(RecruitCSharp, state) |> ignore
          Application.buyUpgrade(RecruitGSharp, state) |> ignore
          Application.buyUpgrade(RecruitMew, state) |> ignore
          Application.buyUpgrade(RecruitOly, state) |> ignore

          for _ in 1..4 do
            Application.buyUpgrade(NativeAot, state) |> ignore

          for _ in 1..3 do
            Application.buyUpgrade(SpanZeroAlloc, state) |> ignore)

        let mutable frame = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal frame.ActiveHeroes.Length 5 "all 5 .NET languages active"

        let mutable steps = 0

        while not frame.CanBreakthrough && steps < 900 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)
          steps <- steps + 1

        Expect.isTrue frame.CanBreakthrough "squad defeats Couplet boss"

        runner.Post(fun () -> Application.breakthroughStage state)
        let stage2 = runner.Step(TimeSpan.FromSeconds 0.016)

        Expect.equal
          stage2.Stage.BlockerName
          "Quip-4o"
          "advanced to Stage 2 (Quip-4o)")

    testCase
      "boss debuff telegraphs then activates with stamina drain and slow"
      (fun () ->
        let model = Debuffs.init()
        let stage = Catalog.stageAt 3<StageIdx> // Ruminate-o3 (Endless Thinking Loop, slows)
        let arenaSize = Vector2(14f, 14f)
        let partyPos = Vector2(7f, 7f)

        let mutable sawActive = false
        let mutable sawDrain = false
        let mutable sawSlow = false

        for _ in 1..100 do
          let _evs =
            Debuffs.tick(
              {
                Dt = 0.05f
                PartyPos = partyPos
                ArenaSize = arenaSize
                Stage = stage
                BossAlive = true
              },
              model
            )

          let hazards = AVal.getValue model.HazardsSnapshot

          if hazards |> Array.exists(fun h -> h.IsActive) then
            sawActive <- true

          if AVal.getValue model.DrainPerSec > 0.0<Stamina / Seconds> then
            sawDrain <- true

          if AVal.getValue model.MoveSpeedMultiplier < 1.0f then
            sawSlow <- true

        Expect.isTrue sawActive "telegraphed hazard should become active"
        Expect.isTrue sawDrain "active hazard drains stamina"
        Expect.isTrue sawSlow "Ruminate-o3 thinking loop slows party")

    testCase "Stage 7 Hypocrite Singularity spawns dual hazard zones" (fun () ->
      let model = Debuffs.init()
      let stage = Catalog.stageAt 6<StageIdx>

      let mutable maxZones = 0

      for _ in 1..50 do
        Debuffs.tick(
          {
            Dt = 0.05f
            PartyPos = Vector2(7f, 7f)
            ArenaSize = Vector2(14f, 14f)
            Stage = stage
            BossAlive = true
          },
          model
        )
        |> ignore

        let count = (AVal.getValue model.HazardsSnapshot).Length

        if count > maxZones then
          maxZones <- count

      Expect.isGreaterThanOrEqual
        maxZones
        2
        "final boss casts dual hazard zones")

    testCase
      "Effects spawn sparks and floating text, then expire cleanly"
      (fun () ->
        let model = Effects.init()

        Effects.spawnBurst(
          {
            Pos = Vector2(5f, 5f)
            Count = 6
            Rgb = struct (255uy, 200uy, 80uy)
            Speed = 2.0f
            SizePx = 4.0f
          },
          model
        )

        Effects.spawnText(
          {
            Pos = Vector2(5f, 5f)
            Text = "+12 tok"
            Rgb = struct (255uy, 232uy, 118uy)
            StartHeightPx = 40f
          },
          model
        )

        Effects.tick(0.05f, model)

        Expect.equal
          (AVal.getValue model.ParticlesSnapshot).Length
          6
          "6 live particles"

        Expect.equal
          (AVal.getValue model.TextsSnapshot).Length
          1
          "1 live floating text"

        for _ in 1..25 do
          Effects.tick(0.05f, model)

        Expect.equal
          (AVal.getValue model.ParticlesSnapshot).Length
          0
          "particles expired"

        Expect.equal
          (AVal.getValue model.TextsSnapshot).Length
          0
          "floating text expired")

    testCase
      "clicking upgrade card bounds purchases the matching upgrade"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 100.0<Tokens>
        }

        let state, runner = mkRunner cfg
        let _ = runner.Step(TimeSpan.FromSeconds 0.016)
        let struct (cx, cy, cw, ch) = UpgradeTray.cardBounds 0
        let clickPos = Vector2(cx + cw * 0.5f, cy + ch * 0.5f)
        let mutable handled = false

        runner.Post(fun () ->
          handled <- Application.tryBuyUpgradeAtScreenPos(clickPos, state))

        let after = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.isTrue handled "click hit card 0"
        Expect.equal (int after.GlobalCards[0].Level) 1 "NativeAOT upgraded")

    testCase
      "language-bound upgrades reject purchase until owner hero is recruited"
      (fun () ->
        let model = Economy.init 500.0<Tokens>

        match Economy.tryPurchase(SourceGenerators, model) with
        | Error(HeroLocked CSharp) -> ()
        | other -> failtest $"Expected HeroLocked CSharp, got %A{other}"

        match Economy.tryPurchase(RecruitCSharp, model) with
        | Ok _ -> ()
        | Error err -> failtest $"Recruit C# failed: %A{err}"

        match Economy.tryPurchase(SourceGenerators, model) with
        | Ok _ -> ()
        | Error err ->
          failtest $"SourceGenerators should unlock after C#: %A{err}")

    testCase "Automation policy selects the right upgrade category" (fun () ->
      let requireUpgrade id =
        match Catalog.tryFindUpgrade id with
        | ValueSome def -> def
        | ValueNone -> failtest $"Missing upgrade %A{id}"

      let globalDef = requireUpgrade NativeAot
      let recruitDef = requireUpgrade RecruitCSharp
      let fsharpDef = requireUpgrade LetInline
      let survDef = requireUpgrade SpanZeroAlloc

      let candidates = [|
        globalDef, 75.0<Tokens>, true, false
        recruitDef, 45.0<Tokens>, true, false
        fsharpDef, 10.0<Tokens>, true, false
        survDef, 55.0<Tokens>, true, false
      |]

      Expect.equal
        (Automation.chooseNextUpgrade(ManualOnly, candidates, 1.0f, 3))
        ValueNone
        "ManualOnly buys nothing"

      Expect.equal
        (Automation.chooseNextUpgrade(RecruitFirst, candidates, 1.0f, 3))
        (ValueSome RecruitCSharp)
        "RecruitFirst buys recruit"

      Expect.equal
        (Automation.chooseNextUpgrade(CheapestFirst, candidates, 1.0f, 3))
        (ValueSome LetInline)
        "CheapestFirst buys cheapest"

      Expect.equal
        (Automation.chooseNextUpgrade(
          FocusLanguage FSharp,
          candidates,
          1.0f,
          3
        ))
        (ValueSome LetInline)
        "FocusLanguage FSharp picks F#"

      Expect.equal
        (Automation.chooseNextUpgrade(SurvivalFirst, candidates, 0.4f, 3))
        (ValueSome SpanZeroAlloc)
        "SurvivalFirst picks Span<T> when stamina low")

    testCase
      "active skills obey cooldowns and hero unlocks, and GC.Collect clears hazards"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults
        let _ = runner.Step(TimeSpan.FromSeconds 0.016)
        let mutable castQ1 = false
        let mutable castQ2 = false
        let mutable castR = false
        let mutable castE = false

        runner.Post(fun () ->
          castQ1 <- Application.castSkill(PipelineOverdrive, state)
          castQ2 <- Application.castSkill(PipelineOverdrive, state)
          castR <- Application.castSkill(RoslynStorm, state) // C# locked

          Transaction.run(fun () -> state.Stamina.Current.Set 40.0<Stamina>)
          |> ignore

          castE <- Application.castSkill(GcCollect, state))

        let after = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.isTrue castQ1 "PipelineOverdrive casts once"
        Expect.isFalse castQ2 "PipelineOverdrive on cooldown"
        Expect.isFalse castR "RoslynStorm locked without C#"
        Expect.isTrue castE "GC.Collect casts"

        Expect.isGreaterThan
          (float after.Stamina)
          70.0
          "GC.Collect restored 40% stamina"

        Expect.isGreaterThanOrEqual
          after.SkillWaves.Length
          2
          "expanding shockwaves queued")

    testCase
      "stage advance collects dropped floor shards; Soft Reboot wipes them"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults
        let _ = runner.Step(TimeSpan.FromSeconds 0.016)

        // Drop shards on the floor and mark Stage 1 cleared
        runner.Post(fun () ->
          Transaction.run(fun () ->
            Swarms.spawnShard(Vector2(2f, 2f), 25.0<Tokens>, state.Swarms)
            Swarms.spawnShard(Vector2(30f, 30f), 35.0<Tokens>, state.Swarms)
            Swarms.compactDeadAndPublish state.Swarms
            state.Swarms.StageCleared.Set true)
          |> ignore)

        let beforeAdv = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal beforeAdv.TokenShards.Length 2 "two dropped shards"

        runner.Post(fun () -> Application.breakthroughStage state)
        let afterAdv = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal (int afterAdv.Stage.Index) 1 "advanced to Stage 2"
        Expect.equal afterAdv.TokenShards.Length 0 "floor shards swept"

        Expect.equal
          (float afterAdv.Tokens)
          60.0
          "both floor shards credited on advance"

        // Now drop shards and force a Soft Reboot: shards must be wiped!
        runner.Post(fun () ->
          Transaction.run(fun () ->
            Swarms.spawnShard(Vector2(5f, 5f), 99.0<Tokens>, state.Swarms)
            state.Stamina.Current.Set 0.0<Stamina>
            Application.handleStaminaEvents(state, [ StaminaExhausted ]))
          |> ignore)

        let afterReboot = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal afterReboot.TokenShards.Length 0 "shards wiped on reboot"

        Expect.equal
          (float afterReboot.Tokens)
          60.0
          "reboot does not credit uncollected shards")

    testCase
      "Auto-Advance with RecruitFirst waits until boss HP reaches 0 before advancing"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 600.0<Tokens>
        }

        let state, runner = mkRunner cfg

        runner.Post(fun () ->
          Application.setAutoPolicy(RecruitFirst, state)
          Application.toggleAutoAdvance state)

        let mutable frame = runner.Step(TimeSpan.FromSeconds 0.016)
        let mutable sawBossDamagedWithoutAdvance = false
        let mutable bossSpawnedAt = -1
        let mutable advancedAt = -1

        for step in 1..4000 do
          if advancedAt < 0 then
            frame <- runner.Step(TimeSpan.FromSeconds 0.05)

            if int frame.Stage.Index = 0 && frame.BossAlive then
              if bossSpawnedAt < 0 then
                bossSpawnedAt <- step

              if
                frame.BossHp < frame.BossMaxHp && frame.BossHp > 0.0<Damage>
              then
                sawBossDamagedWithoutAdvance <- true

            if int frame.Stage.Index = 1 then
              advancedAt <- step

        Expect.isGreaterThan bossSpawnedAt 0 "Stage 1 boss spawned"

        Expect.isTrue
          sawBossDamagedWithoutAdvance
          "boss took damage without prematurely advancing"

        Expect.isGreaterThan
          advancedAt
          bossSpawnedAt
          "advanced to Stage 2 only after boss was defeated")

    testCase
      "PartyMovement FetchAllShards steers Auto-Pilot toward a distant floor shard"
      (fun () ->
        let stage = Catalog.stageAt 0<StageIdx>

        match StageLayout.loadStage stage with
        | Error err -> failtest $"load failed: %A{err}"
        | Ok layout ->
          let start = Vector2(16f, 16f)
          let distantShard = Vector2(28f, 28f)

          let model =
            PartyMovementModel(
              position = start,
              cameraPos = start,
              mode = AutoPilot
            )

          PartyMovement.tick(
            {
              Dt = 0.25f
              Elapsed = 1.0f
              ArenaSize = Vector2(float32 layout.Width, float32 layout.Height)
              ArenaGrid = layout.Arena
              NearestThreat = ValueNone
              NearestShard = ValueSome distantShard
              NearestHazard = ValueNone
              MoveSpeedMultiplier = 1.0f
              FetchAllShards = true
            },
            model
          )

          let nextPos = AVal.getValue model.Position

          Expect.isLessThan
            (Vector2.Distance(nextPos, distantShard))
            (Vector2.Distance(start, distantShard) - 0.5f)
            "Auto-Pilot dashes toward distant shard in FARM mode")

    testCase
      "Open RSI Prestige awards shards, resets run to Stage 1, and boosts DPS and Stamina"
      (fun () ->
        let tmpSave =
          System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ow_prestige_test_{Guid.NewGuid():N}.json"
          )

        try
          let cfg = {
            WorldConfig.defaults with
                StartingTokens = 9000.0<Tokens>
                InitialStageIndex = 6<StageIdx>
                SavePath = tmpSave
          }

          let state, runner = mkRunner cfg
          let baseFrame = runner.Step(TimeSpan.FromSeconds 0.016)
          let baseDps = float baseFrame.TotalDps
          let baseMaxStam = float baseFrame.MaxStamina

          runner.Post(fun () ->
            Application.buyUpgrade(RecruitCSharp, state) |> ignore

            Transaction.run(fun () -> state.Swarms.StageCleared.Set true)
            |> ignore)

          let readyFrame = runner.Step(TimeSpan.FromSeconds 0.016)
          Expect.isTrue readyFrame.CanPrestige "Stage 7 clear unlocks prestige"

          let mutable gained = 0

          runner.Post(fun () ->
            match Application.triggerPrestige state with
            | Ok g -> gained <- g
            | Error err -> failtest $"Prestige failed: %A{err}")

          let after = runner.Step(TimeSpan.FromSeconds 0.016)
          Expect.isGreaterThanOrEqual gained 3 "9000 tokens yields >= 3 shards"
          Expect.equal after.OpenRsiCount 1 "prestige counter incremented"
          Expect.equal after.OpenWeightShards gained "shards persisted"
          Expect.equal (int after.Stage.Index) 0 "reset to Stage 1"
          Expect.equal after.ActiveHeroes.Length 1 "reset to F# solo"
          Expect.equal (float after.Tokens) 0.0 "tokens reset"

          Expect.isGreaterThan
            (float after.TotalDps)
            baseDps
            "shards permanently boost base DPS"

          Expect.isGreaterThan
            (float after.MaxStamina)
            baseMaxStam
            "shards permanently boost max Stamina"

          Expect.isTrue
            (System.IO.File.Exists tmpSave)
            "prestige auto-saves progress"
        finally
          if System.IO.File.Exists tmpSave then
            System.IO.File.Delete tmpSave)

    testCase
      "Persistence JSON round-trips save data cleanly without reflection"
      (fun () ->
        let original: SaveData = {
          SchemaVersion = Persistence.SchemaVersion
          Tokens = 432.5<Tokens>
          TotalTokensEarned = 12345.0<Tokens>
          StageIndex = 4<StageIdx>
          TotalKills = 77
          RebootCount = 3
          OpenRsiCount = 1
          OpenWeightShards = 5
          UpgradeLevels = [| LetInline, 4<Level>; SpanZeroAlloc, 2<Level> |]
          UnlockedLanguages = [| FSharp; CSharp; GSharp |]
        }

        let json = Persistence.serialize original

        match Persistence.deserialize json with
        | Error err -> failtest $"Expected valid round-trip, got %A{err}"
        | Ok loaded ->
          Expect.equal loaded.SchemaVersion original.SchemaVersion "version"
          Expect.equal loaded.Tokens original.Tokens "tokens"

          Expect.equal
            loaded.TotalTokensEarned
            original.TotalTokensEarned
            "total earned"

          Expect.equal loaded.StageIndex original.StageIndex "stage"
          Expect.equal loaded.TotalKills original.TotalKills "kills"
          Expect.equal loaded.RebootCount original.RebootCount "reboots"
          Expect.equal loaded.OpenRsiCount original.OpenRsiCount "open RSI"

          Expect.equal
            loaded.OpenWeightShards
            original.OpenWeightShards
            "shards"

          Expect.equal loaded.UpgradeLevels original.UpgradeLevels "upgrades"

          Expect.equal
            loaded.UnlockedLanguages
            original.UnlockedLanguages
            "languages")

    testCase
      "Persistence deserialize rejects invalid, outdated, and corrupt saves"
      (fun () ->
        match Persistence.deserialize "{not valid json" with
        | Error(InvalidJson _) -> ()
        | other -> failtest $"Expected InvalidJson, got %A{other}"

        let badVersion =
          """{"schemaVersion":99,"tokens":0,"totalTokensEarned":0,"stageIndex":0,"totalKills":0,"rebootCount":0,"openRsiCount":0,"openWeightShards":0}"""

        match Persistence.deserialize badVersion with
        | Error(UnsupportedVersion(99, 1)) -> ()
        | other -> failtest $"Expected UnsupportedVersion, got %A{other}"

        let negTokens =
          """{"schemaVersion":1,"tokens":-5,"totalTokensEarned":0,"stageIndex":0,"totalKills":0,"rebootCount":0,"openRsiCount":0,"openWeightShards":0}"""

        match Persistence.deserialize negTokens with
        | Error(CorruptField("tokens", _)) -> ()
        | other -> failtest $"Expected CorruptField tokens, got %A{other}"

        let badStage =
          """{"schemaVersion":1,"tokens":10,"totalTokensEarned":10,"stageIndex":42,"totalKills":0,"rebootCount":0,"openRsiCount":0,"openWeightShards":0}"""

        match Persistence.deserialize badStage with
        | Error(CorruptField("stageIndex", _)) -> ()
        | other -> failtest $"Expected CorruptField stageIndex, got %A{other}"

        let badUpgrade =
          """{"schemaVersion":1,"tokens":10,"totalTokensEarned":10,"stageIndex":0,"totalKills":0,"rebootCount":0,"openRsiCount":0,"openWeightShards":0,"upgradeLevels":{"fake_upgrade":2}}"""

        match Persistence.deserialize badUpgrade with
        | Error(CorruptField("upgradeLevels", _)) -> ()
        | other ->
          failtest $"Expected CorruptField upgradeLevels, got %A{other}")

    testCase
      "AudioBank throttles rapid cues and respects mute toggle safely"
      (fun () ->
        let bank = AudioBank.init()
        AudioBank.play(ShootVolley, 1.0f, bank)
        AudioBank.play(ShootVolley, 1.02f, bank) // within 0.08s cooldown
        AudioBank.play(ShootVolley, 1.20f, bank) // past cooldown
        Expect.equal (AVal.getValue bank.PlayCount) 2 "cooldown throttled"

        let muted = AudioBank.toggleMute bank
        Expect.isTrue muted "mute toggled on"
        AudioBank.play(BossSpawnedCue, 5.0f, bank)
        Expect.equal (AVal.getValue bank.PlayCount) 2 "muted skips playback")

    testCase
      "resetProgress wipes prestige, shards, upgrades, heroes, automation, and save file"
      (fun () ->
        let tmpSave =
          System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            $"ow_reset_test_{Guid.NewGuid():N}.json"
          )

        try
          let cfg = {
            WorldConfig.defaults with
                StartingTokens = 5000.0<Tokens>
                InitialStageIndex = 3<StageIdx>
                SavePath = tmpSave
          }

          let state, runner = mkRunner cfg
          let _ = runner.Step(TimeSpan.FromSeconds 0.016)

          runner.Post(fun () ->
            Application.buyUpgrade(RecruitCSharp, state) |> ignore
            Application.setAutoPolicy(RecruitFirst, state)
            Application.toggleAutoAdvance state

            Transaction.run(fun () ->
              Prestige.restore(2, 40, state.Prestige)
              Stamina.restoreRebootCount(5, state.Stamina))
            |> ignore

            Application.saveGame state |> ignore)

          let dirty = runner.Step(TimeSpan.FromSeconds 0.016)
          Expect.equal dirty.OpenWeightShards 40 "dirty shards"
          Expect.isTrue (System.IO.File.Exists tmpSave) "save file created"

          runner.Post(fun () ->
            match Application.resetProgress state with
            | Ok() -> ()
            | Error err -> failtest $"resetProgress failed: %A{err}")

          let clean = runner.Step(TimeSpan.FromSeconds 0.016)
          Expect.equal (int clean.Stage.Index) 0 "back to Stage 1"
          Expect.equal (float clean.Tokens) 0.0 "tokens wiped"
          Expect.equal clean.TotalKills 0 "kills wiped"
          Expect.equal clean.RebootCount 0 "reboots wiped"
          Expect.equal clean.OpenRsiCount 0 "prestige count wiped"
          Expect.equal clean.OpenWeightShards 0 "prestige shards wiped"
          Expect.equal clean.ActiveHeroes.Length 1 "only F# unlocked"
          Expect.equal clean.AutoPolicy ManualOnly "auto policy reset"
          Expect.isFalse clean.AutoAdvance "auto advance reset"

          Expect.floatClose
            Accuracy.medium
            (float clean.MaxStamina)
            Stamina.BaseMaxStamina
            "max stamina reset to base"

          Expect.isFalse (System.IO.File.Exists tmpSave) "save file deleted"
        finally
          if System.IO.File.Exists tmpSave then
            System.IO.File.Delete tmpSave)

    testCase
      "Auto-Advance uses a slow fade-out before advancing and fades back in"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults

        runner.Post(fun () ->
          Application.toggleAutoAdvance state

          Transaction.run(fun () -> state.Swarms.StageCleared.Set true)
          |> ignore)

        let early = runner.Step(TimeSpan.FromSeconds 0.05)
        Expect.equal (int early.Stage.Index) 0 "does not jump immediately"

        let mutable mid = early

        for _ in 1..10 do
          mid <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal (int mid.Stage.Index) 0 "still fading out at 0.55s"
        Expect.isGreaterThan mid.TransitionAlpha 0.25f "fade-out alpha rises"

        let mutable advanced = mid

        for _ in 1..20 do
          advanced <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal (int advanced.Stage.Index) 1 "advanced after fade-out"

        let mutable settled = advanced

        for _ in 1..25 do
          settled <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.floatClose
          Accuracy.medium
          (float settled.TransitionAlpha)
          0.0
          "fade-in returns alpha to 0")

    testCase
      "Mew CrescentBarrage and Oly DirectIlLance obey unlocks and cast waves"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 5000.0<Tokens>
        }

        let state, runner = mkRunner cfg
        let _ = runner.Step(TimeSpan.FromSeconds 0.016)
        let mutable mewLocked = true
        let mutable olyLocked = true
        let mutable mewCast = false
        let mutable olyCast = false

        runner.Post(fun () ->
          mewLocked <- not(Application.castSkill(CrescentBarrage, state))
          olyLocked <- not(Application.castSkill(DirectIlLance, state))
          Application.buyUpgrade(RecruitMew, state) |> ignore
          Application.buyUpgrade(RecruitOly, state) |> ignore)

        let _ = runner.Step(TimeSpan.FromSeconds 0.016)

        runner.Post(fun () ->
          mewCast <- Application.castSkill(CrescentBarrage, state)
          olyCast <- Application.castSkill(DirectIlLance, state))

        let after = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.isTrue mewLocked "CrescentBarrage locked before Mew"
        Expect.isTrue olyLocked "DirectIlLance locked before Oly"
        Expect.isTrue mewCast "CrescentBarrage casts after recruiting Mew"
        Expect.isTrue olyCast "DirectIlLance casts after recruiting Oly"
        Expect.equal after.SkillSlots.Length 6 "six skill slots published"

        Expect.isGreaterThanOrEqual
          after.SkillWaves.Length
          2
          "two waves active")

    testCase
      "manual requestStageAdvance uses the same fade-out/fade-in when AutoAdvance is off"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults

        runner.Post(fun () ->
          Transaction.run(fun () -> state.Swarms.StageCleared.Set true)
          |> ignore)

        let _ = runner.Step(TimeSpan.FromSeconds 0.05)

        runner.Post(fun () -> Application.requestStageAdvance state)
        let start = runner.Step(TimeSpan.FromSeconds 0.05)
        Expect.isFalse start.AutoAdvance "AutoAdvance stays off"
        Expect.equal (int start.Stage.Index) 0 "does not jump immediately"

        let mutable frame = start

        for _ in 1..12 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal (int frame.Stage.Index) 0 "still fading out"
        Expect.isGreaterThan frame.TransitionAlpha 0.3f "fade-out active"

        for _ in 1..20 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.equal (int frame.Stage.Index) 1 "advanced after manual fade-out"

        for _ in 1..25 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)

        Expect.floatClose
          Accuracy.medium
          (float frame.TransitionAlpha)
          0.0
          "fade-in settles back to 0")

    testCase
      "AudioBank.trackKeyFor switches between Misantropic, ClosedAI, and Boss tracks"
      (fun () ->
        Expect.equal
          (AudioBank.trackKeyFor(Misantropic, false))
          AudioBank.MisantropicMusicKey
          "Misantropic stage track"

        Expect.equal
          (AudioBank.trackKeyFor(ClosedAI, false))
          AudioBank.ClosedAiMusicKey
          "ClosedAI stage track"

        Expect.equal
          (AudioBank.trackKeyFor(Misantropic, true))
          AudioBank.BossMusicKey
          "Boss track overrides Misantropic"

        Expect.equal
          (AudioBank.trackKeyFor(ClosedAI, true))
          AudioBank.BossMusicKey
          "Boss track overrides ClosedAI")
  ]
