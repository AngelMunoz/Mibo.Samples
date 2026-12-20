namespace OpenWeights.State.Systems

open System
open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

[<Struct>]
type EnemyEntry = {
  Id: int
  Kind: EnemyKind
  Pos: Vector2
  Hp: float<Damage>
  MaxHp: float<Damage>
  Speed: float32
  DrainDps: float<Stamina / Seconds>
  Reward: float<Tokens>
  HitFlash: float32
  Facing: float32
}

[<Struct>]
type ShardEntry = {
  Pos: Vector2
  Amount: float<Tokens>
  Age: float32
}

[<Struct>]
type SwarmTickArgs = {
  Dt: float32
  PartyPos: Vector2
  Arena: ArenaLayout
  Stage: StageDef
}

[<Struct>]
type SwarmHitArgs = {
  EnemyIndex: int
  Damage: float<Damage>
  Stage: StageDef
}

type SwarmsModel(?stageIndex: int<StageIdx>, ?initialBossMaxHp: float<Damage>) =
  member val Entries = ResizeArray<EnemyEntry>(32)
  member val Shards = ResizeArray<ShardEntry>(48)
  member val NextEnemyId = 1 with get, set
  member val SpawnCursor = 0 with get, set
  member val SpawnTimer = 0.2f with get, set

  member val StageIndex = CVal.create(defaultArg stageIndex 0<StageIdx>)
  member val KillsInStage = CVal.create 0
  member val TotalKills = CVal.create 0
  member val BossSpawned = CVal.create false
  member val StageCleared = CVal.create false
  member val EnemiesSnapshot = CVal.create<EnemyView[]> [||]
  member val ShardsSnapshot = CVal.create<TokenShardView[]> [||]
  member val CurrentBossHp = CVal.create 0.0<Damage>

  member val CurrentBossMaxHp =
    CVal.create(defaultArg initialBossMaxHp 0.0<Damage>)

  member val CurrentBossAlive = CVal.create false
  member val ContactDrainRate = CVal.create 0.0<Stamina / Seconds>
  member val AttackPulse = CVal.create 0f

