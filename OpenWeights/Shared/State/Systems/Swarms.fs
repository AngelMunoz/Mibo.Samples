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
  member val Entries = ResizeArray<EnemyEntry>(160)
  member val Shards = ResizeArray<ShardEntry>(96)
  member val GridHead = Array.create 576 -1
  member val GridNext = Array.create 160 -1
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
  let MaxEnemies = 140

  [<Literal>]
  let SpawnInterval = 0.62f

  [<Literal>]
  let GridDim = 24

  [<Literal>]
  let GridCellSize = 2.0f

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
      initialBossMaxHp = initialStage.BaseEnemyHp * 5.2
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
    model.CurrentBossMaxHp.Set(stage.BaseEnemyHp * 5.2)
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
    model.CurrentBossMaxHp.Set(stage.BaseEnemyHp * 5.2)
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

  /// Sweeps all dropped shards currently on the floor into ShardCollected
  /// events without killing any remaining live enemies.
  let collectAllShards(model: SwarmsModel) : SwarmEvent list =
    if model.Shards.Count = 0 then
      []
    else
      let events = ResizeArray<SwarmEvent>(model.Shards.Count)

      for i in 0 .. model.Shards.Count - 1 do
        events.Add(ShardCollected model.Shards[i].Amount)

      model.Shards.Clear()
      publishSnapshots model
      Seq.toList events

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

  let spawnNearPartyOrGate
    (
      kind: EnemyKind,
      partyPos: Vector2,
      arena: ArenaLayout,
      stage: StageDef,
      model: SwarmsModel
    ) : unit =
    let arenaSize = Vector2(float32 arena.Width, float32 arena.Height)

    let pos =
      match kind with
      | StageBoss ->
        let angle = float32 model.SpawnCursor * 1.37f
        let offset = Vector2(MathF.Cos angle * 8.5f, MathF.Sin angle * 8.5f)
        IsoMath.clampToArena(partyPos + offset, arenaSize, 2.5f)
      | SwarmChaser
      | SwarmShield ->
        let angle = float32 model.SpawnCursor * 2.39996f // golden-angle spread
        let radius = 9.5f + float32(model.SpawnCursor % 4) * 1.3f
        model.SpawnCursor <- model.SpawnCursor + 1

        let raw =
          partyPos + Vector2(MathF.Cos angle * radius, MathF.Sin angle * radius)

        let clamped = IsoMath.clampToArena(raw, arenaSize, 1.2f)
        IsoMath.resolveObstacles(clamped, 0.55f, arena.Arena)

    let hp, speed, drain, reward =
      match kind with
      | SwarmChaser ->
        stage.BaseEnemyHp * 0.42,
        1.95f + float32 stage.Tier * 0.14f,
        9.0<Stamina / Seconds>,
        stage.TokenReward * 0.45
      | SwarmShield ->
        stage.BaseEnemyHp * 0.90,
        1.28f + float32 stage.Tier * 0.08f,
        13.0<Stamina / Seconds>,
        stage.TokenReward * 0.78
      | StageBoss ->
        stage.BaseEnemyHp * 5.2,
        1.12f + float32 stage.Tier * 0.08f,
        24.0<Stamina / Seconds>,
        stage.TokenReward * 4.2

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

    // Spawn denser bursts around the party on large arenas until stage is cleared
    if not(AVal.getValue model.StageCleared) then
      model.SpawnTimer <- model.SpawnTimer - dt

      if model.SpawnTimer <= 0f && model.Entries.Count < MaxEnemies then
        let burst = min (MaxEnemies - model.Entries.Count) (1 + args.Stage.Tier)

        for _ in 1..burst do
          let kind =
            if model.SpawnCursor % 4 = 3 then
              SwarmShield
            else
              SwarmChaser

          spawnNearPartyOrGate(
            kind,
            args.PartyPos,
            args.Arena,
            args.Stage,
            model
          )

        let tierInterval =
          max 0.34f (SpawnInterval - float32(args.Stage.Tier - 1) * 0.08f)

        model.SpawnTimer <- tierInterval

      // Spawn the stage Boss once the swarm kill threshold is reached
      let kills = AVal.getValue model.KillsInStage
      let bossOut = AVal.getValue model.BossSpawned

      if not bossOut && kills >= args.Stage.KillsToBreakthrough then
        spawnNearPartyOrGate(
          StageBoss,
          args.PartyPos,
          args.Arena,
          args.Stage,
          model
        )

        model.BossSpawned.Set true
        events.Add(BossSpawned args.Stage.Index)

    // Build zero-allocation spatial hash for O(N) separation across 140+ enemies
    let count = model.Entries.Count
    Array.fill model.GridHead 0 model.GridHead.Length -1

    for i in 0 .. count - 1 do
      let p = model.Entries[i].Pos
      let gx = Math.Clamp(int(p.X / GridCellSize), 0, GridDim - 1)
      let gy = Math.Clamp(int(p.Y / GridCellSize), 0, GridDim - 1)
      let cell = gy * GridDim + gx
      model.GridNext[i] <- model.GridHead[cell]
      model.GridHead[cell] <- i

    // Steer enemies toward the party with spatial-hashed separation + obstacle slide
    let mutable totalDrain = 0.0<Stamina / Seconds>

    for i in 0 .. count - 1 do
      let e = model.Entries[i]
      let toParty = args.PartyPos - e.Pos
      let dist = toParty.Length()
      let chaseDir = if dist > 0.05f then toParty / dist else Vector2.Zero

      let gx = Math.Clamp(int(e.Pos.X / GridCellSize), 0, GridDim - 1)
      let gy = Math.Clamp(int(e.Pos.Y / GridCellSize), 0, GridDim - 1)
      let mutable sep = Vector2.Zero

      for ny in max 0 (gy - 1) .. min (GridDim - 1) (gy + 1) do
        for nx in max 0 (gx - 1) .. min (GridDim - 1) (gx + 1) do
          let mutable j = model.GridHead[ny * GridDim + nx]

          while j >= 0 do
            if i <> j then
              let diff = e.Pos - model.Entries[j].Pos
              let dSq = diff.LengthSquared()

              if dSq > 0.0001f && dSq < 0.92f then
                let d = sqrt dSq
                sep <- sep + (diff / d) * (0.96f - d) * 1.4f

            j <- model.GridNext[j]

      let desired = chaseDir + sep

      let moveDir =
        if desired.LengthSquared() > 0.0001f then
          Vector2.Normalize desired
        else
          Vector2.Zero

      let rawPos = e.Pos + moveDir * (e.Speed * dt)
      let slid = IsoMath.resolveObstacles(rawPos, 0.45f, args.Arena.Arena)
      let clamped = IsoMath.clampToArena(slid, arenaSize, 0.7f)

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
        let collected = collectAllShards model
        let nextStage = Catalog.stageAt nextIdx
        model.StageIndex.Set nextIdx
        resetWave(nextStage, model)
        collected @ [ StageAdvanced nextIdx ]
