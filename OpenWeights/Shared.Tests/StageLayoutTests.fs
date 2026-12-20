module OpenWeights.Tests.StageLayoutTests

open System.Numerics
open Expecto
open OpenWeights.State

let tests =
  testList "StageLayout & IsoMath" [
    testCase
      "misantropic_1_couplet.kdl loads 36x36 arena and 8 edge spawn gates"
      (fun () ->
        let stage = Catalog.stageAt 0<StageIdx>

        match StageLayout.loadStage stage with
        | Error err -> failtest $"Expected Stage 1 KDL to load, got %A{err}"
        | Ok layout ->
          Expect.equal layout.Width 36 "grid width"
          Expect.equal layout.Height 36 "grid height"

          Expect.equal
            layout.SpawnGateCells.Length
            8
            "eight perimeter spawn gates"

          Expect.isGreaterThan layout.ObstacleCells.Length 4 "multiple pillars")

    testCase
      "all 7 campaign stages interleave by tier with large unique KDL arenas"
      (fun () ->
        Expect.equal Catalog.stages.Length 7 "7 campaign stages"

        let uniqueMaps =
          Catalog.stages
          |> Array.map(fun s -> s.ResourceName)
          |> Array.distinct

        Expect.equal uniqueMaps.Length 7 "each stage has a distinct KDL map"

        Expect.equal
          (Catalog.stageAt 0<StageIdx>).BossId
          CoupletBoss
          "stage 1 Tier 1 Couplet"

        Expect.equal
          (Catalog.stageAt 1<StageIdx>).BossId
          Quip4oBoss
          "stage 2 Tier 1 Quip-4o"

        Expect.equal
          (Catalog.stageAt 2<StageIdx>).BossId
          BalladBoss
          "stage 3 Tier 2 Ballad"

        Expect.equal
          (Catalog.stageAt 3<StageIdx>).BossId
          RuminateO3Boss
          "stage 4 Tier 2 Ruminate-o3"

        Expect.equal
          (Catalog.stageAt 4<StageIdx>).BossId
          SymphonyBoss
          "stage 5 Tier 3 Symphony"

        Expect.equal
          (Catalog.stageAt 5<StageIdx>).BossId
          PaywallSovereignBoss
          "stage 6 Tier 3 Paywall Sovereign"

        Expect.equal
          (Catalog.stageAt 6<StageIdx>).BossId
          HypocriteSingularityBoss
          "stage 7 final villain"

        for stage in Catalog.stages do
          match StageLayout.loadStage stage with
          | Ok layout ->
            Expect.isGreaterThanOrEqual
              layout.Width
              36
              $"{stage.Title} is large (>= 36 tiles)"

            Expect.isGreaterThan
              layout.SpawnGateCells.Length
              0
              $"{stage.Title} has spawn gates"
          | Error err ->
            failtest $"Stage {stage.Title} failed to load: %A{err}")

    testCase
      "visibleCellBounds culls 48x48 arenas to a tight camera window"
      (fun () ->
        let bounds =
          IsoMath.visibleCellBounds(
            Vector2(24f, 24f),
            Vector2(640f, 360f),
            1280f,
            598f,
            48,
            48
          )

        let renderedW = bounds.MaxX - bounds.MinX + 1
        let renderedH = bounds.MaxY - bounds.MinY + 1
        Expect.isLessThan renderedW 48 "X range culled"
        Expect.isLessThan renderedH 48 "Y range culled")

    testCase "resolveObstacles pushes actors out of Pillar cells" (fun () ->
      let stage = Catalog.stageAt 0<StageIdx>

      match StageLayout.loadStage stage with
      | Error err -> failtest $"load failed: %A{err}"
      | Ok layout ->
        let struct (px, py) = layout.ObstacleCells[0]
        let inside = Vector2(float32 px + 0.5f, float32 py + 0.5f)
        let pushed = IsoMath.resolveObstacles(inside, 0.55f, layout.Arena)
        let dist = Vector2.Distance(inside, pushed)
        Expect.isGreaterThan dist 0.5f "pushed cleanly outside pillar center")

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