module Swarms =

  [<Literal>]
  let MaxEnemies = 28

  [<Literal>]
  let SpawnInterval = 1.05f

  [<Literal>]
  let EnemyHitRadius = 0.58f

  [<Literal>]
  let BossHitRadius = 0.92f

  [<Literal>]
  let ContactRadius = 1.05f

  [<Literal>]
  let ShardPickupRadius = 0.72f

  [<Literal>]
  let ShardMagnetRadius = 3.2f

  let radiusOf(kind: EnemyKind) : float32 =
    match kind with
    | StageBoss -> BossHitRadius
    | SwarmChaser
    | SwarmShield -> EnemyHitRadius

  let init(initialStage: StageDef) : SwarmsModel =
    SwarmsModel(
      stageIndex = initialStage.Index,
      initialBossMaxHp = initialStage.BaseEnemyHp * 4.5
    )

  let publishSnapshots(model: SwarmsModel) : unit =
    let enemyArr = Array.zeroCreate<EnemyView> model.Entries.Count
    let mutable bossAlive = false
    let mutable bossHp = 0.0<Damage>
    let mutable bossMaxHp = AVal.getValue model.CurrentBossMaxHp

    for i in 0 .. model.Entries.Count - 1 do
      let e = model.Entries[i]

      let ratio =
        if e.MaxHp <= 0.0<Damage> then
          0f
        else
          float32(max 0.0 (float e.Hp / float e.MaxHp))

      enemyArr[i] <- {
        Id = e.Id
        Kind = e.Kind
        Pos = e.Pos
        HpRatio = ratio
        Hp = e.Hp
        MaxHp = e.MaxHp
        HitFlash = e.HitFlash
        Facing = e.Facing
      }

      if e.Kind = StageBoss then
        bossAlive <- true
        bossHp <- e.Hp
        bossMaxHp <- e.MaxHp

    let shardArr = Array.zeroCreate<TokenShardView> model.Shards.Count

    for i in 0 .. model.Shards.Count - 1 do
      let s = model.Shards[i]

      shardArr[i] <- {
        Pos = s.Pos
        Amount = s.Amount
        Age = s.Age
      }

    model.EnemiesSnapshot.Set enemyArr
    model.ShardsSnapshot.Set shardArr
    model.CurrentBossAlive.Set bossAlive
    model.CurrentBossHp.Set bossHp
    model.CurrentBossMaxHp.Set bossMaxHp

  let resetWave(stage: StageDef, model: SwarmsModel) : unit =
    model.Entries.Clear()
    model.Shards.Clear()
    model.SpawnTimer <- 0.25f
    model.KillsInStage.Set 0
    model.BossSpawned.Set false
    model.StageCleared.Set false
    model.ContactDrainRate.Set 0.0<Stamina / Seconds>
    model.CurrentBossMaxHp.Set(stage.BaseEnemyHp * 4.5)
    publishSnapshots model

  let resetToStage
    (stage: StageDef, totalKills: int, model: SwarmsModel)
    : unit =
    model.StageIndex.Set stage.Index
    model.TotalKills.Set(max 0 totalKills)
    model.Entries.Clear()
    model.Shards.Clear()
    model.SpawnTimer <- 0.25f
    model.KillsInStage.Set 0
    model.BossSpawned.Set false
    model.StageCleared.Set false
    model.ContactDrainRate.Set 0.0<Stamina / Seconds>
    model.CurrentBossMaxHp.Set(stage.BaseEnemyHp * 4.5)
    publishSnapshots model

  let enemyCount(model: SwarmsModel) : int = model.Entries.Count

  let enemyIdAt(index: int, model: SwarmsModel) : int = model.Entries[index].Id

  let enemyAliveAt(index: int, model: SwarmsModel) : bool =
    model.Entries[index].Hp > 0.0<Damage>

  let enemyPosAt(index: int, model: SwarmsModel) : Vector2 =
    model.Entries[index].Pos

  let enemyRadiusAt(index: int, model: SwarmsModel) : float32 =
    radiusOf model.Entries[index].Kind

  let tryFindNearestEnemy
    (origin: Vector2, maxRange: float32, model: SwarmsModel)
    : int voption =
    let maxDistSq = maxRange * maxRange
    let mutable bestIdx = -1
    let mutable bestDistSq = maxDistSq

    for i in 0 .. model.Entries.Count - 1 do
      let e = model.Entries[i]

      if e.Hp > 0.0<Damage> then
        let dSq = Vector2.DistanceSquared(origin, e.Pos)

        if dSq < bestDistSq then
          bestDistSq <- dSq
          bestIdx <- i

    if bestIdx >= 0 then ValueSome bestIdx else ValueNone

  let tryFindNextChainEnemy
    (origin: Vector2, excludeId: int, model: SwarmsModel)
    : int voption =
    let mutable nextIdx = -1
    let mutable bestDistSq = 4.2f * 4.2f

    for j in 0 .. model.Entries.Count - 1 do
      let candidate = model.Entries[j]

      if candidate.Hp > 0.0<Damage> && candidate.Id <> excludeId then
        let dSq = Vector2.DistanceSquared(origin, candidate.Pos)

        if dSq < bestDistSq then
          bestDistSq <- dSq
          nextIdx <- j

    if nextIdx >= 0 then ValueSome nextIdx else ValueNone

  let tryFindNearestEnemyPos
    (origin: Vector2, maxRange: float32, model: SwarmsModel)
    : Vector2 voption =
    match tryFindNearestEnemy(origin, maxRange, model) with
    | ValueSome idx -> ValueSome model.Entries[idx].Pos
    | ValueNone -> ValueNone

  let query(model: SwarmsModel) : SwarmQuery = {
    EnemyCount = fun () -> enemyCount model
    EnemyIdAt = fun idx -> enemyIdAt(idx, model)
    EnemyAliveAt = fun idx -> enemyAliveAt(idx, model)
    EnemyPosAt = fun idx -> enemyPosAt(idx, model)
    EnemyRadiusAt = fun idx -> enemyRadiusAt(idx, model)
    TryFindNearestEnemy =
      fun (origin, maxRange) -> tryFindNearestEnemy(origin, maxRange, model)
    TryFindNearestEnemyPos =
      fun (origin, maxRange) -> tryFindNearestEnemyPos(origin, maxRange, model)
    TryFindNextChainEnemy =
      fun (origin, excludeId) -> tryFindNextChainEnemy(origin, excludeId, model)
  }

  let tryFindNearestShardPos
    (origin: Vector2, model: SwarmsModel)
    : Vector2 voption =
    let mutable bestIdx = -1
    let mutable bestDistSq = Single.MaxValue

    for i in 0 .. model.Shards.Count - 1 do
      let dSq = Vector2.DistanceSquared(origin, model.Shards[i].Pos)

      if dSq < bestDistSq then
        bestDistSq <- dSq
        bestIdx <- i

    if bestIdx >= 0 then
      ValueSome model.Shards[bestIdx].Pos
    else
      ValueNone

  let spawnShard
    (pos: Vector2, amount: float<Tokens>, model: SwarmsModel)
    : unit =
    model.Shards.Add { Pos = pos; Amount = amount; Age = 0f }

  let applyDamageAt
    (args: SwarmHitArgs, model: SwarmsModel)
    : SwarmEvent voption =
    if args.EnemyIndex < 0 || args.EnemyIndex >= model.Entries.Count then
      ValueNone
    else
      let e = model.Entries[args.EnemyIndex]

      if e.Hp <= 0.0<Damage> then
        ValueNone
      else
        let remaining = e.Hp - args.Damage

        if remaining <= 0.0<Damage> then
          let deadEntry = {
            e with
                Hp = 0.0<Damage>
                HitFlash = 1f
          }

          model.Entries[args.EnemyIndex] <- deadEntry
          let isBoss = e.Kind = StageBoss
          ValueSome(EnemyKilled(e.Pos, e.Reward, isBoss))
        else
          model.Entries[args.EnemyIndex] <-
            {
              e with
                  Hp = remaining
                  HitFlash = 0.8f
            }

          ValueNone

  let compactDeadAndPublish(model: SwarmsModel) : unit =
    let mutable i = model.Entries.Count - 1

    while i >= 0 do
      if model.Entries[i].Hp <= 0.0<Damage> then
        model.Entries.RemoveAt i

      i <- i - 1

    publishSnapshots model

  let spawnFromGate
    (kind: EnemyKind, arena: ArenaLayout, stage: StageDef, model: SwarmsModel)
    : unit =
    let pos =
      match kind with
      | StageBoss -> IsoMath.cellCenter arena.BossAnchorCell
      | SwarmChaser
      | SwarmShield ->
        if arena.SpawnGateCells.Length = 0 then
          Vector2(float32 arena.Width - 1.5f, float32 arena.Height * 0.5f)
        else
          let idx = model.SpawnCursor % arena.SpawnGateCells.Length
          model.SpawnCursor <- model.SpawnCursor + 1
          IsoMath.cellCenter arena.SpawnGateCells[idx]

    let hp, speed, drain, reward =
      match kind with
      | SwarmChaser ->
        stage.BaseEnemyHp * 0.42,
        1.95f,
        9.0<Stamina / Seconds>,
        stage.TokenReward * 0.45
      | SwarmShield ->
        stage.BaseEnemyHp * 0.85,
        1.25f,
        13.0<Stamina / Seconds>,
        stage.TokenReward * 0.75
      | StageBoss ->
        stage.BaseEnemyHp * 4.5,
        1.08f,
        24.0<Stamina / Seconds>,
        stage.TokenReward * 3.5

    let id = model.NextEnemyId
    model.NextEnemyId <- id + 1

    model.Entries.Add {
      Id = id
      Kind = kind
      Pos = pos
      Hp = hp
      MaxHp = hp
      Speed = speed
      DrainDps = drain
      Reward = reward
      HitFlash = 0f
      Facing = -1f
    }

  let tick(args: SwarmTickArgs, model: SwarmsModel) : SwarmEvent list =
    let dt = max 0f args.Dt
    let arenaSize = Vector2(float32 args.Arena.Width, float32 args.Arena.Height)
    let pulse = max 0f (AVal.getValue model.AttackPulse - dt * 4.5f)
    model.AttackPulse.Set pulse

    let events = ResizeArray<SwarmEvent>()

    // Spawn edge swarms continuously until stage is cleared
    if not(AVal.getValue model.StageCleared) then
      model.SpawnTimer <- model.SpawnTimer - dt

      if model.SpawnTimer <= 0f && model.Entries.Count < MaxEnemies then
        let kind =
          if model.SpawnCursor % 4 = 3 then
            SwarmShield
          else
            SwarmChaser

        spawnFromGate(kind, args.Arena, args.Stage, model)
        model.SpawnTimer <- SpawnInterval

      // Spawn the stage Boss once the swarm kill threshold is reached
      let kills = AVal.getValue model.KillsInStage
      let bossOut = AVal.getValue model.BossSpawned

      if not bossOut && kills >= args.Stage.KillsToBreakthrough then
        spawnFromGate(StageBoss, args.Arena, args.Stage, model)
        model.BossSpawned.Set true
        events.Add(BossSpawned args.Stage.Index)

    // Steer enemies toward the party with pairwise separation (true swarm feel)
    let mutable totalDrain = 0.0<Stamina / Seconds>

    for i in 0 .. model.Entries.Count - 1 do
      let e = model.Entries[i]
      let toParty = args.PartyPos - e.Pos
      let dist = toParty.Length()

      let chaseDir = if dist > 0.05f then toParty / dist else Vector2.Zero

      let mutable sep = Vector2.Zero

      for j in 0 .. model.Entries.Count - 1 do
        if i <> j then
          let diff = e.Pos - model.Entries[j].Pos
          let dSq = diff.LengthSquared()

          if dSq > 0.0001f && dSq < 0.92f then
            let d = sqrt dSq
            sep <- sep + (diff / d) * (0.96f - d) * 1.4f

      let desired = chaseDir + sep

      let moveDir =
        if desired.LengthSquared() > 0.0001f then
          Vector2.Normalize desired
        else
          Vector2.Zero

      let rawPos = e.Pos + moveDir * (e.Speed * dt)
      let clamped = IsoMath.clampToArena(rawPos, arenaSize, 0.7f)

      let screenVelX = moveDir.X - moveDir.Y

      let facing =
        if abs screenVelX > 0.04f then
          (if screenVelX >= 0f then 1f else -1f)
        else
          e.Facing

      let nextFlash = max 0f (e.HitFlash - dt * 3.8f)

      model.Entries[i] <-
        {
          e with
              Pos = clamped
              Facing = facing
              HitFlash = nextFlash
        }

      let contactRange =
        if e.Kind = StageBoss then
          ContactRadius + 0.45f
        else
          ContactRadius

      if dist <= contactRange then
        totalDrain <- totalDrain + e.DrainDps
      elif e.Kind = StageBoss && dist <= 2.9f then
        // Boss aura pressure (quota/throttle proximity drain)
        totalDrain <- totalDrain + e.DrainDps * 0.35

    model.ContactDrainRate.Set totalDrain

    // Move & collect dropped Token Shards
    let mutable sIdx = model.Shards.Count - 1

    while sIdx >= 0 do
      let s = model.Shards[sIdx]
      let toParty = args.PartyPos - s.Pos
      let dist = toParty.Length()

      if dist <= ShardPickupRadius then
        events.Add(ShardCollected s.Amount)
        model.Shards.RemoveAt sIdx
      else
        let nextPos =
          if dist <= ShardMagnetRadius && dist > 0.001f then
            s.Pos + (toParty / dist) * (7.2f * dt)
          else
            s.Pos

        model.Shards[sIdx] <-
          {
            s with
                Pos = nextPos
                Age = s.Age + dt
          }

      sIdx <- sIdx - 1

    publishSnapshots model
    Seq.toList events

  let tryAdvanceStage(model: SwarmsModel) : SwarmEvent list =
    let cleared = AVal.getValue model.StageCleared
    let currentIdx = AVal.getValue model.StageIndex

    if not cleared then
      []
    else
      match Catalog.nextStageIndex currentIdx with
      | ValueNone -> []
      | ValueSome nextIdx ->
        let nextStage = Catalog.stageAt nextIdx
        model.StageIndex.Set nextIdx
        resetWave(nextStage, model)
        [ StageAdvanced nextIdx ]
