module OpenWeights.Tests.ApplicationTests

open System
open System.Numerics
open Expecto
open Mibo.Adaptive
open OpenWeights
open OpenWeights.State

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
  testList "Application (AdaptiveHeadless)" [
    testCase "idle DPS defeats Quip-4o and advances to Ruminate-o3" (fun () ->
      let state, runner = mkRunner WorldConfig.defaults
      let dt = TimeSpan.FromSeconds 1.0

      for _ in 1..30 do
        runner.Step dt |> ignore

      let frame = runner.Step(TimeSpan.FromSeconds 0.016)

      Expect.isGreaterThanOrEqual
        frame.KillsInStage
        3
        "at least 3 blockers cleared"

      Expect.isTrue frame.CanBreakthrough "breakthrough should unlock"
      Expect.isGreaterThan (float frame.Tokens) 0.0 "tokens earned from kills"

      runner.Post(fun () -> Application.breakthroughStage state)
      let afterBreak = runner.Step(TimeSpan.FromSeconds 0.016)

      Expect.equal
        afterBreak.Stage.BlockerName
        "Ruminate-o3"
        "advanced to Stage 2 (Ruminate-o3)")

    testCase
      "manual move steers party, then 2.5s idle hands off to AutoPilot"
      (fun () ->
        let state, runner = mkRunner WorldConfig.defaults
        let startFrame = runner.Step(TimeSpan.FromSeconds 0.016)

        // Steer right in screen space for 0.5s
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

        // Release movement and stay idle past the 2.5s AutoMoveDelay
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
      "buying upgrades and recruiting C# increases adaptive DPS projection"
      (fun () ->
        let cfg = {
          WorldConfig.defaults with
              StartingTokens = 200.0<Tokens>
        }

        let state, runner = mkRunner cfg
        let before = runner.Step(TimeSpan.FromSeconds 0.016)

        runner.Post(fun () ->
          Application.buyUpgrade(SourceGenerators, state) |> ignore
          Application.buyUpgrade(RecruitCSharp, state) |> ignore
          Application.buyUpgrade(NativeAot, state) |> ignore)

        let after = runner.Step(TimeSpan.FromSeconds 0.016)
        Expect.equal after.ActiveHeroes.Length 2 "F# and C# active"

        Expect.isGreaterThan
          (float after.TotalDps)
          (float before.TotalDps)
          "DPS projection must increase after upgrades and recruitment")
  ]
