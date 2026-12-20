namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type ProjectileEntry = {
  Lang: LanguageId
  Pos: Vector2
  Vel: Vector2
  Dir: Vector2
  Damage: float<Damage>
  Radius: float32
  Life: float32
  PierceLeft: int
  LastHitId: int
}

[<Struct>]
type BeamEntry = {
  Lang: LanguageId
  FromPos: Vector2
  ToPos: Vector2
  Life: float32
  MaxLife: float32
}

[<Struct>]
type ProjectileTickArgs = {
  Dt: float32
  PartyPos: Vector2
  ActiveHeroes: LanguageDef[]
  ClickPower: float<Damage>
  TotalDps: float<Damage / Seconds>
  ArenaSize: Vector2
  Stage: StageDef
}

[<Struct>]
type ManualVolleyArgs = {
  Origin: Vector2
  ClickPower: float<Damage>
}

[<Struct>]
type SpawnProjArgs = {
  Lang: LanguageId
  Origin: Vector2
  Dir: Vector2
  Speed: float32
  Damage: float<Damage>
  Radius: float32
  Pierce: int
}

[<Struct>]
type ChainArgs = {
  Origin: Vector2
  Damage: float<Damage>
  Stage: StageDef
}

[<Struct>]
type HeroFireArgs = {
  Hero: LanguageDef
  Origin: Vector2
  Tick: ProjectileTickArgs
}

type ProjectilesModel() =
  member val Entries = ResizeArray<ProjectileEntry>(96) with get
  member val Beams = ResizeArray<BeamEntry>(24) with get
  member val Cooldowns = Array.create 5 0.0f with get

  member val ProjectilesSnapshot =
    CVal.create<ProjectileView[]> [||] with get, set

  member val BeamsSnapshot = CVal.create<BeamArcView[]> [||] with get, set

