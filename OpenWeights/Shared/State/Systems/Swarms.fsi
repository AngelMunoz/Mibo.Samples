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
  new:
    ?stageIndex: int<StageIdx> * ?initialBossMaxHp: float<Damage> -> SwarmsModel

  member StageIndex: cval<int<StageIdx>>
  member KillsInStage: cval<int>
  member TotalKills: cval<int>
  member BossSpawned: cval<bool>
  member StageCleared: cval<bool>
  member EnemiesSnapshot: cval<EnemyView[]>
  member ShardsSnapshot: cval<TokenShardView[]>
  member CurrentBossHp: cval<float<Damage>>
  member CurrentBossMaxHp: cval<float<Damage>>
  member CurrentBossAlive: cval<bool>
  member ContactDrainRate: cval<float<Stamina / Seconds>>
  member AttackPulse: cval<float32>

module Swarms =

  [<Literal>]
  val MaxEnemies: int = 140

  [<Literal>]
  val SpawnInterval: float32 = 0.62f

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

  val query: model: SwarmsModel -> SwarmQuery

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

  val collectAllShards: model: SwarmsModel -> SwarmEvent list

  val tick: args: SwarmTickArgs * model: SwarmsModel -> SwarmEvent list

  val tryAdvanceStage: model: SwarmsModel -> SwarmEvent list
