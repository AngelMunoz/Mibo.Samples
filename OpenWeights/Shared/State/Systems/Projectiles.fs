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
  MoveScreenDir: Vector2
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
  member val FiredThisTick = ResizeArray<LanguageId>(5) with get
  member val HeroAimDirs = Array.create 5 (Vector2(1f, 0f)) with get
  member val HeroAimHolds = Array.create 5 0.0f with get
  member val HeroAttackPulses = Array.create 5 0.0f with get

  member val ProjectilesSnapshot = CVal.create<ProjectileView[]> [||]

  member val BeamsSnapshot = CVal.create<BeamArcView[]> [||]

  member val HeroFacingsSnapshot =
    CVal.create<Vector2[]>(Array.create 5 (Vector2(1f, 0f)))

  member val HeroAttackPulsesSnapshot =
    CVal.create<float32[]>(Array.create 5 0.0f)

module Projectiles =

  [<Literal>]
  let AttackRange = 9.5f

  [<Literal>]
  let MaxProjectiles = 96

  [<Literal>]
  let MuzzleOffsetWorld = 0.42f

  [<Literal>]
  let AimHoldSeconds = 0.72f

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

    model.ProjectilesSnapshot.Set projArr
    model.BeamsSnapshot.Set beamArr
    model.HeroFacingsSnapshot.Set(Array.copy model.HeroAimDirs)
    model.HeroAttackPulsesSnapshot.Set(Array.copy model.HeroAttackPulses)

  let clear(model: ProjectilesModel) : unit =
    model.Entries.Clear()
    model.Beams.Clear()
    model.FiredThisTick.Clear()
    Array.fill model.Cooldowns 0 model.Cooldowns.Length 0f
    Array.fill model.HeroAimHolds 0 model.HeroAimHolds.Length 0f
    Array.fill model.HeroAttackPulses 0 model.HeroAttackPulses.Length 0f
    publishSnapshots model

  let firedHeroes(model: ProjectilesModel) : ResizeArray<LanguageId> =
    model.FiredThisTick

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

  let recordHeroAim
    (slot: int, worldDir: Vector2, model: ProjectilesModel)
    : unit =
    let screenDir = IsoMath.worldDirToScreenDir worldDir

    if screenDir.LengthSquared() > 0.0001f then
      model.HeroAimDirs[slot] <- screenDir

    model.HeroAimHolds[slot] <- AimHoldSeconds
    model.HeroAttackPulses[slot] <- 1f

  let muzzleFrom(origin: Vector2, dir: Vector2) : Vector2 =
    if dir.LengthSquared() > 0.0001f then
      origin + Vector2.Normalize dir * MuzzleOffsetWorld
    else
      origin

  let fireManualVolley
    (args: ManualVolleyArgs, query: SwarmQuery, model: ProjectilesModel)
    : unit =
    let dir =
      match query.TryFindNearestEnemyPos(args.Origin, AttackRange + 4f) with
      | ValueSome target -> target - args.Origin
      | ValueNone -> Vector2(1f, -0.35f)

    recordHeroAim(slotOf FSharp, dir, model)

    spawn(
      {
        Lang = FSharp
        Origin = muzzleFrom(args.Origin, dir)
        Dir = dir
        Speed = 10.5f
        Damage = args.ClickPower
        Radius = 0.24f
        Pierce = 3
      },
      model
    )

  let fireChainLightning
    (args: ChainArgs, query: SwarmQuery, model: ProjectilesModel)
    : ProjectileHit list option =
    match query.TryFindNearestEnemy(args.Origin, AttackRange) with
    | ValueNone -> None
    | ValueSome firstIdx ->
      let hits = ResizeArray<ProjectileHit>()
      let firstTargetPos = query.EnemyPosAt firstIdx
      recordHeroAim(slotOf GSharp, firstTargetPos - args.Origin, model)

      let mutable curOrigin =
        muzzleFrom(args.Origin, firstTargetPos - args.Origin)

      let mutable curIdx = firstIdx
      let mutable jumpsLeft = 3

      while jumpsLeft > 0 && curIdx >= 0 do
        let targetPos = query.EnemyPosAt curIdx

        model.Beams.Add {
          Lang = GSharp
          FromPos = curOrigin
          ToPos = targetPos
          Life = 0.22f
          MaxLife = 0.22f
        }

        hits.Add {
          EnemyIndex = curIdx
          Damage = args.Damage
          Stage = args.Stage
        }

        let prevId = query.EnemyIdAt curIdx
        curOrigin <- targetPos
        jumpsLeft <- jumpsLeft - 1

        match query.TryFindNextChainEnemy(curOrigin, prevId) with
        | ValueSome nextIdx -> curIdx <- nextIdx
        | ValueNone -> curIdx <- -1

      Some(Seq.toList hits)

  let fireLanguageAttack
    (args: HeroFireArgs, query: SwarmQuery, model: ProjectilesModel)
    : ProjectileHit list option =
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
        query,
        model
      )
    | other ->
      match query.TryFindNearestEnemyPos(args.Origin, AttackRange) with
      | ValueNone -> None
      | ValueSome targetPos ->
        let baseDir = targetPos - args.Origin
        recordHeroAim(slotOf other, baseDir, model)

        match other with
        | FSharp ->
          spawn(
            {
              Lang = FSharp
              Origin = muzzleFrom(args.Origin, baseDir)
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
              Origin = muzzleFrom(args.Origin, baseDir)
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
            let shotDir = rotateVec(baseDir, angle)

            spawn(
              {
                Lang = Mew
                Origin = muzzleFrom(args.Origin, shotDir)
                Dir = shotDir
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
              Origin = muzzleFrom(args.Origin, baseDir)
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
    (args: ProjectileTickArgs, query: SwarmQuery, model: ProjectilesModel)
    : ProjectileHit list =
    let dt = max 0f args.Dt
    let hits = ResizeArray<ProjectileHit>()
    model.FiredThisTick.Clear()

    for s in 0 .. model.HeroAimHolds.Length - 1 do
      model.HeroAttackPulses[s] <-
        max 0f (model.HeroAttackPulses[s] - dt * 4.5f)

      model.HeroAimHolds[s] <- max 0f (model.HeroAimHolds[s] - dt)

      if
        model.HeroAimHolds[s] <= 0f
        && args.MoveScreenDir.LengthSquared() > 0.0025f
      then
        model.HeroAimDirs[s] <- args.MoveScreenDir

    args.ActiveHeroes
    |> Array.iteri(fun idx hero ->
      let slot = slotOf hero.Id
      model.Cooldowns[slot] <- max 0f (model.Cooldowns[slot] - dt)

      if model.Cooldowns[slot] <= 0f then
        let origin =
          IsoMath.clampToArena(
            args.PartyPos + formationOffsets[idx % formationOffsets.Length],
            args.ArenaSize,
            0.75f
          )

        match
          fireLanguageAttack(
            {
              Hero = hero
              Origin = origin
              Tick = args
            },
            query,
            model
          )
        with
        | Some firedHits ->
          model.FiredThisTick.Add hero.Id

          for h in firedHits do
            hits.Add h

          model.Cooldowns[slot] <- cooldownOf hero.Id
        | None -> ())

    let count = query.EnemyCount()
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
          if pierceLeft > 0 && query.EnemyAliveAt eIdx then
            let eId = query.EnemyIdAt eIdx

            if eId <> lastHitId then
              let hitDist = p.Radius + query.EnemyRadiusAt eIdx
              let ePos = query.EnemyPosAt eIdx

              if
                Vector2.DistanceSquared(nextPos, ePos) <= hitDist * hitDist
              then
                lastHitId <- eId
                pierceLeft <- pierceLeft - 1

                hits.Add {
                  EnemyIndex = eIdx
                  Damage = p.Damage
                  Stage = args.Stage
                }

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
    Seq.toList hits
