module OpenWeights.Tests.StageLayoutTests

open System.Numerics
open Expecto
open OpenWeights.State

let tests =
  testList "StageLayout & IsoMath" [
    testCase
      "closedai_1_quip.kdl loads 14x14 arena and 4 edge spawn gates"
      (fun () ->
        let stage = Catalog.stageAt 0<StageIdx>

        match StageLayout.loadStage stage with
        | Error err -> failtest $"Expected closedai_1 KDL to load, got %A{err}"
        | Ok layout ->
          Expect.equal layout.Width 14 "grid width"
          Expect.equal layout.Height 14 "grid height"

          Expect.equal
            layout.SpawnGateCells.Length
            4
            "four perimeter spawn gates"

          Expect.equal layout.ObstacleCells.Length 4 "four atrium pillars")

    testCase
      "all 7 campaign stages load unique KDL arenas from ClosedAI to Misantropic"
      (fun () ->
        Expect.equal Catalog.stages.Length 7 "7 campaign stages"

        let uniqueMaps =
          Catalog.stages
          |> Array.map(fun s -> s.ResourceName)
          |> Array.distinct

        Expect.equal uniqueMaps.Length 7 "each stage has a distinct KDL map"

        Expect.equal
          (Catalog.stageAt 0<StageIdx>).BlockerName
          "Quip-4o"
          "stage 1 boss"

        Expect.equal
          (Catalog.stageAt 1<StageIdx>).BlockerName
          "Ruminate-o3"
          "stage 2 boss"

        Expect.equal
          (Catalog.stageAt 2<StageIdx>).Company
          ClosedAI
          "stage 3 ClosedAI company boss"

        Expect.equal
          (Catalog.stageAt 3<StageIdx>).BlockerName
          "Couplet"
          "stage 4 Haiku parody"

        Expect.equal
          (Catalog.stageAt 4<StageIdx>).BlockerName
          "Ballad"
          "stage 5 Sonnet parody"

        Expect.equal
          (Catalog.stageAt 5<StageIdx>).BlockerName
          "Symphony"
          "stage 6 Opus parody"

        Expect.equal
          (Catalog.stageAt 6<StageIdx>).Company
          Misantropic
          "stage 7 final villain"

        for stage in Catalog.stages do
          match StageLayout.loadStage stage with
          | Ok layout ->
            Expect.isGreaterThan
              layout.SpawnGateCells.Length
              0
              $"{stage.Title} has spawn gates"
          | Error err ->
            failtest $"Stage {stage.Title} failed to load: %A{err}")

    testCase
      "IsoMath worldToScreen and screenToWorld round-trip cleanly"
      (fun () ->
        let cam = Vector2(7f, 7f)
        let center = Vector2(640f, 360f)
        let world = Vector2(4.25f, 9.75f)
        let screen = IsoMath.worldToScreen(world, cam, center)
        let roundTripped = IsoMath.screenToWorld(screen, cam, center)

        Expect.floatClose
          Accuracy.medium
          (float roundTripped.X)
          (float world.X)
          "X round-trip"

        Expect.floatClose
          Accuracy.medium
          (float roundTripped.Y)
          (float world.Y)
          "Y round-trip")

    testCase
      "missing arena layer returns explicit MissingLayer error"
      (fun () ->
        let kdl = "map 6 4 { layer backdrop { fill floor } }"

        match StageLayout.buildFromKdl("Broken Stage", kdl) with
        | Error(MissingLayer "arena") -> ()
        | other -> failtest $"Expected MissingLayer \"arena\", got %A{other}")

    testCase "unknown tile word returns MarkupFailed error" (fun () ->
      let kdl = "map 6 4 { layer backdrop { fill nonexistent_tile } }"

      match StageLayout.buildFromKdl("Invalid Word", kdl) with
      | Error(MarkupFailed("Invalid Word", _)) -> ()
      | other -> failtest $"Expected MarkupFailed, got %A{other}")
  ]
