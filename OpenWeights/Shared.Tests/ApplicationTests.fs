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
            state.Stamina.Current.UpdateTo 0.0<Stamina> |> ignore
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
      "full 5-language squad clears Stage 1 Boss and advances to Ruminate-o3"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 4000.0<Tokens>
        }

        let state, runner = mkRunner cfg

        runner.Post(fun () ->
          Application.buyUpgrade(RecruitCSharp, state) |> ignore
          Application.buyUpgrade(RecruitGSharp, state) |> ignore
          Application.buyUpgrade(RecruitMew, state) |> ignore
          Application.buyUpgrade(RecruitOly, state) |> ignore
          Application.buyUpgrade(NativeAot, state) |> ignore
          Application.buyUpgrade(SpanZeroAlloc, state) |> ignore)

        let mutable frame = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal frame.ActiveHeroes.Length 5 "all 5 .NET languages active"

        let mutable steps = 0

        while not frame.CanBreakthrough && steps < 400 do
          frame <- runner.Step(TimeSpan.FromSeconds 0.05)
          steps <- steps + 1

        Expect.isTrue frame.CanBreakthrough "squad defeats Quip-4o boss"

        runner.Post(fun () -> Application.breakthroughStage state)
        let stage2 = runner.Step(TimeSpan.FromSeconds 0.016)

        Expect.equal
          stage2.Stage.BlockerName
          "Ruminate-o3"
          "advanced to Stage 2 (Ruminate-o3)")
  ]
