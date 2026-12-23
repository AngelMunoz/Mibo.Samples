namespace OpenWeights.State

open System.Collections.Frozen
open System.Collections.Generic
open System.IO
open System.Reflection
open Mibo.Layout
open Mibo.Markup

module StageLayout =

  let toFrozen(entries: seq<string * 'T>) : FrozenDictionary<string, 'T> =
    entries
    |> Seq.map(fun (k, v) -> KeyValuePair(k, v))
    |> FrozenDictionary.ToFrozenDictionary

  let elementOf
    (name: string, w: int, h: int, tile: StageTile)
    : Doc.ElementDecl<StageTile> = {
    Name = name
    Extent = ValueSome { W = w; H = h }
    Body = [| Doc.Op.Fill tile |]
  }

  let surface: Doc.Surface<StageTile> = {
    Words =
      toFrozen [
        "floor", Floor
        "pattern", PatternFloor
        "conduit", Conduit
        "hero_pad", HeroPad
        "edge_gate", EdgeGate
        "pillar", Pillar
        "boss_gate", BossGate
        "barrier_strip", BarrierStrip
      ]
    Kernels =
      toFrozen [
        "pattern",
        Doc.Gen2(fun x y -> if (x + y) % 2 = 0 then PatternFloor else Floor)
      ]
    Elements =
      toFrozen [
        "hero_pad", elementOf("hero_pad", 4, 4, HeroPad)
        "edge_gate", elementOf("edge_gate", 1, 1, EdgeGate)
        "pillar", elementOf("pillar", 1, 1, Pillar)
        "boss_gate", elementOf("boss_gate", 2, 2, BossGate)
        "barrier_strip", elementOf("barrier_strip", 1, 2, BarrierStrip)
      ]
    Span = ValueNone
    WithSpan = ValueNone
  }

  let findLayer
    (layerName: string, layers: DocFlow.BuiltLayer<StageTile>[])
    : Result<DocFlow.BuiltLayer<StageTile>, StageLoadError> =
    layers
    |> Array.tryFind(fun layer -> layer.Name = layerName)
    |> Option.map Ok
    |> Option.defaultWith(fun () -> Error(MissingLayer layerName))

  let anchorFromLandmark
    (
      tag: string,
      fallback: struct (int * int),
      layer: DocFlow.BuiltLayer<StageTile>
    ) : struct (int * int) =
    match layer.Landmarks.Tagged.TryGetValue tag with
    | true, r :: _ -> struct (r.X + r.W / 2, r.Y + r.H / 2)
    | _ -> fallback

  let centersFromLandmark
    (tag: string, layer: DocFlow.BuiltLayer<StageTile>)
    : struct (int * int)[] =
    match layer.Landmarks.Tagged.TryGetValue tag with
    | true, rects ->
      rects
      |> List.rev
      |> List.map(fun r -> struct (r.X + r.W / 2, r.Y + r.H / 2))
      |> List.toArray
    | false, _ -> [||]

  let inline extractLayers
    (layers: DocFlow.BuiltLayer<StageTile>[])
    : Result<
        struct (DocFlow.BuiltLayer<StageTile> * DocFlow.BuiltLayer<StageTile>),
        StageLoadError
       >
    =
    match findLayer("backdrop", layers), findLayer("arena", layers) with
    | Ok backdrop, Ok arena -> Ok(struct (backdrop, arena))
    | Error err, _
    | _, Error err -> Error err

  let inline toArenaLayout
    (
      stageTitle: string,
      struct (backdrop: DocFlow.BuiltLayer<StageTile>,
              arena: DocFlow.BuiltLayer<StageTile>)
    ) : ArenaLayout =
    let fallbackCenter =
      struct (backdrop.Grid.Width / 2, backdrop.Grid.Height / 2)

    let heroAnchor = anchorFromLandmark("hero_pad", fallbackCenter, arena)

    let bossAnchor =
      anchorFromLandmark(
        "boss_gate",
        struct (backdrop.Grid.Width - 3, backdrop.Grid.Height / 2),
        arena
      )

    {
      StageTitle = stageTitle
      Width = backdrop.Grid.Width
      Height = backdrop.Grid.Height
      Backdrop = backdrop.Grid
      Arena = arena.Grid
      HeroAnchorCell = heroAnchor
      BossAnchorCell = bossAnchor
      SpawnGateCells = centersFromLandmark("edge_gate", arena)
      ObstacleCells = centersFromLandmark("pillar", arena)
    }

  let buildFromKdl
    (stageTitle: string, kdlSource: string)
    : Result<ArenaLayout, StageLoadError> =
    DocFlow.buildLayers(surface, kdlSource)
    |> Result.mapError(fun detail ->
      MarkupFailed(stageTitle, MarkupError.format detail))
    |> Result.bind extractLayers
    |> Result.map(fun pair -> toArenaLayout(stageTitle, pair))

  let readEmbeddedKdl(resourceSuffix: string) : Result<string, StageLoadError> =
    let asm = Assembly.GetExecutingAssembly()

    asm.GetManifestResourceNames()
    |> Array.tryFind(fun name -> name.EndsWith(resourceSuffix))
    |> Option.bind(fun fullName ->
      asm.GetManifestResourceStream fullName
      |> Option.ofObj
      |> Option.map(fun stream ->
        use s = stream
        use reader = new StreamReader(s)
        reader.ReadToEnd()))
    |> function
      | Some src -> Ok src
      | None -> Error(ResourceMissing resourceSuffix)

  let loadStage(stage: StageDef) : Result<ArenaLayout, StageLoadError> =
    readEmbeddedKdl stage.ResourceName
    |> Result.bind(fun src -> buildFromKdl(stage.Title, src))
