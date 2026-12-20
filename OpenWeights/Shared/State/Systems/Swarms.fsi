namespace OpenWeights.State.Systems

open System.Numerics
open Mibo.Adaptive
open OpenWeights.State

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

type SwarmsModel =
  new: unit -> SwarmsModel
  member StageIndex: cval<int<StageIdx>> with get, set
  member KillsInStage: cval<int> with get, set
  member TotalKills: cval<int> with get, set
  member BossSpawned: cval<bool> with get, set
  member StageCleared: cval<bool> with get, set
  member EnemiesSnapshot: cval<EnemyView[]> with get, set
  member ShardsSnapshot: cval<TokenShardView[]> with get, set
  member CurrentBossHp: cval<float<Damage>> with get, set
  member CurrentBossMaxHp: cval<float<Damage>> with get, set
  member CurrentBossAlive: cval<bool> with get, set
  member ContactDrainRate: cval<float<Stamina / Seconds>> with get, set
  member AttackPulse: cval<float32> with get, set

module Swarms =

  [<Literal>]
  val MaxEnemies: int = 28

  [<Literal>]
  val SpawnInterval: float32 = 1.05f

  [<Literal>]
  val EnemyHitRadius: float32 = 0.58f

  [<Literal>]
  val BossHitRadius: float32 = 0.92f

  [<Literal>]
  val ContactRadius: float32 = 1.05f

  [<Literal>]
  val ShardPickupRadius: float32 = 0.72f

  [<Literal>]
  val ShardMagnetRadius: float32 = 3.2f

  val init: initialStage: StageDef -> SwarmsModel

  val resetWave: stage: StageDef * model: SwarmsModel -> unit

  val resetToStage:
    stage: StageDef * totalKills: int * model: SwarmsModel -> unit

  val enemyCount: model: SwarmsModel -> int

  val enemyIdAt: index: int * model: SwarmsModel -> int

  val enemyAliveAt: index: int * model: SwarmsModel -> bool

  val enemyPosAt: index: int * model: SwarmsModel -> Vector2

  val enemyRadiusAt: index: int * model: SwarmsModel -> float32

  val tryFindNearestEnemy:
    origin: Vector2 * maxRange: float32 * model: SwarmsModel -> int voption

  val tryFindNextChainEnemy:
    origin: Vector2 * excludeId: int * model: SwarmsModel -> int voption

  val tryFindNearestEnemyPos:
    origin: Vector2 * maxRange: float32 * model: SwarmsModel -> Vector2 voption

  val tryFindNearestShardPos:
    origin: Vector2 * model: SwarmsModel -> Vector2 voption

  val applyDamageAt:
    args: SwarmHitArgs * model: SwarmsModel -> SwarmEvent voption

  val compactDeadAndPublish: model: SwarmsModel -> unit

  val spawnShard:
    pos: Vector2 * amount: float<Tokens> * model: SwarmsModel -> unit

  val tick: args: SwarmTickArgs * model: SwarmsModel -> SwarmEvent list

  val tryAdvanceStage: model: SwarmsModel -> SwarmEvent list