module Projectiles =

  [<Literal>]
  let AttackRange = 9.5f

  [<Literal>]
  let MaxProjectiles = 96

  let formationOffsets: Vector2[] = [|
    Vector2(0f, 0f)
    Vector2(-0.85f, 0.35f)
    Vector2(0.35f, -0.85f)
    Vector2(-1.3f, -0.35f)
    Vector2(-0.35f, -1.3f)
  |]

  let slotOf(lang: LanguageId) : int =
    match lang with
    | FSharp -> 0
    | CSharp -> 1
    | GSharp -> 2
    | Mew -> 3
    | Oly -> 4

  let cooldownOf(lang: LanguageId) : float32 =
    match lang with
    | FSharp -> 0.52f
    | CSharp -> 0.62f
    | GSharp -> 0.95f
    | Mew -> 0.44f
    | Oly -> 1.15f

  let init() : ProjectilesModel = ProjectilesModel()

  let publishSnapshots(model: ProjectilesModel) : unit =
    let projArr = Array.zeroCreate<ProjectileView> model.Entries.Count

    for i in 0 .. model.Entries.Count - 1 do
      let p = model.Entries[i]

      projArr[i] <- {
        Lang = p.Lang
        Pos = p.Pos
        Dir = p.Dir
        Radius = p.Radius
      }

    let beamArr = Array.zeroCreate<BeamArcView> model.Beams.Count

    for i in 0 .. model.Beams.Count - 1 do
      let b = model.Beams[i]

      let ratio =
        if b.MaxLife <= 0f then
          0f
        else
          Math.Clamp(b.Life / b.MaxLife, 0f, 1f)

      beamArr[i] <- {
        Lang = b.Lang
        FromPos = b.FromPos
        ToPos = b.ToPos
        LifeRatio = ratio
      }

    model.ProjectilesSnapshot.UpdateTo projArr |> ignore
    model.BeamsSnapshot.UpdateTo beamArr |> ignore

  let clear(model: ProjectilesModel) : unit =
    model.Entries.Clear()
    model.Beams.Clear()
    Array.fill model.Cooldowns 0 model.Cooldowns.Length 0f
    publishSnapshots model

  let spawn(args: SpawnProjArgs, model: ProjectilesModel) : unit =
    if
      model.Entries.Count < MaxProjectiles && args.Dir.LengthSquared() > 0.0001f
    then
      let n = Vector2.Normalize args.Dir

      model.Entries.Add {
        Lang = args.Lang
        Pos = args.Origin
        Vel = n * args.Speed
        Dir = n
        Damage = args.Damage
        Radius = args.Radius
        Life = 2.4f
        PierceLeft = args.Pierce
        LastHitId = -1
      }

  let rotateVec(v: Vector2, radians: float32) : Vector2 =
    let c = MathF.Cos radians
    let s = MathF.Sin radians
    Vector2(v.X * c - v.Y * s, v.X * s + v.Y * c)

  let fireManualVolley
    (args: ManualVolleyArgs, swarms: SwarmsModel, model: ProjectilesModel)
    : unit =
    let dir =
      match
        Swarms.tryFindNearestEnemyPos(args.Origin, AttackRange + 4f, swarms)
      with
      | ValueSome target -> target - args.Origin
      | ValueNone -> Vector2(1f, -0.35f)

    spawn(
      {
        Lang = FSharp
        Origin = args.Origin
        Dir = dir
        Speed = 10.5f
        Damage = args.ClickPower
        Radius = 0.24f
        Pierce = 3
      },
      model
    )

  let fireChainLightning
    (args: ChainArgs, swarms: SwarmsModel, model: ProjectilesModel)
    : SwarmEvent list option =
    match Swarms.tryFindNearestEnemy(args.Origin, AttackRange, swarms) with
    | ValueNone -> None
    | ValueSome firstIdx ->
      let events = ResizeArray<SwarmEvent>()
      let mutable curOrigin = args.Origin
      let mutable curIdx = firstIdx
      let mutable jumpsLeft = 3

      while jumpsLeft > 0 && curIdx >= 0 do
        let targetPos = Swarms.enemyPosAt(curIdx, swarms)

        model.Beams.Add {
          Lang = GSharp
          FromPos = curOrigin
          ToPos = targetPos
          Life = 0.22f
          MaxLife = 0.22f
        }

        match
          Swarms.applyDamageAt(
            {
              EnemyIndex = curIdx
              Damage = args.Damage
              Stage = args.Stage
            },
            swarms
          )
        with
        | ValueSome ev -> events.Add ev
        | ValueNone -> ()

        let prevId = Swarms.enemyIdAt(curIdx, swarms)
        curOrigin <- targetPos
        jumpsLeft <- jumpsLeft - 1

        match Swarms.tryFindNextChainEnemy(curOrigin, prevId, swarms) with
        | ValueSome nextIdx -> curIdx <- nextIdx
        | ValueNone -> curIdx <- -1

      Some(Seq.toList events)

  let fireLanguageAttack
    (args: HeroFireArgs, swarms: SwarmsModel, model: ProjectilesModel)
    : SwarmEvent list option =
    let heroScale =
      let totalWeight =
        args.Tick.ActiveHeroes |> Array.sumBy(fun h -> float h.BaseDps)

      if totalWeight <= 0.01 then
        1.0
      else
        max 1.0 (float args.Tick.TotalDps / totalWeight)

    let cd = float(cooldownOf args.Hero.Id)
    let volleyDmg = args.Hero.BaseDps * (cd * 1.0<Seconds>) * heroScale

    match args.Hero.Id with
    | GSharp ->
      fireChainLightning(
        {
          Origin = args.Origin
          Damage = volleyDmg * 0.72
          Stage = args.Tick.Stage
        },
        swarms,
        model
      )
    | other ->
      match Swarms.tryFindNearestEnemyPos(args.Origin, AttackRange, swarms) with
      | ValueNone -> None
      | ValueSome targetPos ->
        let baseDir = targetPos - args.Origin

        match other with
        | FSharp ->
          spawn(
            {
              Lang = FSharp
              Origin = args.Origin
              Dir = baseDir
              Speed = 9.4f
              Damage = volleyDmg
              Radius = 0.22f
              Pierce = 2
            },
            model
          )
        | CSharp ->
          spawn(
            {
              Lang = CSharp
              Origin = args.Origin
              Dir = baseDir
              Speed = 8.4f
              Damage = volleyDmg * 1.15
              Radius = 0.25f
              Pierce = 1
            },
            model
          )
        | Mew ->
          let spread = 0.22f

          for angle in [| -spread; 0f; spread |] do
            spawn(
              {
                Lang = Mew
                Origin = args.Origin
                Dir = rotateVec(baseDir, angle)
                Speed = 10.2f
                Damage = volleyDmg * 0.52
                Radius = 0.18f
                Pierce = 1
              },
              model
            )
        | Oly ->
          spawn(
            {
              Lang = Oly
              Origin = args.Origin
              Dir = baseDir
              Speed = 12.0f
              Damage = volleyDmg * 1.45
              Radius = 0.30f
              Pierce = 4
            },
            model
          )
        | GSharp -> ()

        Some []

  let tick
    (args: ProjectileTickArgs, swarms: SwarmsModel, model: ProjectilesModel)
    : SwarmEvent list =
    let dt = max 0f args.Dt
    let events = ResizeArray<SwarmEvent>()

    args.ActiveHeroes
    |> Array.iteri(fun idx hero ->
      let slot = slotOf hero.Id
      model.Cooldowns[slot] <- max 0f (model.Cooldowns[slot] - dt)

      if model.Cooldowns[slot] <= 0f then
        let origin =
          args.PartyPos + formationOffsets[idx % formationOffsets.Length]

        match
          fireLanguageAttack(
            {
              Hero = hero
              Origin = origin
              Tick = args
            },
            swarms,
            model
          )
        with
        | Some firedEvents ->
          for ev in firedEvents do
            events.Add ev

          model.Cooldowns[slot] <- cooldownOf hero.Id
        | None -> ())

    let count = Swarms.enemyCount swarms
    let mutable pIdx = model.Entries.Count - 1

    while pIdx >= 0 do
      let p = model.Entries[pIdx]
      let nextPos = p.Pos + p.Vel * dt
      let nextLife = p.Life - dt

      let outOfBounds =
        nextPos.X < -1f
        || nextPos.Y < -1f
        || nextPos.X > args.ArenaSize.X + 1f
        || nextPos.Y > args.ArenaSize.Y + 1f

      if nextLife <= 0f || outOfBounds then
        model.Entries.RemoveAt pIdx
      else
        let mutable pierceLeft = p.PierceLeft
        let mutable lastHitId = p.LastHitId

        for eIdx in 0 .. count - 1 do
          if pierceLeft > 0 && Swarms.enemyAliveAt(eIdx, swarms) then
            let eId = Swarms.enemyIdAt(eIdx, swarms)

            if eId <> lastHitId then
              let hitDist = p.Radius + Swarms.enemyRadiusAt(eIdx, swarms)
              let ePos = Swarms.enemyPosAt(eIdx, swarms)

              if
                Vector2.DistanceSquared(nextPos, ePos) <= hitDist * hitDist
              then
                lastHitId <- eId
                pierceLeft <- pierceLeft - 1

                match
                  Swarms.applyDamageAt(
                    {
                      EnemyIndex = eIdx
                      Damage = p.Damage
                      Stage = args.Stage
                    },
                    swarms
                  )
                with
                | ValueSome ev -> events.Add ev
                | ValueNone -> ()

        if pierceLeft <= 0 then
          model.Entries.RemoveAt pIdx
        else
          model.Entries[pIdx] <-
            {
              p with
                  Pos = nextPos
                  Life = nextLife
                  PierceLeft = pierceLeft
                  LastHitId = lastHitId
            }

      pIdx <- pIdx - 1

    let mutable bIdx = model.Beams.Count - 1

    while bIdx >= 0 do
      let b = model.Beams[bIdx]
      let nextLife = b.Life - dt

      if nextLife <= 0f then
        model.Beams.RemoveAt bIdx
      else
        model.Beams[bIdx] <- { b with Life = nextLife }

      bIdx <- bIdx - 1

    publishSnapshots model
    Seq.toList events
